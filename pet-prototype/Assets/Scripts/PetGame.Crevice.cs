using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 02 斷崖小徑的小副本（使用者 2026-12-18）。地形和洞穴在 PetRedEarth.Crevice.cs。
    /// 1. 只有最小的那顆鑽得進高台崖腳的窄縫（F 拆開、換到小的）。
    /// 2. 洞裡很暗，只有身上的火；兩支熄掉的火把要不要點，自己決定（傳火：點出去自己就暗一點）。
    /// 3. 拉開石門的門閂 → 中層南面崖腳的石門打開，從那裡出去回到平原。
    /// 4. Q 呼喚：另外兩顆從中層平台直直跑過來、跳下崖來會合。
    /// 5. 三顆一起從石門進去，疊起來才搆得到高台上的寶箱。
    /// 進出都是畫面暗一下、把隊伍搬過去（洞穴蓋在地底，鏡頭看不到上面的地面）。
    /// </summary>
    public sealed partial class PetGame
    {
        public bool InCrevice { get; private set; }
        public bool CreviceGateOpen { get; private set; }
        public bool CreviceChestOpen { get; private set; }
        private float creviceMoveT = -1f, creviceK;
        private bool creviceMoved, creviceToInside, toldCreviceOut;
        private Vector3 creviceTo;
        private float creviceYaw;
        private Transform gateSlab, caveGateSlab, caveBolt, chestLid;
        private Vector3 gateSlabShut, caveGateSlabShut, caveBoltShut;
        private float gateOpenK;

        private const float CreviceFadeOut = 0.35f;   // 跟回工坊一樣快：暗下來就搬，不讓人等
        private const float CreviceReach = 1.4f;
        private const float GateSlide = 1.9f;          // 石門往旁邊滑進岩壁多遠（門寬 1.8 m）
        private const float GateOpenTime = 1.2f;

        private void SetupCrevice()
        {
            var map = transform.Find("Map");
            var crevice = map != null ? map.Find("Crevice") : null;
            if (crevice == null) return;
            gateSlab = crevice.Find("CreviceGateSlab");
            caveGateSlab = crevice.Find("CaveGateSlab");
            caveBolt = crevice.Find("CaveGateBolt");
            chestLid = crevice.Find("CaveChestLid");
            gateSlabShut = gateSlab.position; caveGateSlabShut = caveGateSlab.position; caveBoltShut = caveBolt.position;
            // 洞裡的兩支火把：熄著，點不點都可以（不點也走得到，只是很暗）
            fires.Add(PetFire.Torch(crevice, PetRedEarth.CaveTorchWest, false));
            fires.Add(PetFire.Torch(crevice, PetRedEarth.CaveTorchEast, false));
            crackSlit = crevice.Find("CreviceCrackSlit");
        }

        private Transform crackSlit;
        private bool crackFitted;

        /// <summary>
        /// 崖面是美術的岩壁模型（CliffHigh…），比地形斜坡往外凸；縫要貼在模型表面才看得到。
        /// 模型是之後才擺上的（LandscapeReady），所以第一次用到時再從南邊打一條射線找崖面。
        /// </summary>
        private void FitCrackToCliff()
        {
            if (crackFitted || crackSlit == null) return;
            crackFitted = true;
            var c = PetRedEarth.CreviceCrack;
            float y = PetRedEarth.OnGround(c).y + 0.55f;
            var from = new Vector3(c.x, y, c.z - 1.5f);
            var hits = Physics.RaycastAll(from, Vector3.forward, 4f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (var hit in hits)
            {
                if (hit.collider.transform.IsChildOf(crackSlit.parent)) continue;
                if (hit.point.z < crackSlit.position.z)
                    crackSlit.position = new Vector3(crackSlit.position.x, crackSlit.position.y, hit.point.z + 0.1f);
                break;
            }
        }

        /// <summary>搬隊伍的轉場：暗下來 → 搬過去 → 交給 StepRedEarth 慢慢亮回來。轉場中不能操控。</summary>
        private bool StepCreviceMove(float dt)
        {
            if (creviceMoveT < 0f) return false;
            creviceMoveT += dt;
            Fade = Mathf.Clamp01(creviceMoveT / CreviceFadeOut);
            if (!creviceMoved && creviceMoveT >= CreviceFadeOut)
            {
                creviceMoved = true;
                InCrevice = creviceToInside;
                creviceK = InCrevice ? 1f : 0f;
                Player.Teleport(creviceTo + Vector3.up * 0.05f, creviceYaw);
                if (Pet != null) Pet.PopTo(creviceTo + Quaternion.Euler(0f, creviceYaw, 0f) * new Vector3(-0.8f, 0.4f, -0.6f));
                Trio?.Step(0f);
                Rig.Snap(); Rig.Follow(0f);
            }
            if (creviceMoveT >= CreviceFadeOut + 0.1f) creviceMoveT = -1f;
            return true;
        }

        private void MoveParty(Vector3 to, float yaw, bool inside)
        {
            creviceTo = to; creviceYaw = yaw; creviceToInside = inside;
            creviceMoveT = 0f; creviceMoved = false;
        }

        /// <summary>洞裡：天光暗掉、背景全黑；環境光留一點，看得出牆和路，點亮火把才看得清楚（在 StepNight 之後蓋過去）。</summary>
        private void ApplyCreviceDark()
        {
            if (creviceK <= 0f) return;
            var dark = new Color(0.38f, 0.31f, 0.28f);   // 0.035、0.2 都太黑，連牆和門閂都看不到
            if (sunLight != null) sunLight.intensity = Mathf.Lerp(sunLight.intensity, 0f, creviceK);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, dark, creviceK);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, dark, creviceK);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, dark * 0.5f, creviceK);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.black, creviceK);
            if (Rig.Camera != null) Rig.Camera.backgroundColor = Color.Lerp(Rig.Camera.backgroundColor, Color.black, creviceK);
        }

        private void StepCreviceGate(float dt)
        {
            if (gateSlab == null) return;
            gateOpenK = Mathf.MoveTowards(gateOpenK, CreviceGateOpen ? 1f : 0f, dt / GateOpenTime);
            float k = Mathf.SmoothStep(0f, 1f, gateOpenK);
            // 從平原看是往西滑進岩壁；洞裡看是同一扇門的另一面，往東滑
            gateSlab.position = gateSlabShut + Vector3.left * GateSlide * k;
            caveGateSlab.position = caveGateSlabShut + Vector3.right * GateSlide * k;
            caveBolt.position = caveBoltShut + Vector3.up * 0.9f * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gateOpenK * 3f));
            foreach (var slab in new[] { gateSlab, caveGateSlab })
            {
                var col = slab.GetComponent<Collider>();
                if (col != null) col.enabled = gateOpenK < 0.5f;
            }
            if (chestLid != null && CreviceChestOpen)
                chestLid.localRotation = Quaternion.RotateTowards(chestLid.localRotation, Quaternion.Euler(-70f, 0f, 0f), 160f * dt);
        }

        /// <summary>
        /// 在石門前按 Q：中層平台上的球沿著這條路一跳一跳過來，最後從門口正上方的崖邊跳下平原。
        /// 直直走過來會被路旁的岩堆 (-18.5,-0.5) 卡住（被呼喚的球卡 1.2 秒就放棄），所以照路走。
        /// 繞過岩堆西邊 → 火把 (-19.3,-4.3) 東邊 → 主路轉角 → 崖邊 → 平原。
        /// </summary>
        private static readonly Vector2[] GateRoute =
        {
            new Vector2(-20.2f, -1.0f), new Vector2(-19.0f, -3.2f), new Vector2(-17.4f, -5.0f),
            new Vector2(-16.4f, -7.0f), new Vector2(-16.8f, -9.1f),
        };
        private const float RouteHop = 1.8f;      // 每一跳最多多遠（太遠像在飛）
        private const float ShelfBallY = 2.5f;    // 比這高＝還在中層平台上，要照路線跳下來

        /// <summary>石門開了、主角站在門口：叫中層平台上的球照路線跳過來。有叫到就回傳 true。</summary>
        private bool CallToGate()
        {
            if (!CreviceGateOpen || InCrevice || Trio == null) return false;
            if (!NearCrevice(Player.transform.position, PetRedEarth.OnGround(PetRedEarth.CreviceGate), 3f)) return false;
            int called = 0;
            foreach (var g in Trio.Groups)
            {
                if (g.Active || g.Lost || g.Root.position.y < ShelfBallY) continue;
                var from = g.Root.position;
                int first = 0;
                for (int i = 1; i < GateRoute.Length; i++)
                    if ((GateRoute[i] - new Vector2(from.x, from.z)).sqrMagnitude < (GateRoute[first] - new Vector2(from.x, from.z)).sqrMagnitude) first = i;
                var pts = new System.Collections.Generic.List<Vector3>();
                var at = from;
                for (int i = first; i < GateRoute.Length; i++)
                {
                    var next = PetRedEarth.OnGround(new Vector3(GateRoute[i].x, 0f, GateRoute[i].y));
                    int steps = Mathf.Max(1, Mathf.CeilToInt(PetPhys.FlatDist(at, next) / RouteHop));
                    for (int k = 1; k <= steps; k++)
                    {
                        var p = Vector3.Lerp(at, next, k / (float)steps);
                        pts.Add(PetRedEarth.OnGround(p));
                    }
                    at = next;
                }
                Trio.HopThenCall(g, pts.ToArray());
                called++;
            }
            return called > 0;
        }

        private bool NearCrevice(Vector3 pp, Vector3 spot, float reach = CreviceReach) =>
            PetPhys.FlatDist(pp, spot) < reach && Mathf.Abs(pp.y - spot.y) < 1.6f;

        /// <summary>每一幀：岩縫、石門、門閂、寶箱的 E。有提示就回傳 true（其他互動這一幀不搶）。</summary>
        private bool StepCreviceActs(PetInput input, bool free)
        {
            if (gateSlab == null || Trio == null) return false;
            FitCrackToCliff();
            var pp = Player.transform.position;
            var crack = PetRedEarth.OnGround(PetRedEarth.CreviceCrack);
            var gate = PetRedEarth.OnGround(PetRedEarth.CreviceGate);
            bool press = free && input.Grab;

            if (!InCrevice && NearCrevice(pp, crack))
            {
                Prompt = Trio.SmallOnly ? "E 鑽進岩縫" : "E 看看岩縫";
                promptAt = crack + new Vector3(0f, 1.4f, 0.6f);
                if (press)
                {
                    if (Trio.SmallOnly) MoveParty(PetRedEarth.CaveCrack, 180f, true);
                    else Banner("縫好窄……只有最小的那顆鑽得進去。（F 拆開、換到最小的那顆）", 5f);
                }
                return true;
            }
            if (!InCrevice && NearCrevice(pp, gate, 1.8f))
            {
                Prompt = CreviceGateOpen ? "E 走進去" : "E 推推石門";
                promptAt = PetRedEarth.OnGround(PetRedEarth.CreviceGateSlab) + new Vector3(0f, 2.6f, -0.3f);
                if (press)
                {
                    if (CreviceGateOpen) MoveParty(PetRedEarth.CaveGate + Vector3.forward * 1.2f, 0f, true);
                    else Banner("推不動。好像是從裡面閂住的。", 4f);
                }
                return true;
            }
            if (!InCrevice) return false;

            if (NearCrevice(pp, PetRedEarth.CaveCrack))
            {
                Prompt = "E 鑽出去";
                promptAt = PetRedEarth.CaveCrack + new Vector3(0f, 1.3f, 0.5f);
                if (press)
                {
                    if (Trio.SmallOnly) MoveParty(crack, 180f, false);
                    else Banner("疊在一起鑽不過去。從石門出去吧。", 4f);
                }
                return true;
            }
            if (!CreviceGateOpen && NearCrevice(pp, PetRedEarth.CaveBolt))
            {
                Prompt = "E 拉開門閂";
                promptAt = PetRedEarth.CaveBolt + new Vector3(0f, 1.2f, 0f);
                if (press)
                {
                    CreviceGateOpen = true;
                    Banner("門閂拉開了，石門慢慢滑開……外面是平原？", 5f);
                }
                return true;
            }
            if (CreviceGateOpen && NearCrevice(pp, PetRedEarth.CaveGate))
            {
                Prompt = "E 出去";
                promptAt = PetRedEarth.CaveGate + new Vector3(0f, 2.6f, 0f);
                if (press)
                {
                    MoveParty(gate, 180f, false);
                    if (!toldCreviceOut && !Trio.AllTogether)
                    {
                        toldCreviceOut = true;
                        Banner("出來了，原來在中層平台底下！把大家叫過來吧（Q 呼喚）。", 6f);
                    }
                }
                return true;
            }
            var chestFront = PetRedEarth.CaveChest;
            if (!CreviceChestOpen && NearCrevice(pp, chestFront, 1.6f))
            {
                Prompt = "E 打開寶箱";
                promptAt = PetRedEarth.InCrevice(-3.1f, -5.6f, PetRedEarth.ChestLedge + 0.9f);
                if (press)
                {
                    if (!Trio.AllTogether) Banner("太高了，搆不到……（要三顆疊起來）", 4f);
                    else
                    {
                        CreviceChestOpen = true;
                        Popup("★", promptAt.Value, new Color(1f, 0.86f, 0.4f), 1.6f);
                        Banner("打開了！（寶箱裡放什麼還沒決定）", 5f);
                    }
                }
                return true;
            }
            return false;
        }
    }
}
