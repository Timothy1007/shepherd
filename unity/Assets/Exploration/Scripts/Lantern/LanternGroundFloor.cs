using System.Collections.Generic;
using System.Linq;
using Shepherd.Battle.UI.Arena;
using UnityEngine;
using Mode = Shepherd.Exploration.Lantern.LanternReveal.Mode;

namespace Shepherd.Exploration.Lantern
{
    // =====================================================================================
    // Case01 一樓 Phase 2（2026-12-08）：把 Phase 1 的共用互動接進正式的客廳與廚房。
    // 規格：docs/level/CASE01_GROUND_FLOOR_IMPLEMENTATION_ROADMAP_2026-12-07.md §2、§4 Phase 2；設計總綱 §16。
    //   現有模型已經有分開零件的門：直接加鉸鏈開關（高櫃上下門、水槽櫃門、餐邊櫃下門、電視櫃門）。
    //   模型做不到的：先用灰盒頂替，只驗證玩法（冰箱整台一塊 → 灰盒冰箱＋保鮮盒；鐵盒蓋沒分開 → 灰盒鐵盒＋信封、鑰匙；
    //   炒鍋沒有蓋子 → 灰盒鍋蓋；杯子不存在 → 灰盒杯子）。下一輪美術再換成單獨建模的正式模型。
    //   月曆可以近看；扶手椅可以坐下（客廳的成長事件，事件本身在 LanternPrototypeQA.HomeEvents）。
    // 只在正式布局（餐廳 B、廚房 B）下建；房子重建後再建一次。
    // =====================================================================================
    public sealed partial class LanternGraybox
    {
        public sealed class GroundFloorProps
        {
            public LanternToggle FridgeDoor, CupboardHigh, CupboardLow, SinkDoorA, SinkDoorB, SideboardA, SideboardB, TvDoorA, TvDoorB, TinLid, WokLid;
            public LanternPickup FoodBox, Cup;
            public LanternInspectable Calendar, Envelope, Key;
            public LanternUsable Armchair;
            /// <summary>坐在扶手椅上時腳的位置（地面高度）、面向、椅墊頂的高度；起身後站的位置。</summary>
            public Vector3 SeatSpot, StandSpot;
            public float SeatYaw, SeatTopY;
            /// <summary>鐵盒在高櫃頂上時，手要伸到的高度（拿下來之後就不限）。</summary>
            public float TinHomeReach = float.NegativeInfinity;
            public readonly List<LanternToggle> Doors = new List<LanternToggle>();
        }

        /// <summary>正式客廳與廚房的互動道具（null＝還沒建，或不是正式布局）。</summary>
        public GroundFloorProps Home { get; private set; }
        private int homeInteractRoot;

