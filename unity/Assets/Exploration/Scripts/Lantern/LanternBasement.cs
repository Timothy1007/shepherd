using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Mode = Shepherd.Exploration.Lantern.LanternReveal.Mode;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 只存在於黑暗中的東西（地下室的家具橋，使用者 2026-12-09）：和 LanternMemory（只存在於光裡）相反。
    /// 提燈的光照到 → 看不到、踩不到（光移開馬上回來）；沒照到 → 看得到（自己微微發白光）、踩得到。
    /// 玩家站在上面時被照到：先「不穩」StandBuffer 秒（變淡、往下沉一點）才消失，不會一開燈就掉下去。
    /// </summary>
    public sealed class LanternShadowBridge : MonoBehaviour
    {
        public string Label = "暗處的東西";
        public Collider Solid;
        public Vector3[] Probes = { Vector3.zero };
        public float StandBuffer = 0.8f;
        public System.Func<bool> StoodOn;
        /// <summary>
        /// 另外的「被照到」判斷：提燈的光圈是往前的蛋形，腳下那一段其實照不到——只看光圈的話，開著燈也能一路走過去。
        /// QA 設成「提燈開著、而且離這一段夠近（整片都被燈照亮）」也算照到。
        /// </summary>
        public System.Func<Collider, bool> NearLight;
        /// <summary>被照到消失之後，要暗多久才回來（不會因為燈晃一下就突然冒出來接住人）。</summary>
        public float ReturnDelay = 0.35f;
        public bool Lit { get; private set; }
        public bool Present => Solid != null && Solid.enabled;
        public bool Buffering { get; private set; }
        private float left = 1f, dark;
        private Vector3 home;
        private bool homeSet;

        public void Step(float dt)
        {
            if (!homeSet) { home = transform.position; homeSet = true; }
            bool lit = NearLight != null && Solid != null && NearLight(Solid);
            if (!lit) foreach (var p in Probes) if (LanternReveal.IsReal(transform.TransformPoint(p))) { lit = true; break; }
            Lit = lit;
            dark = lit ? 0f : dark + dt;
            bool standing = lit && left > 0f && StoodOn != null && StoodOn();
            if (!lit && left <= 0f && dark < ReturnDelay) { }   // 剛消失：再暗一下才回來
            else left = !lit ? 1f : Mathf.Max(0f, left - dt / (standing ? StandBuffer : 0.15f));
            Buffering = standing && left > 0f;
            if (Solid != null) Solid.enabled = left > 0f;
            // 不穩時往下沉一點點（看得出來快撐不住了）。
            transform.position = home + Vector3.down * (1f - left) * 0.12f;
        }

        /// <summary>測試用：立刻回到沒有光的狀態。</summary>
        public void ResetState() { left = 1f; Buffering = false; if (Solid != null) Solid.enabled = true; if (homeSet) transform.position = home; }
    }

    /// <summary>
    /// 地下室的失序體（第一次出現，使用者 2026-12-09）：一團飄著的白色紙灰（不是人形）。
    /// 暗處朝玩家飄過來；被提燈的光照到就往後退、照久了散掉（過一陣子在遠處重新聚起來）；碰到玩家＝失序上升、散掉。
    /// 行為在 LanternPrototypeQA.Basement；這裡只有外觀。
    /// </summary>
    public sealed class LanternBlank : MonoBehaviour
    {
        public readonly List<Transform> Flakes = new List<Transform>();
        public readonly List<Vector3> Orbits = new List<Vector3>();
        public float Visible { get; set; }

        public void Animate(float time)
        {
            for (int i = 0; i < Flakes.Count; i++)
            {
                var o = Orbits[i];
                float a = time * o.y + i * 2.39f;
                var p = new Vector3(Mathf.Cos(a) * o.x, Mathf.Sin(time * 1.3f + i) * 0.25f + o.z, Mathf.Sin(a) * o.x);
                Flakes[i].localPosition = p * (0.4f + 0.6f * Visible);
                Flakes[i].localRotation = Quaternion.Euler(time * 70f + i * 31f, time * 50f + i * 17f, i * 11f);
                Flakes[i].localScale = Vector3.one * Visible * (0.08f + (i % 3) * 0.03f);
            }
        }
    }

    public sealed partial class LanternGraybox
    {
        /// <summary>地下室（使用者 2026-12-09）：艾琳的秘密研究室。從廚房地板的活板門下去；範圍＝客廳＋廚房底下（L 形）。</summary>
        public sealed class BasementProps
        {
            public float FloorY;
            public Bounds North, South, Research, Trench, Room;
            /// <summary>活板門：0＝從沒打開過（卡得很緊，成年才掀得開）、1＝蓋著（打開過，誰都掀得開）、2＝打開了。</summary>
            public int HatchState;
            /// <summary>目前的動畫：0→1。HatchOpening＝往開的方向。</summary>
            public float HatchAnim = 1f;
            public bool HatchOpening;
            public LanternUsable Hatch;
            public Transform HatchLid;
            public Quaternion LidClosed, LidOpen;
            public Bounds HatchHole;
            public Vector3 StairTop, StairBottom;
            public Light HatchLight, DeskLight;
            public LanternUsable DeskLamp;
            public bool DeskLampOn;
            public readonly List<LanternShadowBridge> Bridge = new List<LanternShadowBridge>();
            /// <summary>坑的兩邊（掉下去之後爬回來的位置）。</summary>
            public Vector3 NorthLedge, SouthLedge;
            public LanternInspectable Map, Notes, Photo;
            public readonly List<Renderer> Chalk = new List<Renderer>();
            public LanternBlank Blank;
            public readonly List<Vector3> BlankSpawns = new List<Vector3>();
            public Transform StairSegment;
        }

        /// <summary>地下室地板（使用者 2026-12-09 第二輪：樓梯再長一點 → 挖深到 3.2 m，16 階、約 4 m 長）。</summary>
        public const float BasementFloorY = -3.2f;
        public const float BasementStairRun = 4.0f;
        public const int BasementStairSteps = 16;
        /// <summary>廚房地板上活板門的洞口（西側流理台前）。</summary>
        private const float HatchX0 = 131.0f, HatchX1 = 131.95f, HatchZ0 = 15.4f, HatchZ1 = 18.78f;
        public const string BasementHatchHeavy = "（地上這塊木板卡得好緊……現在的你掀不開）";

        private void BuildBasement(GroundFloorProps h)
        {
            if (V2KitchenRoom.size.sqrMagnitude <= 0f) return;
            var diningFloor = V2Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "V2FloorDining");
            var kitchenFloor = V2Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "V2FloorKitchen");
            if (diningFloor == null || kitchenFloor == null) return;
            var b = new BasementProps { FloorY = BasementFloorY };
            h.Basement = b;
            float F = BasementFloorY, top = -0.2f, wallT = 0.25f;
            var df = diningFloor.GetComponent<Renderer>().bounds;
            var kr = V2KitchenRoom;
            // 三區（使用者 2026-12-09 第二輪：太小 → 往南延伸到改衣店底下）：
            //   北區（廚房底下，往北延伸到後院底下，讓樓梯下來有落腳處）＝母親的儲藏室；
            //   中區（客廳底下）＝塌掉的坑＋艾琳的工作間；
            //   南區（改衣店底下）＝艾琳的研究室。區與區之間是地基牆（拱門／門洞）。
            float nx0 = kr.min.x, nx1 = kr.max.x, nz1 = kr.max.z + 1.9f;
            float sx0 = df.min.x + 0.13f, sx1 = df.max.x - 0.06f, sz1 = df.max.z - 0.25f;
            float divZ0 = sz1, divZ1 = df.max.z + 0.25f;
            float rdZ0 = df.min.z - 0.25f, rdZ1 = df.min.z + 0.25f;   // 中區和研究室之間的地基牆
            float sz0 = rdZ1;
            float rx0 = Mathf.Max(sx0, V2Origin.x + 0.13f), rx1 = sx1, rz0 = V2Origin.z + 0.15f, rz1 = rdZ0;
            float tz0 = df.min.z + 3.42f, tz1 = tz0 + 2.0f;   // 坑：中區整排塌掉（走不過去，只能走暗處的橋）
            b.North = MinMax(new Vector3(nx0, F, divZ1), new Vector3(nx1, top, nz1));
            b.South = MinMax(new Vector3(sx0, F, sz0), new Vector3(sx1, top, sz1));
            b.Research = MinMax(new Vector3(rx0, F, rz0), new Vector3(rx1, top, rz1));
            b.Trench = MinMax(new Vector3(sx0, F - 1.7f, tz0), new Vector3(sx1, F, tz1));
            var room = b.North; room.Encapsulate(b.South); room.Encapsulate(b.Research); room.Encapsulate(new Vector3(sx0, F - 2f, divZ0)); b.Room = room;

            var anom = new Color(0.42f, 0.44f, 0.46f);
            var mConcrete = PH("BS_Concrete", "concrete_floor_worn_001", "Tex", 1.6f, new Color(0.6f, 0.58f, 0.55f), anom, 0.35f);
            var mWall = PH("BS_Wall", "raw_plank_wall", "Tex", 0.8f, new Color(0.55f, 0.42f, 0.36f), anom, 0.2f);
            var mCeil = Mat("BS_Ceiling", Mode.Dual, new Color(0.4f, 0.32f, 0.25f), new Color(0.22f, 0.23f, 0.24f), null, null, 0.2f, 0.2f, 0.004f);
            var mWood = Mat("BS_Wood", Mode.Dual, new Color(0.45f, 0.32f, 0.2f), anom, null, null, 0.35f, 0.3f, 0.004f);
            var mMetal = Mat("BS_Shelf", Mode.Dual, new Color(0.35f, 0.37f, 0.38f), anom, null, null, 0.5f, 0.4f, 0.003f);
            var mBox = Mat("BS_Carton", Mode.Dual, new Color(0.62f, 0.48f, 0.32f), anom, null, null, 0.15f, 0.2f, 0.004f);
            var mCloth = Mat("BS_Fabric", Mode.Dual, new Color(0.62f, 0.3f, 0.28f), anom, null, null, 0.1f, 0.1f, 0.004f);
            var mSack = Mat("BS_Sack", Mode.Dual, new Color(0.78f, 0.72f, 0.58f), anom, null, null, 0.1f, 0.1f, 0.004f);
            var mPaper = Mat("BS_Paper", Mode.Dual, new Color(0.95f, 0.92f, 0.84f), new Color(0.6f, 0.62f, 0.64f), null, null, 0.2f, 0.2f, 0f);
            var mNote = Mat("BS_StickyNote", Mode.Dual, new Color(0.98f, 0.88f, 0.45f), new Color(0.6f, 0.6f, 0.58f), null, null, 0.2f, 0.2f, 0f);
            var mCork = Mat("BS_Cork", Mode.Dual, new Color(0.62f, 0.46f, 0.3f), anom, null, null, 0.1f, 0.1f, 0f);
            var mThread = Mat("BS_RedThread", Mode.Dual, new Color(0.75f, 0.1f, 0.08f), new Color(0.5f, 0.5f, 0.5f), null, null, 0.3f, 0.3f, 0f);
            var mDark = Mat("BS_Dark", Mode.Dual, new Color(0.08f, 0.08f, 0.09f), new Color(0.06f, 0.06f, 0.07f), null, null, 0.3f, 0.3f, 0f);
            var mWater = Mat("BS_Water", Mode.Dual, new Color(0.05f, 0.06f, 0.07f), new Color(0.04f, 0.05f, 0.06f), null, null, 0.95f, 0.95f, 0f);
            var mShade = Mat("BS_LampShade", Mode.Dual, new Color(0.3f, 0.45f, 0.35f), anom, null, null, 0.5f, 0.4f, 0f);
            // 只存在於黑暗中：提燈照到就不見；自己微微發白光（暗處才看得到）。
            var mShadow = Mat("BS_DarkOnly", Mode.AnomalyOnly, new Color(0.5f, 0.5f, 0.5f), new Color(0.62f, 0.64f, 0.68f), null, null, 0.2f, 0.25f, 0.006f);
            mShadow.SetColor("_AnomalyEmission", new Color(0.13f, 0.15f, 0.2f));
            var mChalk = Mat("BS_Chalk", Mode.AnomalyOnly, Color.white, new Color(0.9f, 0.92f, 0.95f), null, null, 0.1f, 0.1f, 0f);
            mChalk.SetColor("_AnomalyEmission", new Color(0.38f, 0.4f, 0.46f));
            var mBlank = Mat("BS_Blank", Mode.AlwaysReal, new Color(0.93f, 0.92f, 0.9f), new Color(0.93f, 0.92f, 0.9f), null, null, 0.1f, 0.1f, 0f);
            mBlank.SetColor("_EmissionColor", new Color(0.55f, 0.55f, 0.58f));
            mBlank.SetColor("_AnomalyEmission", new Color(0.55f, 0.55f, 0.58f));

            var root = new GameObject("BS_Basement").transform;
            root.SetParent(V2Root, false);
            Transform B(string n, Vector3 min, Vector3 max, Material m, bool col = true, Transform parent = null)
                => Box(n, (min + max) / 2f, max - min, m, col, null, parent ?? root);

            // ---------- 地板、坑、牆、天花板 ----------
            B("BS_FloorNorth", new Vector3(nx0, F - 0.3f, divZ0), new Vector3(nx1, F, nz1), mConcrete);
            B("BS_FloorSouth", new Vector3(sx0, F - 1.8f, sz0), new Vector3(sx1, F, tz0), mConcrete);
            B("BS_FloorLedge", new Vector3(sx0, F - 1.8f, tz1), new Vector3(sx1, F, divZ0), mConcrete);
            B("BS_TrenchBottom", new Vector3(sx0, F - 1.9f, tz0), new Vector3(sx1, F - 1.7f, tz1), mConcrete);
            B("BS_TrenchWater", new Vector3(sx0, F - 1.69f, tz0), new Vector3(sx1, F - 1.68f, tz1), mWater, false);
            // 坑裡的碎木頭（塌下去的地板）。
            for (int i = 0; i < 6; i++)
            {
                float x = Mathf.Lerp(sx0 + 0.4f, sx1 - 0.4f, i / 5f) + (i % 2 == 0 ? 0.2f : -0.25f);
                Box("BS_Rubble", new Vector3(x, F - 1.55f, Mathf.Lerp(tz0 + 0.4f, tz1 - 0.4f, (i * 0.37f) % 1f)), new Vector3(0.9f, 0.08f, 0.22f), mWood, false, new Vector3(8f * (i % 3 - 1), i * 47f, 14f * (i % 2 * 2 - 1)), root);
            }
            float wy0 = F - 1.9f;
            B("BS_WallNW", new Vector3(nx0 - wallT, wy0, divZ1), new Vector3(nx0, top, nz1 + wallT), mWall);
            B("BS_WallNE", new Vector3(nx1, wy0, divZ1), new Vector3(nx1 + wallT, top, nz1 + wallT), mWall);
            B("BS_WallNN", new Vector3(nx0 - wallT, wy0, nz1), new Vector3(nx1 + wallT, top, nz1 + wallT), mWall);
            B("BS_WallSW", new Vector3(sx0 - wallT, wy0, rdZ0), new Vector3(sx0, top, divZ1), mWall);
            B("BS_WallSE", new Vector3(sx1, wy0, rdZ0), new Vector3(sx1 + wallT, top, divZ1), mWall);
            // 中區和研究室之間的地基牆：一個門洞（寬 1.2 m、高 2.1 m）。
            float dx0 = 131.4f, dx1 = 132.6f;
            B("BS_ResearchDivider", new Vector3(sx0 - wallT, wy0, rdZ0), new Vector3(dx0, top, rdZ1), mWall);
            B("BS_ResearchDivider", new Vector3(dx1, wy0, rdZ0), new Vector3(sx1 + wallT, top, rdZ1), mWall);
            B("BS_ResearchLintel", new Vector3(dx0, F + 2.1f, rdZ0), new Vector3(dx1, top, rdZ1), mWall);
            B("BS_DoorFrame", new Vector3(dx0 - 0.06f, F, rdZ0 - 0.02f), new Vector3(dx0, F + 2.16f, rdZ1 + 0.02f), mWood, false);
            B("BS_DoorFrame", new Vector3(dx1, F, rdZ0 - 0.02f), new Vector3(dx1 + 0.06f, F + 2.16f, rdZ1 + 0.02f), mWood, false);
            B("BS_DoorFrame", new Vector3(dx0 - 0.06f, F + 2.1f, rdZ0 - 0.02f), new Vector3(dx1 + 0.06f, F + 2.16f, rdZ1 + 0.02f), mWood, false);
            // 研究室（改衣店底下）。
            B("BS_FloorResearch", new Vector3(rx0, F - 0.3f, rz0), new Vector3(rx1, F, rdZ0), mConcrete);
            B("BS_WallRW", new Vector3(rx0 - wallT, wy0, rz0 - wallT), new Vector3(rx0, top, rdZ1), mWall);
            B("BS_WallRE", new Vector3(rx1, wy0, rz0 - wallT), new Vector3(rx1 + wallT, top, rdZ1), mWall);
            B("BS_WallRS", new Vector3(rx0 - wallT, wy0, rz0 - wallT), new Vector3(rx1 + wallT, top, rz0), mWall);
            B("BS_CeilingResearch", new Vector3(rx0, top - 0.03f, rz0), new Vector3(rx1, top - 0.01f, rdZ1), mCeil, false);
            for (int i = 0; i < 3; i++) B("BS_Joist", new Vector3(rx0, top - 0.22f, Mathf.Lerp(rz0 + 0.8f, rz1 - 0.6f, i / 2f)), new Vector3(rx1, top - 0.03f, Mathf.Lerp(rz0 + 0.8f, rz1 - 0.6f, i / 2f) + 0.14f), mWood, false);
            // 中間的地基牆：拱形開口（寬 1.8 m、高 2.1 m）。
            float ax0 = 131.2f, ax1 = 133.0f, archTop = F + 2.1f;
            B("BS_Divider", new Vector3(sx0 - wallT, wy0, divZ0), new Vector3(ax0, top, divZ1), mWall);
            B("BS_Divider", new Vector3(ax1, wy0, divZ0), new Vector3(sx1 + wallT, top, divZ1), mWall);
            B("BS_DividerLintel", new Vector3(ax0, archTop, divZ0), new Vector3(ax1, top, divZ1), mWall);
            // 北區天花板：在活板門底下開一個洞（之前整片蓋過去，掀開木板只看到一片「隔板」，看不到樓梯）。
            {
                float hx0 = HatchX0 - 0.02f, hx1 = HatchX1 + 0.02f, hz0 = HatchZ0 - 0.02f, hz1 = HatchZ1 + 0.02f;
                B("BS_CeilingNorth", new Vector3(nx0, top - 0.03f, divZ0), new Vector3(nx1, top - 0.01f, hz0), mCeil, false);
                B("BS_CeilingNorth", new Vector3(nx0, top - 0.03f, hz1), new Vector3(nx1, top - 0.01f, nz1), mCeil, false);
                B("BS_CeilingNorth", new Vector3(nx0, top - 0.03f, hz0), new Vector3(hx0, top - 0.01f, hz1), mCeil, false);
                B("BS_CeilingNorth", new Vector3(hx1, top - 0.03f, hz0), new Vector3(nx1, top - 0.01f, hz1), mCeil, false);
                // 洞口四周的木框（從地下室往上看得出是一個開口）。
                B("BS_HatchShaft", new Vector3(hx0 - 0.04f, top - 0.03f, hz0), new Vector3(hx0, -0.02f, hz1), mWood, false);
                B("BS_HatchShaft", new Vector3(hx1, top - 0.03f, hz0), new Vector3(hx1 + 0.04f, -0.02f, hz1), mWood, false);
                B("BS_HatchShaft", new Vector3(hx0 - 0.04f, top - 0.03f, hz0 - 0.04f), new Vector3(hx1 + 0.04f, -0.02f, hz0), mWood, false);
                B("BS_HatchShaft", new Vector3(hx0 - 0.04f, top - 0.03f, hz1), new Vector3(hx1 + 0.04f, -0.02f, hz1 + 0.04f), mWood, false);
            }
            B("BS_CeilingSouth", new Vector3(sx0, top - 0.03f, sz0), new Vector3(sx1, top - 0.01f, divZ1), mCeil, false);
            // 天花板下的管線、梁（看得出是老房子的地下室）。
            for (int i = 0; i < 3; i++) B("BS_Joist", new Vector3(sx0, top - 0.22f, Mathf.Lerp(sz0 + 0.8f, sz1 - 0.6f, i / 2f)), new Vector3(sx1, top - 0.03f, Mathf.Lerp(sz0 + 0.8f, sz1 - 0.6f, i / 2f) + 0.14f), mWood, false);
            Cyl("BS_Pipe", new Vector3((nx0 + nx1) / 2f + 1.2f, top - 0.12f, (divZ1 + nz1) / 2f), new Vector3(0.07f, (nz1 - divZ1) / 2f, 0.07f), mMetal, new Vector3(90f, 0f, 0f), root);
            Cyl("BS_Pipe", new Vector3((sx0 + sx1) / 2f, top - 0.3f, sz0 + 0.3f), new Vector3(0.06f, (sx1 - sx0) / 2f, 0.06f), mMetal, new Vector3(0f, 0f, 90f), root);

            // ---------- 廚房地板的洞＋樓梯 ----------
            // 洞口要夠長：成人走下樓梯時頭才不會撞到廚房地板的邊（往北到後牆的流理台前為止）。
            var hole = MinMax(new Vector3(HatchX0, -0.25f, HatchZ0), new Vector3(HatchX1, 0.02f, HatchZ1));
            b.HatchHole = hole;
            var kf = kitchenFloor.GetComponent<Renderer>().bounds;
            var kmat = kitchenFloor.GetComponent<Renderer>().sharedMaterial;
            kitchenFloor.gameObject.SetActive(false);
            B("V2FloorKitchen", new Vector3(kf.min.x, kf.min.y, kf.min.z), new Vector3(kf.max.x, kf.max.y, hole.min.z), kmat, true, V2Root);
            B("V2FloorKitchen", new Vector3(kf.min.x, kf.min.y, hole.max.z), new Vector3(kf.max.x, kf.max.y, kf.max.z), kmat, true, V2Root);
            B("V2FloorKitchen", new Vector3(kf.min.x, kf.min.y, hole.min.z), new Vector3(hole.min.x, kf.max.y, hole.max.z), kmat, true, V2Root);
            B("V2FloorKitchen", new Vector3(hole.max.x, kf.min.y, hole.min.z), new Vector3(kf.max.x, kf.max.y, hole.max.z), kmat, true, V2Root);
            // 洞口的木框（看得出是活板門）。
            B("BS_HatchFrame", new Vector3(hole.min.x - 0.05f, -0.01f, hole.min.z - 0.05f), new Vector3(hole.max.x + 0.05f, 0.012f, hole.min.z), mWood, false);
            B("BS_HatchFrame", new Vector3(hole.min.x - 0.05f, -0.01f, hole.max.z), new Vector3(hole.max.x + 0.05f, 0.012f, hole.max.z + 0.05f), mWood, false);
            B("BS_HatchFrame", new Vector3(hole.min.x - 0.05f, -0.01f, hole.min.z), new Vector3(hole.min.x, 0.012f, hole.max.z), mWood, false);
            B("BS_HatchFrame", new Vector3(hole.max.x, -0.01f, hole.min.z), new Vector3(hole.max.x + 0.05f, 0.012f, hole.max.z), mWood, false);
            float sx = hole.center.x, run = BasementStairRun;
            b.StairTop = new Vector3(sx, 0f, hole.min.z);
            b.StairBottom = new Vector3(sx, F, hole.min.z + run);
            var dir = b.StairBottom - b.StairTop;
            var ramp = Box("BS_StairRamp", (b.StairTop + b.StairBottom) / 2f + Vector3.down * 0.04f, new Vector3(hole.size.x - 0.04f, 0.08f, dir.magnitude), mWood, true, Quaternion.LookRotation(dir.normalized).eulerAngles, root);
            ramp.GetComponent<Renderer>().enabled = false;
            int steps = BasementStairSteps;
            for (int i = 0; i < steps; i++)
            {
                float rise = F / steps, step = run / steps;
                Box("BS_Step", new Vector3(sx, rise * (i + 0.5f) - 0.02f, hole.min.z + step * (i + 0.5f)), new Vector3(hole.size.x - 0.06f, 0.05f, step + 0.02f), mWood, false, null, root);
            }
            // 樓梯兩側的斜樑；上半段東側有扶手（下半段讓人從側邊下到地板）。
            foreach (float side in new[] { -1f, 1f })
                Box("BS_Stringer", (b.StairTop + b.StairBottom) / 2f + Vector3.right * side * (hole.size.x / 2f - 0.02f) + Vector3.down * 0.12f, new Vector3(0.05f, 0.24f, dir.magnitude), mWood, false, Quaternion.LookRotation(dir.normalized).eulerAngles, root);
            // 扶手：細的扶手桿＋幾根立柱（不是一整片板子，打開木板就看得到樓梯）。
            // 從樓梯降到廚房地板以下才開始（不在廚房地板上冒出一根擋路）；碰撞是看不見的薄牆，免得從側邊掉下去。
            var railA = Vector3.Lerp(b.StairTop, b.StairBottom, 0.3f) + Vector3.right * (hole.size.x / 2f + 0.02f);
            var railB = Vector3.Lerp(b.StairTop, b.StairBottom, 0.85f) + Vector3.right * (hole.size.x / 2f + 0.02f);
            var railRot = Quaternion.LookRotation((railB - railA).normalized).eulerAngles;
            Box("BS_Handrail", (railA + railB) / 2f + Vector3.up * 0.9f, new Vector3(0.05f, 0.05f, (railB - railA).magnitude), mWood, false, railRot, root);
            for (int i = 0; i <= 4; i++)
            {
                var p = Vector3.Lerp(railA, railB, i / 4f);
                Box("BS_RailPost", p + Vector3.up * 0.45f, new Vector3(0.04f, 0.9f, 0.04f), mWood, false, null, root);
            }
            Box("BS_RailCol", (railA + railB) / 2f + Vector3.up * 0.45f, new Vector3(0.05f, 0.9f, (railB - railA).magnitude), mWood, true, railRot, root).GetComponent<Renderer>().enabled = false;
            // 打開之後，從廚房灑下來的一點冷光（褪色時也亮著，名字沿用小夜燈前綴）。
            b.HatchLight = AddLight(NightLightPrefix + "Hatch", LightType.Point, new Vector3(sx, -0.6f, hole.center.z + 0.6f), new Color(0.78f, 0.84f, 0.95f), 0.5f, 4.2f, false, LightShadows.None);
            b.HatchLight.transform.SetParent(root, true);
            b.HatchLight.enabled = false;

            // ---------- 活板門＋壓在上面的米袋 ----------
            var hatchGroup = new GameObject("BS_HatchGroup").transform;
            hatchGroup.SetParent(V2Root, false);
            hatchGroup.position = new Vector3(hole.min.x, 0f, hole.center.z);
            var lidHinge = new GameObject("BS_HatchLidHinge").transform;
            lidHinge.SetParent(hatchGroup, false);
            lidHinge.position = new Vector3(hole.min.x, 0.01f, hole.center.z);
            b.HatchLid = lidHinge;
            B("BS_HatchLid", new Vector3(hole.min.x, -0.03f, hole.min.z + 0.01f), new Vector3(hole.max.x, 0.035f, hole.max.z - 0.01f), mWood, true, lidHinge);
            for (int i = 0; i < 4; i++)
                B("BS_HatchPlank", new Vector3(hole.min.x + 0.02f, 0.035f, Mathf.Lerp(hole.min.z, hole.max.z, (i + 0.5f) / 4f) - 0.004f), new Vector3(hole.max.x - 0.02f, 0.04f, Mathf.Lerp(hole.min.z, hole.max.z, (i + 0.5f) / 4f) + 0.004f), mDark, false, lidHinge);
            B("BS_HatchRing", new Vector3(hole.max.x - 0.16f, 0.035f, hole.center.z - 0.06f), new Vector3(hole.max.x - 0.06f, 0.05f, hole.center.z + 0.06f), mMetal, false, lidHinge);
            b.LidClosed = lidHinge.localRotation;
            b.LidOpen = lidHinge.localRotation * Quaternion.Euler(0f, 0f, 100f);   // 以西緣為軸往上掀，立在洞口西側
            // 米袋不壓在木板上（會擋住流理台前的走道）：木板本身卡得很緊，成年才掀得開。
            b.Hatch = hatchGroup.gameObject.AddComponent<LanternUsable>();
            b.Hatch.Label = "活板門";
            Usables.Add(b.Hatch);

            // ---------- 北區：母親的儲藏室（提燈照出來的樣子＝整齊的雜物）----------
            float shelfX = nx1 - 0.45f;
            for (int k = 0; k < 2; k++)
            {
                float z0 = divZ1 + 0.9f + k * 2.3f;
                B("BS_ShelfPost", new Vector3(shelfX - 0.22f, F, z0), new Vector3(shelfX + 0.22f, F + 1.9f, z0 + 0.04f), mMetal);
                B("BS_ShelfPost", new Vector3(shelfX - 0.22f, F, z0 + 1.6f), new Vector3(shelfX + 0.22f, F + 1.9f, z0 + 1.64f), mMetal, false);
                for (int s = 0; s < 4; s++)
                {
                    float y = F + 0.15f + s * 0.55f;
                    B("BS_Shelf", new Vector3(shelfX - 0.22f, y, z0), new Vector3(shelfX + 0.22f, y + 0.03f, z0 + 1.64f), mMetal, false);
                    for (int c = 0; c < 3; c++)
                        if ((s + c + k) % 4 != 0)
                            B(s % 2 == 0 ? "BS_FabricBox" : "BS_Jar", new Vector3(shelfX - 0.18f, y + 0.03f, z0 + 0.08f + c * 0.52f), new Vector3(shelfX + 0.18f, y + 0.03f + (s % 2 == 0 ? 0.3f : 0.22f), z0 + 0.46f + c * 0.52f), s % 2 == 0 ? mBox : mCloth, false);
                }
                B("BS_ShelfCol", new Vector3(shelfX - 0.24f, F, z0), new Vector3(shelfX + 0.24f, F + 1.9f, z0 + 1.64f), mDark, true).GetComponent<Renderer>().enabled = false;
            }
            // 舊鍋爐、幾捆布料、一張摺起來的燙衣板（母親的東西）。
            B("BS_Boiler", new Vector3(nx0 + 0.05f, F, divZ1 + 0.3f), new Vector3(nx0 + 0.75f, F + 1.5f, divZ1 + 1.0f), mMetal);
            B("BS_FabricRoll", new Vector3(nx0 + 0.1f, F, nz1 - 1.6f), new Vector3(nx0 + 0.6f, F + 0.5f, nz1 - 0.4f), mCloth);
            // 粉筆箭頭（只在暗處看得到）：從樓梯下方指向拱門、再指向坑邊的那座橋。
            var chalkPts = new[] { new Vector3(132.6f, F, 18.4f), new Vector3(132.4f, F, 16.6f), new Vector3(132.2f, F, 14.8f), new Vector3(132.1f, F, divZ1 + 0.25f), new Vector3(132.1f, F, tz1 + 0.35f), new Vector3(132.0f, F, tz0 - 0.9f), new Vector3(132.0f, F, sz0 + 1.0f) };
            foreach (var cp in chalkPts)
            {
                var shaft = Box("BS_ChalkArrow", cp + Vector3.up * 0.004f, new Vector3(0.05f, 0.004f, 0.5f), mChalk, false, null, root);
                var headL = Box("BS_ChalkArrow", cp + new Vector3(-0.07f, 0.004f, -0.17f), new Vector3(0.04f, 0.004f, 0.24f), mChalk, false, new Vector3(0f, -35f, 0f), root);
                var headR = Box("BS_ChalkArrow", cp + new Vector3(0.07f, 0.004f, -0.17f), new Vector3(0.04f, 0.004f, 0.24f), mChalk, false, new Vector3(0f, 35f, 0f), root);
                b.Chalk.Add(shaft.GetComponent<Renderer>()); b.Chalk.Add(headL.GetComponent<Renderer>()); b.Chalk.Add(headR.GetComponent<Renderer>());
            }

            // ---------- 坑上的橋：只存在於黑暗中（舊木箱、拆下來的門板、舊木箱）----------
            float bx0 = 131.6f, bx1 = 132.6f;
            string[] names = { "舊木箱", "拆下來的門板", "舊木箱" };
            for (int i = 0; i < 3; i++)
            {
                float z0 = Mathf.Lerp(tz1, tz0, i / 3f), z1 = Mathf.Lerp(tz1, tz0, (i + 1) / 3f);
                var piece = new GameObject("BS_Bridge" + i).transform;
                piece.SetParent(root, false);
                piece.position = new Vector3((bx0 + bx1) / 2f, F, (z0 + z1) / 2f);
                var body = i == 1
                    ? B("BS_BridgeDoor", new Vector3(bx0 - 0.05f, F - 0.06f, Mathf.Min(z0, z1) - 0.05f), new Vector3(bx1 + 0.05f, F, Mathf.Max(z0, z1) + 0.05f), mShadow, true, piece)
                    : B("BS_BridgeCrate", new Vector3(bx0 + 0.05f, F - 1.7f, Mathf.Min(z0, z1)), new Vector3(bx1 - 0.05f, F, Mathf.Max(z0, z1)), mShadow, true, piece);
                if (i == 1)
                    foreach (float dz in new[] { -0.2f, 0.2f }) Box("BS_BridgeDoorPanel", new Vector3((bx0 + bx1) / 2f, F + 0.005f, (z0 + z1) / 2f + dz), new Vector3(0.7f, 0.01f, 0.25f), mShadow, false, null, piece);
                else
                    for (int s = 0; s < 3; s++) Box("BS_BridgeSlat", new Vector3((bx0 + bx1) / 2f, F - 0.3f - s * 0.5f, Mathf.Min(z0, z1) - 0.005f), new Vector3(0.86f, 0.06f, 0.01f), mShadow, false, null, piece);
                var sb = piece.gameObject.AddComponent<LanternShadowBridge>();
                sb.Label = names[i];
                sb.Solid = body.GetComponent<Collider>();
                sb.Probes = new[] { piece.InverseTransformPoint(new Vector3((bx0 + bx1) / 2f, F + 0.05f, (z0 + z1) / 2f)), piece.InverseTransformPoint(new Vector3(bx0 + 0.1f, F + 0.05f, (z0 + z1) / 2f)), piece.InverseTransformPoint(new Vector3(bx1 - 0.1f, F + 0.05f, (z0 + z1) / 2f)) };
                b.Bridge.Add(sb);
            }
            b.NorthLedge = new Vector3((bx0 + bx1) / 2f, F, tz1 + 0.45f);
            b.SouthLedge = new Vector3((bx0 + bx1) / 2f, F, tz0 - 0.45f);

            // ---------- 研究室（改衣店底下）：艾琳的研究桌 ----------
            float deskZ = rz0 + 0.05f, deskX0 = 131.0f, deskX1 = 132.6f;
            B("BS_DeskTop", new Vector3(deskX0, F + 0.72f, deskZ), new Vector3(deskX1, F + 0.76f, deskZ + 0.7f), mWood);
            foreach (float lx in new[] { deskX0 + 0.05f, deskX1 - 0.1f })
                foreach (float lz in new[] { deskZ + 0.05f, deskZ + 0.6f })
                    B("BS_DeskLeg", new Vector3(lx, F, lz), new Vector3(lx + 0.05f, F + 0.72f, lz + 0.05f), mWood, false);
            B("BS_DeskCol", new Vector3(deskX0, F, deskZ), new Vector3(deskX1, F + 0.72f, deskZ + 0.7f), mDark, true).GetComponent<Renderer>().enabled = false;
            B("BS_Chair", new Vector3(131.6f, F, deskZ + 0.9f), new Vector3(132.05f, F + 0.45f, deskZ + 1.35f), mWood);
            B("BS_ChairBack", new Vector3(131.6f, F + 0.45f, deskZ + 1.3f), new Vector3(132.05f, F + 0.95f, deskZ + 1.35f), mWood, false);
            // 牆上的軟木板：地圖、便利貼、紅線。
            float boardZ = rz0 + 0.02f;
            B("BS_Corkboard", new Vector3(130.8f, F + 1.0f, boardZ), new Vector3(133.0f, F + 2.0f, boardZ + 0.03f), mCork, false);
            var map = B("BS_Map", new Vector3(131.15f, F + 1.15f, boardZ + 0.03f), new Vector3(131.95f, F + 1.8f, boardZ + 0.045f), mPaper, true);
            for (int i = 0; i < 7; i++)
            {
                float nx = 132.1f + (i % 3) * 0.28f, ny = F + 1.2f + (i / 3) * 0.26f;
                B("BS_Sticky", new Vector3(nx, ny, boardZ + 0.03f), new Vector3(nx + 0.12f, ny + 0.12f, boardZ + 0.04f), mNote, false);
            }
            for (int i = 0; i < 4; i++)
            {
                var a = new Vector3(131.55f, F + 1.48f, boardZ + 0.05f);
                var c = new Vector3(132.16f + (i % 3) * 0.28f, F + 1.26f + (i / 3) * 0.26f + (i == 3 ? 0.26f : 0f), boardZ + 0.05f);
                Box("BS_Thread", (a + c) / 2f, new Vector3(0.006f, 0.006f, (c - a).magnitude), mThread, false, Quaternion.LookRotation((c - a).normalized).eulerAngles, root);
            }
            b.Map = AddInspect(map, LanternInspectable.Kind.Pages, "釘在牆上的地圖", new[]
            {
                "（市政府的街道圖影本。這條街的門牌一路 14、15、16、18。）\n（16 號和 18 號中間，有人用鉛筆補了一格：「17？」）",
                "（旁邊一張便利貼，是艾琳的字：）\n「三份檔案，三種門牌順序。\n不是抄錯。」",
            });
            b.Map.EventId = "basement.map";
            var notes = B("BS_Notebook", new Vector3(131.25f, F + 0.76f, deskZ + 0.2f), new Vector3(131.6f, F + 0.79f, deskZ + 0.45f), mPaper, true);
            b.Notes = AddInspect(notes, LanternInspectable.Kind.Pages, "攤開的筆記本", new[]
            {
                "（艾琳的字，日期一路寫到十月。）",
                "「10/12　檔案室 B-4 的地籍冊少了一頁。\n是撕掉的，不是遺失。」",
                "「10/18　明天回家吃飯。\n要跟媽說工作的事。」\n（下面一行被劃掉了：「也許也該問她，17 號……」）",
            });
            b.Notes.EventId = "basement.notes";
            var photo = B("BS_Photo", new Vector3(132.15f, F + 0.76f, deskZ + 0.12f), new Vector3(132.33f, F + 0.775f, deskZ + 0.25f), mPaper, true);
            b.Photo = AddInspect(photo, LanternInspectable.Kind.Pages, "一張合照", new[]
            {
                "（艾琳和三個同事，站在檔案館門口。）\n（她笑得很開。家裡任何一張照片裡，都沒有這種笑。）",
            });
            b.Photo.EventId = "basement.photo";
            // 檯燈：開了就是一圈暖光（回溯點：失序慢慢降、燈火慢慢補）。
            B("BS_LampBase", new Vector3(132.35f, F + 0.76f, deskZ + 0.42f), new Vector3(132.5f, F + 0.79f, deskZ + 0.57f), mDark, false);
            B("BS_LampStem", new Vector3(132.41f, F + 0.79f, deskZ + 0.48f), new Vector3(132.44f, F + 1.1f, deskZ + 0.51f), mDark, false);
            var shade = B("BS_LampShade", new Vector3(132.3f, F + 1.05f, deskZ + 0.4f), new Vector3(132.56f, F + 1.2f, deskZ + 0.6f), mShade, true);
            b.DeskLight = AddLight(NightLightPrefix + "Desk", LightType.Point, new Vector3(132.43f, F + 1.0f, deskZ + 0.6f), new Color(1f, 0.78f, 0.5f), 1.1f, 4.5f, false, LightShadows.Soft);
            b.DeskLight.transform.SetParent(root, true);
            b.DeskLight.enabled = false;
            b.DeskLamp = shade.gameObject.AddComponent<LanternUsable>();
            b.DeskLamp.Label = "檯燈";
            Usables.Add(b.DeskLamp);
            // 檔案箱、拆下來的一段樓梯（下一步修斷梯要用）。
            for (int i = 0; i < 4; i++)
                B("BS_ArchiveBox", new Vector3(rx0 + 0.1f, F + i * 0.32f, rz0 + 0.3f + (i % 2) * 0.05f), new Vector3(rx0 + 0.5f, F + 0.3f + i * 0.32f, rz0 + 0.68f + (i % 2) * 0.05f), mBox);
            // 研究室東牆：一排書架（檔案夾、剪報）。
            B("BS_Bookcase", new Vector3(rx1 - 0.4f, F, rz0 + 1.2f), new Vector3(rx1 - 0.02f, F + 2.0f, rz0 + 3.6f), mWood);
            for (int s = 0; s < 4; s++)
                B("BS_Binders", new Vector3(rx1 - 0.42f, F + 0.25f + s * 0.45f, rz0 + 1.3f), new Vector3(rx1 - 0.4f, F + 0.55f + s * 0.45f, rz0 + 3.5f), s % 2 == 0 ? mBox : mPaper, false);
            // 中區：艾琳的工作間（一個舊衣櫃、幾個木箱）。
            B("BS_Wardrobe", new Vector3(sx0 + 0.05f, F, sz0 + 0.4f), new Vector3(sx0 + 0.7f, F + 1.95f, sz0 + 1.6f), mWood);
            B("BS_Crates", new Vector3(sx0 + 0.1f, F, tz0 - 1.3f), new Vector3(sx0 + 0.75f, F + 0.6f, tz0 - 0.5f), mBox);
            b.StairSegment = Box("BS_StairSegment", new Vector3(sx1 - 0.35f, F + 1.05f, sz0 + 1.6f), new Vector3(0.9f, 2.1f, 0.25f), mWood, true, new Vector3(-12f, 90f, 0f), root);

            // ---------- 失序體（一開始藏著）----------
            var blankGo = new GameObject("BS_Blank");
            blankGo.transform.SetParent(root, false);
            blankGo.transform.position = new Vector3(133.8f, F + 1.2f, 14.6f);
            b.Blank = blankGo.AddComponent<LanternBlank>();
            for (int i = 0; i < 22; i++)
            {
                var flake = Box("BS_BlankFlake", blankGo.transform.position, Vector3.one * 0.1f, mBlank, false, null, blankGo.transform);
                flake.localScale = new Vector3(1f, 0.15f, 1.4f);
                flake.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                b.Blank.Flakes.Add(flake);
                b.Blank.Orbits.Add(new Vector3(0.15f + (i % 5) * 0.09f, 0.6f + (i % 4) * 0.35f * (i % 2 == 0 ? 1f : -1f), (i % 7) * 0.12f - 0.35f));
            }
            b.Blank.gameObject.SetActive(false);
            b.BlankSpawns.Add(new Vector3(133.9f, F + 1.2f, 14.4f));
            b.BlankSpawns.Add(new Vector3(nx1 - 0.6f, F + 1.2f, nz1 - 0.8f));
            b.BlankSpawns.Add(new Vector3(sx1 - 0.6f, F + 1.2f, tz1 + 0.4f));
            b.BlankSpawns.Add(new Vector3(sx0 + 1.2f, F + 1.2f, sz0 + 2.0f));
            Physics.SyncTransforms();
        }

        private static Bounds MinMax(Vector3 min, Vector3 max) { var b = new Bounds(); b.SetMinMax(min, max); return b; }
    }
}
