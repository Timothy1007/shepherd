using System.Collections.Generic;
using Shepherd.Battle.UI.Arena;
using UnityEngine;
using Mode = Shepherd.Exploration.Lantern.LanternReveal.Mode;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 提燈能量 QA 房間（獨立 QA 場景用；不在正式遊戲裡，正式的房子、樓梯都不動）。
    /// 一間暗房（只有很弱的冷色補光），放著四類測試物件：
    /// A 一般物理互動（抽屜、杯子、可以抓的木箱）——沒光也照常。
    /// B 記憶顯形（便條）——紙上的字一直看得到；只在燈光下浮現的那幾行，熄燈時淡出、燈亮回來接著看。
    /// C 細部操作（對刻度）——有光才會前進；沒光先停（不失敗、進度不丟、不要求更準的滑鼠）。
    /// D 塑形結構（兩座記憶平台）——左邊沒錨定：沒光會慢慢不穩，站在上面先警告、給緩衝；右邊可以錨定：沒光也穩定。
    /// 另外有地上、桌上兩個放提燈的位置，和牆上的 QA 按鈕（能量、參數、年齡）。台詞與文字都是測試用的佔位句子。
    /// </summary>
    public sealed partial class LanternGraybox
    {
        public static readonly Vector3 EnergyQAOrigin = new Vector3(-60f, 0f, -140f);
        public const float EnergyQASize = 10f;
        public Transform EnergyQARoot { get; private set; }
        public Bounds EnergyQABounds { get; private set; }
        public bool InEnergyQA(Vector3 p) => EnergyQARoot != null && EnergyQABounds.Contains(p + Vector3.up * 0.5f);

        public sealed class EnergyQAProps
        {
            public LanternUsable FloorSpot, TableSpot, FineDial, AnchorBtn;
            public LanternUsable Refill, Set20, Set3, DrainCycle, RechargeCycle, AgeCycle, ResetFirstDark;
            public Vector3 FloorSpotAt, TableSpotAt, Spawn;
            public LanternToggle Drawer;
            public LanternPickup Cup;
            public LanternMovable Crate;
            public LanternInspectable Note;
            public LanternMemory Loose, Anchorable;
            public Light Fill;
        }
        public EnergyQAProps EnergyQA { get; private set; }

        public EnergyQAProps BuildEnergyQA()
        {
            if (EnergyQARoot != null)
            {
                var old = EnergyQARoot;
                Memories.RemoveAll(m => m == null || m.transform.IsChildOf(old));
                Tetherables.RemoveAll(t => t == null || t.transform.IsChildOf(old));
                Movables.RemoveAll(m => m == null || m.transform.IsChildOf(old));
                ArenaArt.Kill(old.gameObject);
            }
            Toggles.RemoveAll(x => x == null);
            Inspectables.RemoveAll(x => x == null);
            Usables.RemoveAll(x => x == null);
            Pickups.RemoveAll(x => x == null);
            var o = EnergyQAOrigin;
            float S = EnergyQASize;
            EnergyQARoot = new GameObject("LanternEnergyQA").transform;
            EnergyQARoot.SetParent(Root, false);
            EnergyQABounds = new Bounds(o + new Vector3(S / 2f, 1.5f, S / 2f), new Vector3(S, 3f, S));
            var saved = into;
            into = EnergyQARoot;
            var q = new EnergyQAProps();
            try
            {
                Material M(string n, Color c) => Mat("EQA_" + n, Mode.Dual, c, c, null, null, 0.35f, 0.35f, 0f);
                var mFloor = M("Floor", new Color(0.45f, 0.38f, 0.32f));
                var mWall = M("Wall", new Color(0.62f, 0.6f, 0.56f));
                var mWood = M("Wood", new Color(0.5f, 0.36f, 0.24f));
                var mDark = M("Dark", new Color(0.18f, 0.18f, 0.2f));
                var mRed = M("Red", new Color(0.7f, 0.2f, 0.16f));
                var mPaper = M("Paper", new Color(0.95f, 0.92f, 0.84f));
                var mRug = M("Rug", new Color(0.55f, 0.32f, 0.22f));
                var mBrass = M("Brass", new Color(0.8f, 0.62f, 0.28f));
                var mBtn = M("Panel", new Color(0.3f, 0.55f, 0.4f));
                var mMem = Mat("EQA_Memory", Mode.RealOnly, new Color(0.82f, 0.62f, 0.38f), new Color(0.82f, 0.62f, 0.38f), null, null, 0.4f, 0.4f, 0.006f);
                Box("EQA_Floor", o + new Vector3(S / 2f, -0.05f, S / 2f), new Vector3(S, 0.1f, S), mFloor);
                Box("EQA_Ceiling", o + new Vector3(S / 2f, 3.05f, S / 2f), new Vector3(S, 0.1f, S), mWall);
                Box("EQA_WallS", o + new Vector3(S / 2f, 1.5f, -0.05f), new Vector3(S, 3f, 0.1f), mWall);
                Box("EQA_WallN", o + new Vector3(S / 2f, 1.5f, S + 0.05f), new Vector3(S, 3f, 0.1f), mWall);
                Box("EQA_WallW", o + new Vector3(-0.05f, 1.5f, S / 2f), new Vector3(0.1f, 3f, S), mWall);
                Box("EQA_WallE", o + new Vector3(S + 0.05f, 1.5f, S / 2f), new Vector3(0.1f, 3f, S), mWall);
                // 很弱的冷色補光：沒有提燈時還隱約看得到輪廓（A 類一般互動要在暗處也做得到）。沒有影子，不會閃。
                var fill = new GameObject("EQA_Fill").AddComponent<Light>();
                fill.transform.SetParent(EnergyQARoot, false);
                fill.transform.position = o + new Vector3(S / 2f, 2.8f, S / 2f);
                fill.type = LightType.Point;
                fill.range = 11f;
                fill.intensity = 0.3f;
                fill.color = new Color(0.6f, 0.68f, 0.9f);
                fill.shadows = LightShadows.None;
                q.Fill = fill;

                // 放提燈的位置：地上（圓墊）、桌上。放下後用同一盞燈（V2PlacedLantern）、同一句「E 把提燈拿回來」。
                q.FloorSpotAt = o + new Vector3(2.4f, 0f, 3.2f);
                var rug = Cyl("EQA_FloorSpot", q.FloorSpotAt + Vector3.up * 0.01f, new Vector3(0.7f, 0.01f, 0.7f), mRug);
                rug.gameObject.AddComponent<BoxCollider>().size = new Vector3(1f, 6f, 1f);
                q.FloorSpot = rug.gameObject.AddComponent<LanternUsable>();
                q.FloorSpot.Label = "地上的圓墊";
                Usables.Add(q.FloorSpot);
                var tb = o + new Vector3(7.4f, 0f, 3.2f);
                Box("EQA_Table", tb + new Vector3(0f, 0.74f, 0f), new Vector3(1.4f, 0.05f, 0.8f), mWood);
                foreach (var lx in new[] { -0.62f, 0.62f }) foreach (var lz in new[] { -0.32f, 0.32f })
                    Box("EQA_TableLeg", tb + new Vector3(lx, 0.36f, lz), new Vector3(0.05f, 0.72f, 0.05f), mWood);
                q.TableSpotAt = tb + new Vector3(-0.35f, 0.765f, 0f);
                var mat = Box("EQA_TableSpot", q.TableSpotAt + Vector3.up * 0.005f, new Vector3(0.3f, 0.01f, 0.3f), mRug);
                mat.GetComponent<BoxCollider>().size = new Vector3(1f, 8f, 1f);
                q.TableSpot = mat.gameObject.AddComponent<LanternUsable>();
                q.TableSpot.Label = "桌上的墊子";
                Usables.Add(q.TableSpot);

                // A. 一般物理互動：桌上的杯子（拿起／放回）、矮櫃抽屜、可以抓起來丟的木箱。
                var cup = Cyl("EQA_Cup", tb + new Vector3(0.4f, 0.82f, -0.1f), new Vector3(0.08f, 0.055f, 0.08f), mRed);
                cup.gameObject.AddComponent<CapsuleCollider>();
                q.Cup = AddPickup(cup, "杯子", "eqa.cup", null);
                var cb = o + new Vector3(1.4f, 0f, 9.4f);
                Box("EQA_Cabinet", cb + new Vector3(0f, 0.38f, 0.05f), new Vector3(0.9f, 0.76f, 0.5f), mWood);
                var drawer = Group("EQA_Drawer", cb + new Vector3(0f, 0.62f, -0.22f));
                Box("EQA_DrawerFront", cb + new Vector3(0f, 0.62f, -0.22f), new Vector3(0.8f, 0.16f, 0.06f), mWood, true, null, drawer);
                Box("EQA_DrawerBottom", cb + new Vector3(0f, 0.55f, 0f), new Vector3(0.76f, 0.02f, 0.42f), mWood, false, null, drawer);
                Box("EQA_DrawerKnob", cb + new Vector3(0f, 0.62f, -0.27f), new Vector3(0.08f, 0.03f, 0.03f), mDark, false, null, drawer);
                q.Drawer = AddToggle(drawer, LanternToggle.Kind.Slide, "抽屜", "eqa.drawer");
                q.Drawer.ClosedLocal = drawer.localPosition;
                q.Drawer.OpenLocal = drawer.localPosition + new Vector3(0f, 0f, -0.38f);
                var crate = Group("EQA_Crate", o + new Vector3(8.6f, 0.25f, 6.8f));
                Box("EQA_CrateMesh", o + new Vector3(8.6f, 0.25f, 6.8f), new Vector3(0.5f, 0.5f, 0.5f), mWood, false, null, crate);
                q.Crate = MakeMovable(crate, "木箱", new Bounds(o + new Vector3(8.6f, 0.25f, 6.8f), new Vector3(0.5f, 0.5f, 0.5f)));

                // B. 記憶顯形：矮櫃上的便條（紙上的字＋只在燈光下浮現的那幾行；測試用佔位文字）。
                var note = Box("EQA_Note", cb + new Vector3(0.2f, 0.77f, 0f), new Vector3(0.2f, 0.01f, 0.14f), mPaper);
                q.Note = AddInspect(note, LanternInspectable.Kind.Pages, "便條（測試）", new[] { "（測試）紙上的字：沒有光也看得到。", "（測試）背面：沒有光也看得到。" });
                q.Note.EventId = "eqa.note";
                q.Note.MemoryPages = new[] { "（測試）記憶內容第一頁：只在提燈的光下浮現。", "（測試）記憶內容第二頁：熄燈淡出，燈亮回來接著看。" };

                // C. 細部操作：牆上的刻度盤（按住 E 對刻度；有光才會前進，沒光先停）。
                var dial = Cyl("EQA_Dial", o + new Vector3(4.6f, 1.3f, S - 0.08f), new Vector3(0.36f, 0.03f, 0.36f), mBrass, new Vector3(90f, 0f, 0f));
                dial.gameObject.AddComponent<BoxCollider>().size = new Vector3(1f, 3f, 1f);
                Box("EQA_DialNeedle", o + new Vector3(4.6f, 1.38f, S - 0.11f), new Vector3(0.015f, 0.16f, 0.01f), mDark, false);
                q.FineDial = dial.gameObject.AddComponent<LanternUsable>();
                q.FineDial.Label = "刻度盤";
                Usables.Add(q.FineDial);

                // D. 塑形結構：兩座 0.5 m 高的記憶平台（照到才存在）。左＝沒錨定（沒光會慢慢不穩），右＝可以錨定。
                q.Loose = MemoryBox("EQA_LoosePlatform", "記憶中的平台（沒錨定）", o + new Vector3(3.2f, 0.25f, 6.6f), new Vector3(1.3f, 0.5f, 1.3f), mMem);
                q.Anchorable = MemoryBox("EQA_AnchorPlatform", "記憶中的平台（可錨定）", o + new Vector3(6.2f, 0.25f, 6.6f), new Vector3(1.3f, 0.5f, 1.3f), mMem);
                q.Loose.StandBuffer = q.Anchorable.StandBuffer = 2.5f;
                var post = Box("EQA_AnchorPost", o + new Vector3(7.2f, 0.5f, 5.6f), new Vector3(0.14f, 1.0f, 0.14f), mBrass);
                q.AnchorBtn = post.gameObject.AddComponent<LanternUsable>();
                q.AnchorBtn.Label = "錨定樁";
                Usables.Add(q.AnchorBtn);

                // QA 面板（西牆的按鈕，E 使用）。
                Box("EQA_PanelBoard", o + new Vector3(0.06f, 1.4f, 5f), new Vector3(0.04f, 1.3f, 4.2f), mDark, false);
                LanternUsable Btn(string n, float z, float y) { var t = Box("EQA_Btn_" + n, o + new Vector3(0.1f, y, z), new Vector3(0.06f, 0.22f, 0.5f), mBtn); var u = t.gameObject.AddComponent<LanternUsable>(); u.Label = n; Usables.Add(u); return u; }
                q.Refill = Btn("能量：補滿", 3.4f, 1.75f);
                q.Set20 = Btn("能量：設為 20%", 4.2f, 1.75f);
                q.Set3 = Btn("能量：設為 3%", 5.0f, 1.75f);
                q.ResetFirstDark = Btn("重設第一次熄燈字幕", 5.8f, 1.75f);
                q.DrainCycle = Btn("消耗時間", 3.8f, 1.25f);
                q.RechargeCycle = Btn("恢復時間", 4.6f, 1.25f);
                q.AgeCycle = Btn("切換年齡", 5.4f, 1.25f);
            }
            finally { into = saved; }
            q.Spawn = o + new Vector3(S / 2f, 0.05f, 1.4f);
            var mark = new GameObject("Mark_EnergyQA").transform;
            mark.SetParent(EnergyQARoot, false);
            mark.position = q.Spawn;
            mark.rotation = Quaternion.identity;
            Marks["EnergyQA"] = mark;
            EnergyQA = q;
            Physics.SyncTransforms();
            return q;
        }
    }
}
