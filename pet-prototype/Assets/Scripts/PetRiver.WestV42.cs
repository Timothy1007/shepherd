using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.2 灰盒的彎河道（使用者 2026-12-21：先在副本做，覺得可以再跟 GPT 合併）。
    /// 正式版的河是一條直線（PetRiver.A → B）；灰盒裡渡口那段（河道座標 x ≤ 8）照舊是直的，
    /// 往上游先往右（東）彎、繞到長崖後面變成峽谷，再往左回到瀑潭；瀑布以上轉向東北鑽進山裡（遠景）。
    /// 河道座標的意思不變：x＝沿著河往上游走的距離（弧長），z＝離中線的距離（正的是西岸），y＝高度。
    /// 所以 Length、Dock、跳石、寬度、Carve 都不用改，木筏、跳石、水面照樣用 W/Lc 換算。
    /// </summary>
    public static partial class PetRiver
    {
        // 渡口、跳石、造筏灘、OchreFord 模型（河道座標 −39～2.5）都在這段直線上，一公分都不動。
        private const float V42StraightEnd = 8f;
        // 直線以後的中線（世界 xz）。弧長從渡口量起，瀑布邊緣在弧長 = Length（44.75 m）的地方，所以瀑潭比正式版近一點（約 z 40）。
        // 第 1～2 點往東鼓出約 5 m（構圖的河彎，也讓長崖後面有空間挖壁畫谷），3～5 點回到瀑潭，6 點以後是瀑布上面轉向東北的上游。
        private static readonly Vector2[] V42Bend =
        {
            new Vector2(11.2f, 14.5f), new Vector2(12.8f, 21f), new Vector2(10f, 27.5f), new Vector2(4.8f, 31.5f),
            new Vector2(2f, 37f), new Vector2(3.6f, 44f), new Vector2(7f, 50f), new Vector2(13f, 55f),
            new Vector2(21f, 58.5f), new Vector2(30f, 60f)
        };
        private const float V42Spacing = 1f;   // 1 m 一段：半徑 10 m 的彎，弦和弧只差 1 cm
        private static Vector2[] bendPoints;    // bendPoints[i] 在弧長 V42StraightEnd + i
        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);
        private static Vector2 StraightDir => Flat(B - A).normalized;

        private static void V42Prepare()
        {
            if (bendPoints != null) return;
            var start = Flat(A) + StraightDir * V42StraightEnd;
            var keys = new Vector2[V42Bend.Length + 1];
            keys[0] = start;
            V42Bend.CopyTo(keys, 1);
            // Hermite：第一點的切線就是直線的方向，接得順；中間用 Catmull-Rom。
            var tangents = new Vector2[keys.Length];
            tangents[0] = StraightDir * Vector2.Distance(keys[0], keys[1]);
            for (int i = 1; i + 1 < keys.Length; i++) tangents[i] = (keys[i + 1] - keys[i - 1]) * 0.5f;
            tangents[keys.Length - 1] = keys[keys.Length - 1] - keys[keys.Length - 2];
            var fine = new System.Collections.Generic.List<Vector2>();
            for (int i = 0; i + 1 < keys.Length; i++)
                for (int k = 0; k < 40; k++)
                {
                    float t = k / 40f, t2 = t * t, t3 = t2 * t;
                    fine.Add((2 * t3 - 3 * t2 + 1) * keys[i] + (t3 - 2 * t2 + t) * tangents[i]
                        + (-2 * t3 + 3 * t2) * keys[i + 1] + (t3 - t2) * tangents[i + 1]);
                }
            fine.Add(keys[keys.Length - 1]);
            // 重新取樣成每 1 m 一點（弧長等距），W 和 Lc 才能直接用索引。
            var even = new System.Collections.Generic.List<Vector2> { fine[0] };
            float carry = 0f;
            for (int i = 0; i + 1 < fine.Count; i++)
            {
                float seg = Vector2.Distance(fine[i], fine[i + 1]);
                while (carry + seg >= V42Spacing)
                {
                    float need = V42Spacing - carry;
                    var p = Vector2.Lerp(fine[i], fine[i + 1], need / seg);
                    even.Add(p);
                    seg -= need;
                    fine[i] = p;
                    carry = 0f;
                }
                carry += seg;
            }
            bendPoints = even.ToArray();
        }

        private static Vector2 V42Tangent(int i)
        {
            int a = Mathf.Max(0, i - 1), b = Mathf.Min(bendPoints.Length - 1, i + 1);
            return a == 0 && i == 0 ? StraightDir : (bendPoints[b] - bendPoints[a]).normalized;
        }

        /// <summary>弧長 s 的中線位置和往上游的方向。</summary>
        private static void V42Frame(float s, out Vector2 point, out Vector2 forward)
        {
            V42Prepare();
            if (s <= V42StraightEnd)
            {
                forward = StraightDir;
                point = Flat(A) + forward * s;
                return;
            }
            float f = (s - V42StraightEnd) / V42Spacing;
            int last = bendPoints.Length - 1;
            if (f >= last)
            {
                forward = (bendPoints[last] - bendPoints[last - 1]).normalized;
                point = bendPoints[last] + forward * (f - last) * V42Spacing;
                return;
            }
            int i = Mathf.FloorToInt(f);
            float frac = f - i;
            point = Vector2.Lerp(bendPoints[i], bendPoints[i + 1], frac);
            forward = Vector2.Lerp(V42Tangent(i), V42Tangent(i + 1), frac).normalized;
        }

        // 往上游的左手邊是西岸（河道座標 +z）：forward (x, z) 的左手邊是 (−z, x)。
        private static Vector2 Left(Vector2 forward) => new Vector2(-forward.y, forward.x);

        private static Vector3 V42W(Vector3 local)
        {
            V42Frame(local.x, out var point, out var forward);
            var side = Left(forward) * local.z;
            return new Vector3(point.x + side.x, Origin.y + local.y, point.y + side.y);
        }

        // 算一次地形高度會問同一點的河道座標四、五次，每次要掃過整條彎道；每條執行緒記住上一次的答案。
        // 換場的黑畫面就是在等這個（蓋高原要查幾十萬次）。中線是固定的，記住不會過期。
        [System.ThreadStatic] private static bool lastKnown;
        [System.ThreadStatic] private static float lastX, lastZ, lastAlong, lastAcross;

        private static Vector3 V42Lc(Vector3 world)
        {
            if (!lastKnown || lastX != world.x || lastZ != world.z)
            {
                var found = V42Nearest(Flat(world));
                lastAlong = found.x; lastAcross = found.y;
                lastX = world.x; lastZ = world.z;
                lastKnown = true;
            }
            return new Vector3(lastAlong, world.y - Origin.y, lastAcross);
        }

        /// <summary>離中線最近的位置：x＝弧長，y＝離中線的距離（西岸是正的）。</summary>
        private static Vector2 V42Nearest(Vector2 q)
        {
            V42Prepare();
            // 直線那段（往下游無限延伸）
            var dir = StraightDir;
            float bestS = Mathf.Min(Vector2.Dot(q - Flat(A), dir), V42StraightEnd);
            float best = (q - (Flat(A) + dir * bestS)).sqrMagnitude;
            int last = bendPoints.Length - 1;
            for (int i = 0; i < last; i++)
            {
                var a = bendPoints[i]; var ab = bendPoints[i + 1] - a;
                float t = Vector2.Dot(q - a, ab) / ab.sqrMagnitude;
                t = i == last - 1 ? Mathf.Max(0f, t) : Mathf.Clamp01(t);   // 最上游那段往外延伸
                float d = (q - (a + ab * t)).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                bestS = V42StraightEnd + (i + t) * V42Spacing;
            }
            V42Frame(bestS, out var point, out var forward);
            return new Vector2(bestS, Vector2.Dot(q - point, Left(forward)));
        }

        /// <summary>河道座標 along 那裡「面向西岸」的 yaw（直線河道時就是 Yaw）。木筏、鏡頭、滑翔用。</summary>
        public static float YawAt(float along)
        {
            if (!PetRedEarth.WestV42) return Yaw;
            V42Frame(along, out _, out var forward);
            var left = Left(forward);
            return Mathf.Atan2(left.x, left.y) * Mathf.Rad2Deg;
        }

        /// <summary>灰盒東岸的邊界：村子和高台主村往東擴到 x 46（正式版 24.5 再加河灣那段 3.5）。</summary>
        public const float V42EastRim = 46f;
    }
}
