using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 02 斷崖小徑的小副本：守火窟（流火之民守著火種的洞）（使用者 2026-12-18）。地形和洞穴在 PetRedEarth.Crevice.cs，模型 tools/blender/fire_cellar。
    /// 1. 只有最小的那顆鑽得進高台崖腳的窄縫（F 拆開、換到小的），爬過窄通道進到灰色（失序）的火種倉。
    /// 2. 火種罐還留著一點火可以吸。門閂小球拉不動，要用引線燒斷撐著配重的木棍（機關在 PetGame.CellarPuzzle.cs）。
    ///    門閂被拉開 → 中層南面崖腳的石門打開，從那裡出去回到平原。
    /// 3. 中央的大火塘（第二段之後會改成引線點）：點亮後顏色從火塘一圈一圈回到整間。
    /// 4. Q 呼喚：另外兩顆從中層平台直直跑過來、跳下崖來會合。
    /// 5. 三顆一起從石門進去，疊起來才搆得到高台上的寶箱。
    /// 進出都是畫面暗一下、把隊伍搬過去（洞穴蓋在地底，鏡頭看不到上面的地面）。
    /// </summary>
    public sealed partial class PetGame
    {
        public bool InCrevice { get; private set; }
        public bool CreviceGateOpen { get; private set; }
        public bool CreviceChestOpen => creviceChest != null && creviceChest.IsOpen;
        public bool CellarAwake => cellarAwake;
        private PetChest creviceChest;
        private float creviceMoveT = -1f, creviceK;
        private bool creviceMoved, creviceToInside, toldCreviceOut;
        private Vector3 creviceTo;
        private float creviceYaw;
        private Transform gateSlab, caveGateSlab, caveDoor, caveBolt;
        private Vector3 gateSlabShut, caveGateSlabShut, caveDoorShut, caveBoltShut;
        private PetFireSpot cellarHearth;
        private bool cellarAwake;                  // 火塘點亮過了：顏色回來、門閂看得清楚
        private float cellarT = -1f;
        private readonly System.Collections.Generic.List<(Mesh mesh, Color[] colour, Color[] grey, float[] reach)> cellarMeshes =
            new System.Collections.Generic.List<(Mesh, Color[], Color[], float[])>();
        private const float ColourWaveSpeed = 3.2f;   // 顏色從火塘往外擴散的速度（m/s）：整間大約 4 秒回滿，看得到一圈一圈
        private float gateOpenK;

        private const float CreviceFadeOut = 0.35f;   // 跟回工坊一樣快：暗下來就搬，不讓人等
        private const float CreviceReach = 1.4f;
        private const float GateSlide = 1.9f;          // 平原那一側的石門往旁邊滑進岩壁多遠（門寬 1.8 m）
        private const float GateOpenTime = 1.2f;

        private void SetupCrevice()
        {
            var map = transform.Find("Map");
            var crevice = map != null ? map.Find("Crevice") : null;
            if (crevice == null) return;
            gateSlab = crevice.Find("CreviceGateSlab");
            caveGateSlab = crevice.Find("CaveGateSlab");
            var cellar = crevice.Find("FireCellar");
            if (cellar != null)
                foreach (var t in cellar.GetComponentsInChildren<Transform>())
                {
                    if (t.name == "Door") caveDoor = t;
                    if (t.name == "Bolt") caveBolt = t;
                }
            gateSlabShut = gateSlab.position; caveGateSlabShut = caveGateSlab.position;
            if (caveDoor != null) caveDoorShut = caveDoor.position;
            if (caveBolt != null) caveBoltShut = caveBolt.position;
            // 火種罐（亮著，可以吸火）和熄掉的大火塘（點亮它是這裡的目標）
            fires.Add(PetFire.CellarFire(crevice, PetRedEarth.CaveEmber, 0.72f, 0.3f, true, 0.4f));
            cellarHearth = PetFire.CellarFire(crevice, PetRedEarth.CaveHearth, 0.4f, 0.75f, false, 0.95f);
            // 火塘熄著時不給吐火點：要靠第二段的引線燒進去（點亮後才加進 fires，變成可以吸火的地方）
            if (cellar != null) GreyCellar(cellar);
            SetupCellarPuzzle(crevice);
            crackSlit = crevice.Find("CreviceCrackSlit");
            // 東北岩架上的燼石匣：三顆疊起來才搆得到（開箱的互動走 StepChestActs）。正面朝西南，鏡頭看得到火紋。
            creviceChest = PetChest.Spawn(crevice, PetChest.Kind.Ember, PetRedEarth.CaveChestSpot, 210f);
            creviceChest.NeedsStack = true;
            creviceChest.Reward = "燼石匣打開了！裡面暖暖的……（放什麼還沒決定）";
            // 寶箱先被罩子罩著：最後那條引線燒斷罩子的繩子後才加進 chests（PetGame.CellarPuzzle）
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

        /// <summary>火種倉一開始是灰的（失序）：每個網格複製一份，記下原本的頂點色和離火塘多遠，先全部換成灰色。</summary>
        private void GreyCellar(Transform cellar)
        {
            var hearth = PetRedEarth.CaveHearth;
            foreach (var mf in cellar.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.name == "Blockers" || mf.sharedMesh == null) continue;
                var mesh = Object.Instantiate(mf.sharedMesh);
                mf.sharedMesh = mesh;
                var colour = mesh.colors;
                if (colour == null || colour.Length == 0) continue;
                var verts = mesh.vertices;
                var grey = new Color[colour.Length];
                var reach = new float[colour.Length];
                for (int i = 0; i < colour.Length; i++)
                {
                    var c = colour[i];
                    float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    grey[i] = new Color(l * 0.85f + 0.05f, l * 0.86f + 0.05f, l * 0.9f + 0.06f, c.a);   // 帶一點冷色的灰
                    reach[i] = PetPhys.FlatDist(mf.transform.TransformPoint(verts[i]), hearth);
                }
                mesh.colors = grey;
                cellarMeshes.Add((mesh, colour, grey, reach));
            }
        }

        /// <summary>火塘點亮後，顏色從火塘往外一圈一圈回來。</summary>
        private void StepCellarColour(float dt)
        {
            if (!cellarAwake && cellarHearth != null && cellarHearth.Lit)
            {
                cellarAwake = true; cellarT = 0f;
                Banner("火塘燒起來了……顏色一圈一圈回到牆上。", 6f);
            }
            if (cellarT < 0f) return;
            cellarT += dt;
            float front = cellarT * ColourWaveSpeed;
            bool done = true;
            var work = new System.Collections.Generic.List<Color>();
            foreach (var (mesh, colour, grey, reach) in cellarMeshes)
            {
                work.Clear();
                for (int i = 0; i < colour.Length; i++)
                {
                    float k = Mathf.Clamp01((front - reach[i]) / 1.4f);
                    if (k < 1f) done = false;
                    work.Add(Color.Lerp(grey[i], colour[i], k * k * (3f - 2f * k)));
                }
                mesh.SetColors(work);
            }
            if (done) cellarT = -1f;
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
            DropCarriedJar();
            creviceTo = to; creviceYaw = yaw; creviceToInside = inside;
            creviceMoveT = 0f; creviceMoved = false;
        }

        /// <summary>洞裡：天光暗掉、背景全黑；環境光留一點，看得出牆和路，點亮火把才看得清楚（在 StepNight 之後蓋過去）。</summary>
        private void ApplyCreviceDark()
        {
            if (creviceK <= 0f) return;
            // 灰的時候偏冷、暗一點；火塘點亮後暖起來（0.035、0.2 都太黑，連牆和門閂都看不到）
            float warm = cellarAwake ? Mathf.Clamp01(cellarT < 0f ? 1f : cellarT / 3f) : 0f;
            var dark = Color.Lerp(new Color(0.3f, 0.3f, 0.33f), new Color(0.5f, 0.39f, 0.31f), warm);
            if (sunLight != null) sunLight.intensity = Mathf.Lerp(sunLight.intensity, 0f, creviceK);
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, dark, creviceK);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, dark, creviceK);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, dark * 0.5f, creviceK);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, Color.black, creviceK);
            if (Rig.Camera != null) Rig.Camera.backgroundColor = Color.Lerp(Rig.Camera.backgroundColor, Color.black, creviceK);
        }

        /// <summary>
        /// 「在洞裡」照主角實際在哪裡算，不只靠按 E 進出：換成留在地圖上的那顆來控制時（或任何別的方式回到地面），
        /// 不能還留著洞裡的黑、擋住 Q 和石門。門開了走進門口也直接出去。
        /// </summary>
        private void StepCreviceSide()
        {
            if (creviceMoveT >= 0f || Player == null) return;
            var pp = Player.transform.position;
            bool below = pp.y < PetRedEarth.CreviceOrigin.y + 20f;
            if (below != InCrevice) { InCrevice = below; creviceK = below ? 1f : 0f; }
            if (InCrevice && CreviceGateOpen && NearCrevice(pp, PetRedEarth.CaveDoorway, 0.9f)) ExitThroughGate();
        }

        private void ExitThroughGate()
        {
            MoveParty(PetRedEarth.OnGround(PetRedEarth.CreviceGate), 180f, false);
            if (!toldCreviceOut && !Trio.AllTogether)
            {
                toldCreviceOut = true;
                Banner("出來了，原來在中層平台底下！把大家叫過來吧（Q 呼喚）。", 6f);
            }
        }

        private void StepCreviceGate(float dt)
        {
            if (gateSlab == null) return;
            StepCreviceSide();
            StepCellarPuzzle(dt);
            gateOpenK = Mathf.MoveTowards(gateOpenK, CreviceGateOpen ? 1f : 0f, dt / GateOpenTime);
            float k = Mathf.SmoothStep(0f, 1f, gateOpenK);
            StepCellarColour(dt);
            // 平原那邊往西滑進岩壁；洞裡的門在東牆，門閂先被拉開，石門再往北滑進岩壁
            float bolt = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gateOpenK * 3f));
            float door = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(gateOpenK * 1.5f - 0.5f));
            gateSlab.position = gateSlabShut + Vector3.left * GateSlide * k;
            caveGateSlab.position = caveGateSlabShut + Vector3.forward * PetRedEarth.DoorSlide * door;
            if (caveDoor != null) caveDoor.position = caveDoorShut + Vector3.forward * PetRedEarth.DoorSlide * door;
            if (caveBolt != null) caveBolt.position = caveBoltShut + Vector3.back * PetRedEarth.BoltSlide * bolt;   // 被配重的繩子往南拉
            foreach (var slab in new[] { gateSlab, caveGateSlab })
            {
                var col = slab.GetComponent<Collider>();
                if (col != null) col.enabled = gateOpenK < 0.5f;
            }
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
                var shift = new Vector2(PetRedEarth.WestShift.x, PetRedEarth.WestShift.z);   // V4.2 灰盒整組往西
                var here = new Vector2(from.x, from.z) - shift;
                for (int i = 1; i < GateRoute.Length; i++)
                    if ((GateRoute[i] - here).sqrMagnitude < (GateRoute[first] - here).sqrMagnitude) first = i;
                var pts = new System.Collections.Generic.List<Vector3>();
                var at = from;
                for (int i = first; i < GateRoute.Length; i++)
                {
                    var next = PetRedEarth.OnGround(PetRedEarth.Westward(GateRoute[i].x, GateRoute[i].y));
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
                    if (CreviceGateOpen) MoveParty(PetRedEarth.CaveGate + Vector3.left * 0.6f, 270f, true);
                    else Banner("推不動。好像是從裡面閂住的。", 4f);
                }
                return true;
            }
            if (!InCrevice) return false;
            if (StepCellarActs(pp, press)) return true;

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
                Prompt = "E 看看門閂";
                promptAt = PetRedEarth.CaveBolt + new Vector3(0f, 1.2f, 0f);
                if (press) Banner("門閂卡得很死，小球拉不動。繩子穿過滑輪連到一塊配重石，配重底下只靠一根木棍撐著……", 6f);
                return true;
            }
            if (CreviceGateOpen && NearCrevice(pp, PetRedEarth.CaveGate))
            {
                Prompt = "E 出去";
                promptAt = PetRedEarth.CaveGate + new Vector3(0.9f, 2.6f, 0f);
                if (press) ExitThroughGate();
                return true;
            }
            return false;
        }
    }
}
