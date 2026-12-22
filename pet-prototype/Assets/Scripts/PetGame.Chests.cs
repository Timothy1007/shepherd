using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 赤土高原各地的寶箱（使用者 2026-12-18：先多放幾個看效果）。走到旁邊按 E 打開；放在高處的要三顆疊起來。
    /// 獎勵還沒決定，打開只跳一行字。
    /// </summary>
    public sealed partial class PetGame
    {
        private readonly List<PetChest> chests = new List<PetChest>();
        private const float ChestFacing = 225f;   // 前面朝西南＝朝鏡頭，鎖扣一眼就看得到
        public const float ChestScale = 1.25f;    // 模型照實際 0.9 m 做；鏡頭在 30 多公尺外，放大一點才認得出是寶箱

        /// <summary>展示用的位置：各區一兩個，靠路邊但不擋路（實際位置會在附近找平地）。</summary>
        private static readonly (PetChest.Kind kind, Vector2 near)[] ChestSpots =
        {
            (PetChest.Kind.Acacia, new Vector2(-20.4f, 9.6f)),     // 01 出洞口的高台，營火東南邊、主路旁的空地
            (PetChest.Kind.Acacia, new Vector2(-17.0f, -4.0f)),     // 02 中層平台，火把東邊（西半邊其實是往下的坡道）
            (PetChest.Kind.Ember, new Vector2(-21.0f, -10.6f)),    // 02 崖下平原，小副本石門西邊
            (PetChest.Kind.Acacia, new Vector2(0.6f, -8.8f)),      // 05 壁畫谷入口（再西一點會被大石頭擋住）
            (PetChest.Kind.Ember, new Vector2(-11.5f, -15.0f)),    // 南邊平原的猴麵包樹旁
            (PetChest.Kind.Acacia, new Vector2(18.4f, 3.0f)),       // 04 長影村南口（西口是路和河岸，東邊在樹冠底下）
        };
        /// <summary>V4.2 灰盒（PetRedEarth.WestV42）：01/02 那三個跟著整組往西 40 m；另外三個放在新的草坡、壁畫谷口、河灣。</summary>
        private static readonly (PetChest.Kind kind, Vector2 near)[] V42ChestSpots =
        {
            (PetChest.Kind.Acacia, new Vector2(-60.4f, 9.6f)),
            (PetChest.Kind.Acacia, new Vector2(-57.0f, -4.0f)),
            (PetChest.Kind.Ember, new Vector2(-61.0f, -10.6f)),
            (PetChest.Kind.Acacia, new Vector2(-41.5f, 7.5f)),     // 麵包樹西邊的樹蔭底下（繞樹那條支線上）
            (PetChest.Kind.Ember, new Vector2(2.9f, 23.5f)),       // 壁畫谷頂的望台：解完壁畫爬上斜坡的獎勵
            (PetChest.Kind.Acacia, new Vector2(-8f, -20f)),        // 河灣草地南邊
            (PetChest.Kind.Acacia, new Vector2(21.5f, -2.5f)),     // 村口南邊、造筏灘東邊
            (PetChest.Kind.Ember, new Vector2(38.5f, 17.5f)),      // 東岸中台（牧場），兩段坡道中間
        };

        // V4.3：多一個放在折谷西北彎外側的側袋（施工單 06：折彎處留 2 m 側袋放可選藏物）。
        private static readonly (PetChest.Kind kind, Vector2 near)[] V43ChestSpots =
            WithExtra(V42ChestSpots, (PetChest.Kind.Ember, new Vector2(-30.1f, 12.6f)));

        private static T[] WithExtra<T>(T[] list, T extra)
        {
            var all = new T[list.Length + 1];
            list.CopyTo(all, 0);
            all[list.Length] = extra;
            return all;
        }

        private void SetupChests()
        {
            if (!VistaPreview) return;
            var map = transform.Find("Map");
            if (map == null) return;
            var root = new GameObject("Chests").transform;
            root.SetParent(map, false);
            var rng = new System.Random(1218);
            foreach (var (kind, near) in PetRedEarth.WestV43 ? V43ChestSpots : PetRedEarth.WestV42 ? V42ChestSpots : ChestSpots)
            {
                var spot = FindChestSpot(near);
                if (!spot.HasValue) continue;
                float yaw = ChestFacing + (float)(rng.NextDouble() * 30.0 - 15.0);
                chests.Add(PetChest.Spawn(root, kind, spot.Value, yaw, ChestScale));
            }
        }

        /// <summary>從 near 往外繞圈找：夠平、不在路上、也別離路太遠（要看得到）。</summary>
        private static Vector3? FindChestSpot(Vector2 near)
        {
            float level = PetRedEarth.Height(near.x, near.y);   // 不要找到別層平台（例如中層找到西緣上面去）
            for (int ring = 0; ring < 13; ring++)
            {
                int steps = Mathf.Max(1, ring * 6);
                for (int i = 0; i < steps; i++)
                {
                    float a = i * Mathf.PI * 2f / steps;
                    var p = new Vector3(near.x + Mathf.Cos(a) * ring * 0.5f, 0f, near.y + Mathf.Sin(a) * ring * 0.5f);
                    float trail = PetRedEarth.TrailDist(p);
                    if (trail < 1.2f) continue;
                    var g = PetRedEarth.OnGround(p);
                    if (Mathf.Abs(g.y - level) > 0.6f || GroundTilt(p) > 0.35f) continue;   // 先看高度：只查一點，看斜度要查五點
                    if (Physics.CheckBox(g + Vector3.up * 0.4f, new Vector3(0.5f, 0.3f, 0.45f))) continue;
                    return g;
                }
            }
            return null;
        }

        /// <summary>箱子底下 1 m 內的高低差（斜坡上的箱子會一角浮空）。</summary>
        private static float GroundTilt(Vector3 p)
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < 5; i++)
            {
                var q = i == 0 ? p : p + Quaternion.Euler(0f, 90f * i, 0f) * Vector3.forward * 0.5f;
                float h = PetRedEarth.Height(q.x, q.z);
                lo = Mathf.Min(lo, h); hi = Mathf.Max(hi, h);
            }
            return hi - lo;
        }

        private void StepChests(float dt)
        {
            foreach (var chest in chests) chest.Step(dt);
        }

        /// <summary>最近的一個沒開過的寶箱：E 打開。有提示就回傳 true。</summary>
        private bool StepChestActs(PetInput input, bool free)
        {
            if (Trio == null) return false;
            var pp = Player.transform.position;
            PetChest best = null;
            float bestDistance = PetChest.Reach;
            foreach (var chest in chests)
            {
                if (chest.IsOpen) continue;
                float d = PetPhys.FlatDist(pp, chest.Pos);
                float rise = chest.Pos.y - pp.y;
                if (d >= bestDistance || rise > 1.8f || rise < -1f) continue;
                best = chest; bestDistance = d;
            }
            if (best == null) return false;
            Prompt = "E 打開寶箱";
            promptAt = new Vector3(best.Pos.x, best.TopY + 0.6f, best.Pos.z);
            if (free && input.Grab)
            {
                if (best.NeedsStack && !Trio.AllTogether) Banner("太高了，搆不到……（要三顆疊起來）", 4f);
                else
                {
                    best.Open();
                    Popup("★", promptAt.Value, new Color(1f, 0.86f, 0.4f), 1.6f);
                    Banner(best.Reward, 5f);
                }
            }
            return true;
        }
    }
}