        private static Bounds RB(Transform t, bool enabledOnly = false)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true).Where(r => !enabledOnly || r.enabled).ToArray();
            if (rs.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        /// <summary>水平面上最接近的座標軸方向（+x、-x、+z、-z）。</summary>
        private static Vector3 AxisDir(Vector3 v)
        {
            v.y = 0f;
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.z)) return new Vector3(Mathf.Sign(v.x == 0f ? 1f : v.x), 0f, 0f);
            return new Vector3(0f, 0f, Mathf.Sign(v.z == 0f ? 1f : v.z));
        }

        private static float Along(Bounds b, Vector3 axis) => Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(axis.x), Mathf.Abs(axis.y), Mathf.Abs(axis.z))));

        public void BuildHomeInteractables()
        {
            if (V2Root == null || homeInteractRoot == V2Root.GetInstanceID()) return;
            if (!DiningLayoutIsB || !KitchenLayoutIsB) return;
            homeInteractRoot = V2Root.GetInstanceID();
            Toggles.RemoveAll(x => x == null);
            Inspectables.RemoveAll(x => x == null);
            Usables.RemoveAll(x => x == null);
            Pickups.RemoveAll(x => x == null);
            var saved = into;
            into = V2Root;
            var h = new GroundFloorProps();
            try
            {
                Transform Find(string n) => V2Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n && t.parent == V2Root);
                var anom = new Color(0.55f, 0.55f, 0.55f);
                Material M(string n, Color c) => Mat("GF_" + n, Mode.Dual, c, anom, null, null, 0.45f, 0.4f, 0f);
                var mWhite = M("FridgeWhite", new Color(0.93f, 0.93f, 0.9f));
                var mInner = M("FridgeInner", new Color(0.82f, 0.85f, 0.86f));
                var mDark = M("Dark", new Color(0.16f, 0.15f, 0.15f));
                var mCavity = Mat("GF_Cavity", Mode.Dual, new Color(0.07f, 0.06f, 0.05f), new Color(0.08f, 0.08f, 0.08f), null, null, 0.1f, 0.1f, 0f);
                var mFood = M("FoodBox", new Color(0.9f, 0.92f, 0.88f));
                var mTape = M("Tape", new Color(0.95f, 0.85f, 0.55f));
                var mTin = M("Tin", new Color(0.27f, 0.42f, 0.6f));
                var mPaper = M("Paper", new Color(0.95f, 0.92f, 0.84f));
                var mBrass = M("Brass", new Color(0.78f, 0.62f, 0.3f));
                var mCup = M("Cup", new Color(0.9f, 0.88f, 0.82f));
                var mLid = M("WokLid", new Color(0.55f, 0.56f, 0.58f));

                // ---------- 廚房：灰盒冰箱（門＋層板＋保鮮盒）----------
                var fridge = Find("V2FridgeModel");
                if (fridge != null)
                {
                    var fb = RB(fridge);
                    var kc = V2KitchenRoom.size.sqrMagnitude > 0f ? V2KitchenRoom.center : fb.center + Vector3.left;
                    var f = AxisDir(kc - fb.center);                      // 冰箱正面朝向廚房中間
                    var r = Vector3.Cross(Vector3.up, f);
                    float W = Along(fb, r) * 2f, D = Along(fb, f) * 2f, H = fb.size.y;
                    var o = new Vector3(fb.center.x, fb.min.y, fb.center.z);
                    var rot = Quaternion.LookRotation(f);
                    var e = rot.eulerAngles;
                    var g = new GameObject("GF_Fridge").transform; g.SetParent(V2Root, false); g.position = o; g.rotation = rot;
                    Vector3 P(float x, float y, float z) => o + r * x + Vector3.up * y + f * z;
                    Transform FB(string n, float x, float y, float z, float sx, float sy, float sz, Material m, bool col = true, Transform parent = null)
                        => Box(n, P(x, y, z), new Vector3(sx, sy, sz), m, col, e, parent ?? g);
                    const float wall = 0.04f, door = 0.05f;
                    float bodyD = D - door;
                    float bz = -D / 2f + bodyD / 2f;
                    FB("GF_FridgeBack", 0f, H / 2f, -D / 2f + wall / 2f, W, H, wall, mWhite);
                    FB("GF_FridgeSideL", -W / 2f + wall / 2f, H / 2f, bz, wall, H, bodyD, mWhite);
                    FB("GF_FridgeSideR", W / 2f - wall / 2f, H / 2f, bz, wall, H, bodyD, mWhite);
                    FB("GF_FridgeTop", 0f, H - wall / 2f, bz, W, wall, bodyD, mWhite);
                    FB("GF_FridgeBottom", 0f, 0.06f, bz, W, 0.12f, bodyD, mWhite);
                    FB("GF_FridgeInside", 0f, H / 2f, -D / 2f + wall + 0.003f, W - 2f * wall, H - 0.16f, 0.004f, mInner, false);
                    float shelfY = 0.86f, shelf2 = 1.32f;
                    FB("GF_FridgeShelf", 0f, shelfY, bz + 0.01f, W - 2f * wall, 0.02f, bodyD - 0.06f, mInner);
                    FB("GF_FridgeShelf2", 0f, shelf2, bz + 0.01f, W - 2f * wall, 0.02f, bodyD - 0.06f, mInner);
                    FB("GF_FridgeFreezerLine", 0f, H - 0.42f, bz + 0.01f, W - 2f * wall, 0.03f, bodyD - 0.04f, mInner);
                    var hinge = new GameObject("GF_FridgeHinge").transform;
                    hinge.SetParent(g, false);
                    hinge.position = P(-W / 2f, 0f, D / 2f);
                    hinge.rotation = rot;
                    FB("GF_FridgeDoor", 0f, H / 2f, D / 2f - door / 2f, W, H, door, mWhite, true, hinge);
                    FB("GF_FridgeHandle", W / 2f - 0.07f, 1.05f, D / 2f + 0.02f, 0.03f, 0.4f, 0.03f, mDark, false, hinge);
                    FB("GF_FridgeDoorShelf", 0f, 1.0f, D / 2f - door - 0.04f, W - 0.14f, 0.02f, 0.08f, mInner, false, hinge);
                    h.FridgeDoor = AddToggle(hinge, LanternToggle.Kind.Rotate, "冰箱門", "kitchen.fridge");
                    h.FridgeDoor.OpenRot = hinge.localRotation * Quaternion.Euler(0f, Mathf.Sign(Vector3.Cross(r, f).y) * 105f, 0f);
                    h.Doors.Add(h.FridgeDoor);
                    // 冰箱裡：保鮮盒（中層，三個年齡都搆得到）。拿起來會拿到眼前看日期，和客廳的月曆對照。
                    var food = new GameObject("GF_FoodBox").transform;
                    food.SetParent(g, false);
                    food.position = P(0.05f, shelfY + 0.01f, bz + 0.02f);
                    food.rotation = rot;
                    FB("GF_FoodBoxBody", 0.05f, shelfY + 0.01f + 0.05f, bz + 0.02f, 0.22f, 0.1f, 0.16f, mFood, true, food);
                    FB("GF_FoodBoxTape", 0.05f, shelfY + 0.01f + 0.101f, bz + 0.02f, 0.12f, 0.003f, 0.04f, mTape, false, food);
                    h.FoodBox = AddPickup(food, "保鮮盒", "kitchen.foodBox", h.FridgeDoor);
                    h.FoodBox.InspectOnPickup = true;
                    var fi = food.gameObject.AddComponent<LanternInspectable>();
                    fi.Type = LanternInspectable.Kind.Pages;
                    fi.Title = "保鮮盒";
                    fi.EventId = "kitchen.foodBox";
                    fi.Pages = new[] { "（盒蓋上貼著一段膠帶，寫著日期：10／19）", "（裡面的菜還沒動過。——佔位，內容待劇本）" };
                    // 原本的冰箱模型（整台一塊、門沒分開）先藏起來；碰撞改用上面的灰盒。
                    foreach (var rr in fridge.GetComponentsInChildren<Renderer>(true)) rr.enabled = false;
                    foreach (var c in fridge.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                }

                // ---------- 現有模型的分件門：加鉸鏈 ----------
                var cup = Find("V2TallCupboard");
                if (cup != null)
                {
                    h.CupboardHigh = HingeModelDoor(cup, "DoorHigh", new[] { "Knob" }, "高櫃上門", "kitchen.cupboardHigh", mCavity);
                    h.CupboardLow = HingeModelDoor(cup, "DoorLow", new[] { "Knob" }, "高櫃下門", "kitchen.cupboardLow", mCavity);
                    // 高櫃的碰撞維持原本隱藏的方塊（V2TallCabinet，K2 的碰撞不變；它在門的後面、比櫃頂矮），門有自己的碰撞。
                }
                var sink = Find("V2SinkUnit");
                if (sink != null)
                {
                    h.SinkDoorA = HingeModelDoor(sink, "Door", new[] { "Pull" }, "水槽下的櫃門", "kitchen.sinkDoorA", mCavity);
                    h.SinkDoorB = HingeModelDoor(sink, "Door.001", new[] { "Pull" }, "水槽下的櫃門", "kitchen.sinkDoorB", mCavity);
                    FitBodyCollider(sink);
                }
                var sb = Find("DN_Sideboard");
                if (sb != null)
                {
                    h.SideboardA = HingeModelDoor(sb, "Door.002", new[] { "DoorKnob", "DoorPanel" }, "餐邊櫃的門", "living.sideboardA", mCavity);
                    h.SideboardB = HingeModelDoor(sb, "Door.003", new[] { "DoorKnob", "DoorPanel" }, "餐邊櫃的門", "living.sideboardB", mCavity);
                    FitBodyCollider(sb);
                }
                var tv = Find("V2TVCabinet");
                if (tv != null && tv.gameObject.activeInHierarchy)
                {
                    h.TvDoorA = HingeModelDoor(tv, "CabDoorL", new[] { "Knob" }, "電視櫃的門", "living.tvDoorL", mCavity);
                    h.TvDoorB = HingeModelDoor(tv, "CabDoorR", new[] { "Knob" }, "電視櫃的門", "living.tvDoorR", mCavity);
                    FitBodyCollider(tv);
                }
                foreach (var d in new[] { h.CupboardHigh, h.CupboardLow, h.SinkDoorA, h.SinkDoorB, h.SideboardA, h.SideboardB, h.TvDoorA, h.TvDoorB }) if (d != null) h.Doors.Add(d);

                // ---------- 廚房：灰盒鐵盒（蓋子掀得開，裡面有信封與鑰匙）----------
                var tin = V2CookieTin;
                if (tin != null)
                {
                    var tb = RB(tin.transform);
                    float yaw = tin.transform.eulerAngles.y;
                    var rot = Quaternion.Euler(0f, yaw, 0f);
                    var e = new Vector3(0f, yaw, 0f);
                    var r = rot * Vector3.right; var fw = rot * Vector3.forward;
                    var g = new GameObject("GF_TinGreybox").transform;
                    g.SetParent(tin.transform, true);
                    g.localScale = Vector3.one / Mathf.Max(1e-4f, tin.transform.lossyScale.x);
                    g.rotation = rot;
                    float W = Mathf.Max(0.14f, Mathf.Min(tb.size.x, tb.size.z)), Ht = Mathf.Max(0.08f, tb.size.y);
                    var o = new Vector3(tb.center.x, tb.min.y, tb.center.z);
                    Vector3 P(float x, float y, float z) => o + r * x + Vector3.up * y + fw * z;
                    const float t = 0.008f;
                    float lidH = 0.022f, baseH = Ht - lidH;
                    Box("GF_TinBottom", P(0f, t / 2f, 0f), new Vector3(W, t, W), mTin, false, e, g);
                    Box("GF_TinWallF", P(0f, baseH / 2f, -W / 2f + t / 2f), new Vector3(W, baseH, t), mTin, false, e, g);
                    Box("GF_TinWallB", P(0f, baseH / 2f, W / 2f - t / 2f), new Vector3(W, baseH, t), mTin, false, e, g);
                    Box("GF_TinWallL", P(-W / 2f + t / 2f, baseH / 2f, 0f), new Vector3(t, baseH, W), mTin, false, e, g);
                    Box("GF_TinWallR", P(W / 2f - t / 2f, baseH / 2f, 0f), new Vector3(t, baseH, W), mTin, false, e, g);
                    // 拿鐵盒用的碰撞：包住盒身（蓋子另外有自己的碰撞；打開時正對著裡面的信封、鑰匙會先給它們，見 LanternActions.FindAimedOf）。
                    foreach (var c in tin.GetComponents<BoxCollider>()) Object.DestroyImmediate(c);
                    var bc = tin.gameObject.AddComponent<BoxCollider>();
                    var ls = tin.transform.lossyScale;
                    bc.center = tin.transform.InverseTransformPoint(P(0f, baseH / 2f, 0f));
                    bc.size = new Vector3(W / ls.x, baseH / ls.y, W / ls.z);
                    var lidHinge = new GameObject("GF_TinLidHinge").transform;
                    lidHinge.SetParent(g, false);
                    lidHinge.position = P(0f, baseH, W / 2f);
                    lidHinge.rotation = rot;
                    Box("GF_TinLid", P(0f, baseH + lidH / 2f, 0f), new Vector3(W + 0.008f, lidH, W + 0.008f), mTin, true, e, lidHinge);
                    h.TinLid = AddToggle(lidHinge, LanternToggle.Kind.Rotate, "鐵盒的蓋子", "kitchen.cookieTinLid");
                    h.TinLid.OpenVerb = "掀開"; h.TinLid.CloseVerb = "蓋上";
                    h.TinLid.OpenRot = lidHinge.localRotation * Quaternion.Euler(110f, 0f, 0f);   // 蓋子往前伸：繞 x 正轉＝前緣往上掀
                    var env = Box("GF_Envelope", P(-0.01f, t + 0.006f, -0.01f), new Vector3(W * 0.78f, 0.008f, W * 0.55f), mPaper, true, e, g);
                    h.Envelope = AddInspect(env, LanternInspectable.Kind.Pages, "信封", new[] { "（信封裡的信。——佔位，內容待劇本）", "（第二頁。——佔位）" });
                    h.Envelope.EventId = "kitchen.envelope";
                    h.Envelope.Inside = h.TinLid;
                    var key = Box("GF_Key", P(W * 0.22f, t + 0.016f, W * 0.2f), new Vector3(0.05f, 0.006f, 0.018f), mBrass, true, e + new Vector3(0f, 25f, 0f), g);
                    h.Key = AddInspect(key, LanternInspectable.Kind.Object, "鑰匙", null);
                    h.Key.EventId = "kitchen.key";
                    h.Key.Inside = h.TinLid;
                    // 原本的鐵盒模型（蓋子沒分開）先藏起來。
                    foreach (var rr in tin.GetComponentsInChildren<Renderer>(true)) if (!rr.transform.IsChildOf(g)) rr.enabled = false;
                    h.TinHomeReach = tin.ReachY;
                }

                // ---------- 廚房：炒鍋的灰盒鍋蓋（往上掀）----------
                var wok = Find("V2Wok");
                if (wok != null)
                {
                    var wb = RB(wok);
                    float dia = Mathf.Min(wb.size.x, wb.size.z) * 0.78f;
                    // 子物件掛在沒有縮放的空物件下（掛在有縮放的圓盤下會被拉變形）。
                    var lid = new GameObject("GF_WokLid").transform;
                    lid.SetParent(V2Root, false);
                    lid.position = new Vector3(wb.center.x, wb.max.y + 0.01f, wb.center.z);
                    Cyl("GF_WokLidDisc", lid.position, new Vector3(dia, 0.012f, dia), mLid, null, lid);
                    Ball("GF_WokLidKnob", lid.position + Vector3.up * 0.035f, new Vector3(0.05f, 0.035f, 0.05f), mDark, lid);
                    var lc = lid.gameObject.AddComponent<BoxCollider>();
                    lc.center = Vector3.up * 0.02f;
                    lc.size = new Vector3(dia, 0.07f, dia);
                    h.WokLid = AddToggle(lid, LanternToggle.Kind.Slide, "鍋蓋", "kitchen.wokLid");
                    h.WokLid.OpenVerb = "掀起"; h.WokLid.CloseVerb = "蓋回";
                    var away = V2KitchenRoom.size.sqrMagnitude > 0f ? AxisDir(V2KitchenRoom.center - wb.center) : Vector3.right;
                    h.WokLid.OpenLocal = h.WokLid.ClosedLocal + lid.parent.InverseTransformVector(Vector3.up * 0.2f + away * 0.12f);
                }

                // ---------- 廚房：灰盒杯子（廚房的成長事件：拿起來、放回原處）----------
                var bowl = Find("V2KitchenBowl");
                var kroom = V2KitchenRoom;
                Vector3? cupAt = null;
                if (bowl != null)
                {
                    var bb = RB(bowl);
                    var inward = kroom.size.sqrMagnitude > 0f ? AxisDir(kroom.center - bb.center) : Vector3.right;
                    // 碗在水槽旁的檯面上：杯子放在碗旁邊、離水槽遠的那一側（備料檯面），和碗一樣坐在檯面上。
                    var sinkT = Find("V2SinkUnit");
                    var side = Vector3.Cross(Vector3.up, inward);
                    if (sinkT != null && Vector3.Dot(RB(sinkT).center - bb.center, side) > 0f) side = -side;
                    var spot = bb.center + inward * 0.15f + side * 0.12f;
                    cupAt = new Vector3(spot.x, bb.min.y, spot.z);
                }
                if (cupAt.HasValue)
                {
                    var c = new GameObject("GF_Cup").transform;
                    c.SetParent(V2Root, false);
                    c.position = cupAt.Value;
                    Cyl("GF_CupBody", cupAt.Value + Vector3.up * 0.05f, new Vector3(0.08f, 0.05f, 0.08f), mCup, null, c);
                    Box("GF_CupHandle", cupAt.Value + new Vector3(0.05f, 0.055f, 0f), new Vector3(0.02f, 0.05f, 0.012f), mCup, false, null, c);
                    var cc = c.gameObject.AddComponent<CapsuleCollider>();
                    cc.center = Vector3.up * 0.05f; cc.radius = 0.045f; cc.height = 0.11f;
                    h.Cup = AddPickup(c, "杯子", "kitchen.cup", null);
                }

                // ---------- 客廳：月曆（近看）----------
                var cal = Find("V2DiningCalendar");
                if (cal != null && cal.gameObject.activeInHierarchy)
                {
                    if (cal.GetComponent<Collider>() == null) cal.gameObject.AddComponent<BoxCollider>();
                    h.Calendar = cal.gameObject.AddComponent<LanternInspectable>();
                    h.Calendar.Type = LanternInspectable.Kind.Pages;
                    h.Calendar.Title = "月曆";
                    h.Calendar.EventId = "living.calendar";
                    h.Calendar.Pages = new[] { "（月曆停在十月。19 日，星期日。）" };
                    Inspectables.Add(h.Calendar);
                }

                // ---------- 客廳：扶手椅（坐下）----------
                var arm = Find("DN_Armchair");
                if (arm != null)
                {
                    var seat = arm.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name.StartsWith("SeatCushion"));
                    var back = arm.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name.StartsWith("BackCushion"));
                    var ab = RB(arm);
                    var sbnd = seat != null ? seat.bounds : new Bounds(ab.center, ab.size * 0.5f);
                    var face = back != null ? sbnd.center - back.bounds.center : arm.forward;
                    face.y = 0f;
                    if (face.sqrMagnitude < 1e-6f) face = arm.forward;
                    face.Normalize();
                    h.SeatYaw = Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg;
                    h.SeatTopY = sbnd.max.y;
                    h.SeatSpot = new Vector3(sbnd.center.x, ab.min.y, sbnd.center.z) + face * 0.04f;
                    // 起身的位置：前方、左邊、右邊裡面最空的那一個（使用者 2026-12-08：往前站起來離電視太近）。不動家具布局。
                    var flatC = new Vector3(ab.center.x, ab.min.y, ab.center.z);
                    var sideAx = Vector3.Cross(Vector3.up, face);
                    var cands = new[]
                    {
                        flatC + sideAx * (Along(ab, AxisDir(sideAx)) + 0.42f) + face * 0.15f,
                        flatC - sideAx * (Along(ab, AxisDir(sideAx)) + 0.42f) + face * 0.15f,
                        flatC + face * (Along(ab, AxisDir(face)) + 0.42f),
                    };
                    Physics.SyncTransforms();
                    int mask = ~(1 << LanternRig.ViewLayer);
                    float Clearance(Vector3 feet)
                    {
                        float best = 0f;
                        for (float rr = 0.36f; rr <= 1.2f; rr += 0.06f)
                        {
                            bool hitAny = Physics.OverlapCapsule(feet + Vector3.up * (rr + 0.08f), feet + Vector3.up * Mathf.Max(rr + 0.08f, 1.8f - rr), rr, mask, QueryTriggerInteraction.Ignore)
                                .Any(cl => cl.enabled && !cl.transform.IsChildOf(arm));
                            if (hitAny) break;
                            best = rr;
                        }
                        return best;
                    }
                    float bestC = -1f;
                    foreach (var cnd in cands) { float cl = Clearance(cnd); if (cl > bestC + 0.05f) { bestC = cl; h.StandSpot = cnd; } }
                    h.Armchair = arm.gameObject.AddComponent<LanternUsable>();
                    h.Armchair.Label = "扶手椅";
                    Usables.Add(h.Armchair);
                }
            }
            finally { into = saved; }
            Home = h;
            Physics.SyncTransforms();
        }

        /// <summary>
        /// 模型裡已經分開的門：在門的鉸鏈邊加一個轉軸，門（和它的把手、門板）掛上去，E 開關。
        /// 鉸鏈在把手的另一邊；往外（離開櫃身）轉 100°。門後面貼一片深色（看起來是櫃子裡面）。
        /// </summary>
        private LanternToggle HingeModelDoor(Transform model, string doorName, string[] extraPrefixes, string label, string id, Material cavity)
        {
            var door = model.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name == doorName);
            if (door == null) return null;
            Physics.SyncTransforms();
            var body = RB(model);
            var db = door.bounds;
            // 門的正面朝外：門板最薄的那個水平方向，往離開櫃身中心的那一側。
            bool thinX = db.size.x < db.size.z;
            var f = thinX ? new Vector3(Mathf.Sign(db.center.x - body.center.x + 1e-5f), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(db.center.z - body.center.z + 1e-5f));
            var w = new Vector3(Mathf.Abs(f.z), 0f, Mathf.Abs(f.x));           // 門寬的方向
            // 跟著這扇門動的小零件：中心落在門的範圍裡（寬、高）的把手、門板。
            var extras = model.GetComponentsInChildren<Renderer>(true)
                .Where(x => x != door && extraPrefixes.Any(p => x.name.StartsWith(p)))
                .Where(x =>
                {
                    var c = x.bounds.center;
                    float dw = Mathf.Abs(Vector3.Dot(c - db.center, w)), dy = Mathf.Abs(c.y - db.center.y);
                    float df = Vector3.Dot(c - db.center, f);
                    return dw <= Along(db, w) + 0.01f && dy <= db.extents.y + 0.01f && df > -Along(db, f) - 0.02f;
                })
                .Where(x => !x.transform.IsChildOf(door.transform) && x.GetComponentInParent<LanternToggle>() == null)
                .ToList();
            var knob = extras.FirstOrDefault(x => x.name.Contains("Knob") || x.name.Contains("Pull"));
            float side = knob != null ? -Mathf.Sign(Vector3.Dot(knob.bounds.center - db.center, w)) : -1f;
            if (side == 0f) side = -1f;
            var hingePos = db.center + w * side * Along(db, w) + f * Along(db, f);
            var hinge = new GameObject(doorName + "_Hinge").transform;
            hinge.SetParent(model, true);
            hinge.position = hingePos;
            hinge.rotation = model.rotation;
            hinge.localScale = Vector3.one;
            door.transform.SetParent(hinge, true);
            foreach (var x in extras) if (!x.transform.IsChildOf(hinge)) x.transform.SetParent(hinge, true);
            // 門的碰撞（在轉軸下，跟著轉）。
            var col = hinge.gameObject.AddComponent<BoxCollider>();
            var lsc = hinge.lossyScale;
            col.center = hinge.InverseTransformPoint(db.center);
            var sz = Quaternion.Inverse(hinge.rotation) * db.size;
            col.size = new Vector3(Mathf.Abs(sz.x) / lsc.x, Mathf.Abs(sz.y) / lsc.y, Mathf.Max(0.01f, Mathf.Abs(sz.z)) / lsc.z);
            // 門後面：深色的一片（關著時藏在門的厚度裡，打開才看得到）。
            var back = db.center - f * (Along(db, f) - 0.002f);
            var cs = w * (Along(db, w) * 2f - 0.02f) + Vector3.up * (db.size.y - 0.02f) + f * 0.003f;
            Box(doorName + "_Cavity", back, new Vector3(Mathf.Abs(cs.x), Mathf.Abs(cs.y), Mathf.Abs(cs.z)), cavity, false, null, V2Root);
            List<(Bounds, Vector3)> list;
            if (!modelDoors.TryGetValue(model, out list)) modelDoors[model] = list = new List<(Bounds, Vector3)>();
            list.Add((db, f));
            var t = AddToggle(hinge, LanternToggle.Kind.Rotate, label, id);
            var wv = (db.center - hingePos); wv.y = 0f;
            float sign = Mathf.Sign(Vector3.Cross(wv, f).y);
            t.OpenRot = hinge.localRotation * Quaternion.Euler(0f, (sign == 0f ? 1f : sign) * 100f, 0f);
            // 手要伸到把手（沒有把手：門下緣上去一點）。
            t.ReachY = knob != null ? knob.bounds.min.y : db.min.y + 0.15f;
            return t;
        }

        private readonly Dictionary<Transform, List<(Bounds, Vector3)>> modelDoors = new Dictionary<Transform, List<(Bounds, Vector3)>>();

        /// <summary>模型根部的碰撞改成只包住櫃身、而且退到門板後面（不含掛在轉軸上的門），門才瞄得到。</summary>
        private void FitBodyCollider(Transform model)
        {
            foreach (var c in model.GetComponents<BoxCollider>()) Object.DestroyImmediate(c);
            var rs = model.GetComponentsInChildren<Renderer>(true).Where(r => r.enabled && !r.name.EndsWith("_Cavity") && r.GetComponentInParent<LanternToggle>() == null).ToArray();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            // 頂板、檯面常常比門往外凸一點：碰撞的正面退到門板背面，不然從正面先打到櫃身。
            if (modelDoors.TryGetValue(model, out var doors))
            {
                Vector3 mn = b.min, mx = b.max;
                // 門板背面＝門的厚度靠櫃身那一側。

                foreach (var (db, f) in doors)
                {
                    if (f.x > 0f) mx.x = Mathf.Min(mx.x, db.min.x); else if (f.x < 0f) mn.x = Mathf.Max(mn.x, db.max.x);
                    if (f.z > 0f) mx.z = Mathf.Min(mx.z, db.min.z); else if (f.z < 0f) mn.z = Mathf.Max(mn.z, db.max.z);
                }
                if (mx.x - mn.x > 0.05f && mx.z - mn.z > 0.05f) b.SetMinMax(mn, mx);
            }
            var box = model.gameObject.AddComponent<BoxCollider>();
            box.center = model.InverseTransformPoint(b.center);
            var ls = model.lossyScale;
            var size = Quaternion.Inverse(model.rotation) * b.size;
            box.size = new Vector3(Mathf.Abs(size.x) / ls.x, Mathf.Abs(size.y) / ls.y, Mathf.Abs(size.z) / ls.z);
        }
    }
}
