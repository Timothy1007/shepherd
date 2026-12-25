using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // F 輔助投擲：不用滑鼠，自動挑丟得到的目標，Q 換一個。
    public sealed partial class FactoryHands
    {
        private const float ViewWide = 38f, ViewHigh = 24f;      // 離畫面中心幾度內算看得到（16:9 畫面稍微內縮）
        private const float TossSlack = 0.6f;                    // 彈道離目標這麼近就算中，跟靶的判定一樣
        private const float TossDistanceWeight = 1.5f;           // 每遠 1 m 等於偏 1.5 度
        private const float TossSwitchBonus = 8f;                // 自動挑的目標也不要因為走一步就換
        private const float FaceTime = 0.25f;                    // 丟出去時身體轉向目標的時間
        private static readonly Vector2 PlainToss = new Vector2(5.5f, 3f);   // 沒有目標：往前、往上的速度，大約落在 4 m 前

        private readonly List<IThrowTarget> tossable = new List<IThrowTarget>();
        private IThrowTarget tossPicked;      // 玩家按 Q 選的；暫時丟不到也記著，丟得到就換回來
        private FactoryItem tossItem;
        private float faceYaw, faceLeft;

        /// <summary>現在按 F 會丟向哪裡；沒有就往前拋。</summary>
        public IThrowTarget TossTarget { get; private set; }
        public int TossChoices => tossable.Count;
        /// <summary>選中的是第幾個（從左邊數，1 開始）。</summary>
        public int TossNumber => tossable.IndexOf(TossTarget) + 1;
        /// <summary>剛丟出去時身體要面向的方向。</summary>
        public float? Facing => faceLeft > 0f ? faceYaw : (float?)null;

        /// <summary>鏡頭擺好之後呼叫，這樣選到的一定是畫面上看得到的。</summary>
        public void Toss(Camera eye, bool next, bool release)
        {
            FindToss(eye, next);
            if (!release) return;
            if (Load != null) { Refuse("大箱子不能丟，按 E 放下"); return; }
            if (Small == null) { Refuse("手上沒有可以丟的東西"); return; }

            var toward = TossTarget != null ? TossTarget.AimAt - Chest : player.transform.forward;
            toward.y = 0f;
            toward.Normalize();
            var velocity = toward * PlainToss.x + Vector3.up * PlainToss.y;
            if (TossTarget != null) TryLaunch(TossTarget.AimAt - ThrowFrom(toward), out velocity);
            faceYaw = Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg;
            faceLeft = FaceTime;
            Throw(Right.Held != null ? HandSide.Right : HandSide.Left, velocity);
            FindToss(eye, false);
        }

        private void FindToss(Camera eye, bool next)
        {
            var item = Small;
            if (item != tossItem) tossPicked = null;
            tossItem = item;
            tossable.Clear();
            if (item != null)
                foreach (var target in world.ThrowTargets)
                    if (target.Wants(item) && Seen(eye, target.AimAt) && Reaches(target.AimAt, item)) tossable.Add(target);
            if (tossPicked != null && !tossPicked.Wants(item)) tossPicked = null;
            if (tossable.Count == 0) { TossTarget = null; return; }

            tossable.Sort((a, b) => OffCentre(eye, a.AimAt).x.CompareTo(OffCentre(eye, b.AimAt).x));   // 由左到右，Q 就是往右換
            if (next && tossable.Contains(TossTarget)) tossPicked = tossable[(tossable.IndexOf(TossTarget) + 1) % tossable.Count];
            if (tossPicked != null && tossable.Contains(tossPicked)) { TossTarget = tossPicked; return; }

            IThrowTarget best = null;
            float least = float.MaxValue;
            foreach (var target in tossable)
            {
                float cost = Mathf.Abs(OffCentre(eye, target.AimAt).x) + Vector3.Distance(Chest, target.AimAt) * TossDistanceWeight
                    - (target == TossTarget ? TossSwitchBonus : 0f);
                if (cost >= least) continue;
                least = cost;
                best = target;
            }
            TossTarget = best;
        }

        // 離畫面中心偏幾度；在鏡頭後面就回傳很大的數字
        private static Vector2 OffCentre(Camera eye, Vector3 at)
        {
            var local = Quaternion.Inverse(eye.transform.rotation) * (at - eye.transform.position);
            if (local.z <= 0f) return Vector2.one * 180f;
            return new Vector2(Mathf.Atan2(local.x, local.z), Mathf.Atan2(local.y, local.z)) * Mathf.Rad2Deg;
        }

        private bool Seen(Camera eye, Vector3 at)
        {
            var off = OffCentre(eye, at);
            if (Mathf.Abs(off.x) > ViewWide || Mathf.Abs(off.y) > ViewHigh) return false;
            // 主角後面、鏡頭前面的東西不算「前方」
            var ahead = eye.transform.forward;
            ahead.y = 0f;
            if (Vector3.Dot(ahead, at - Chest) <= 0f) return false;
            var from = eye.transform.position;
            return !Cast(from, at - from, out var hit) || Vector3.Distance(hit.point, at) < TossSlack;
        }

        // 照真正會飛的路線走一遍，用東西本身的大小去掃，擦到牆角也算擋住
        private bool Reaches(Vector3 goal, FactoryItem item)
        {
            var toward = goal - Chest;
            toward.y = 0f;
            var at = ThrowFrom(toward.normalized);
            if (!TryLaunch(goal - at, out var speed)) return false;
            float radius = Mathf.Min(item.Size.x, item.Size.y, item.Size.z) * 0.5f;
            for (float t = 0f; t < FlightTime; t += FlightStep)
            {
                if (Cast(at, speed * FlightStep, out var hit, radius)) return Vector3.Distance(hit.point, goal) < TossSlack;
                at += speed * FlightStep;
                speed += Physics.gravity * FlightStep;
                if (Vector3.Distance(at, goal) < TossSlack * 0.5f) return true;
            }
            return false;
        }
    }
}
