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
    // 第一次試玩之後（2026-12-08，使用者：互動多但沒有參與感）加上三個小謎題的道具：
    //   杯子真正的位置在最上層的架子（青春期踮腳放上去時長大）；三副碗筷收在下層架上，餐桌四個座位裡只有兩個是對的
    //   （提燈照到才看得到桌上的碗底痕跡）；鐵盒裡的鑰匙打開餐邊櫃中間的抽屜，裡面有便條。
    // 只在正式布局（餐廳 B、廚房 B）下建；房子重建後再建一次。
    // =====================================================================================
    public sealed partial class LanternGraybox
    {
        public sealed class GroundFloorProps
        {
            public LanternToggle FridgeDoor, CupboardHigh, CupboardLow, SinkDoorA, SinkDoorB, SideboardA, SideboardB, TvDoorA, TvDoorB, TinLid, WokLid;
            public LanternPickup FoodBox, Cup, Key;
            public LanternInspectable Calendar, Envelope;
            public LanternUsable Armchair;
            /// <summary>杯子真正的位置：廚房牆上最上層的架子（青春期踮腳放上去時長大）。</summary>
            public LanternPlaceSlot CupShelf;
            public Vector3 CupShelfSpot;
            /// <summary>廚房的小凳子（青春期墊腳把杯子放上最上層）與它在架子前該放的位置（地面、凳子底部中心）。</summary>
            public LanternMovable KitchenStool;
            public Vector3 StoolSpot;
            /// <summary>擺碗筷：廚房架上的三副碗筷、餐桌的四個座位（Correct＝那天晚上真的有人坐的位子；提燈照到才看得到桌上的痕跡）。</summary>
            public readonly List<LanternPickup> Bowls = new List<LanternPickup>();
            public readonly List<LanternPlaceSlot> Seats = new List<LanternPlaceSlot>();
            public readonly List<Vector3> SeatSpots = new List<Vector3>();
            public readonly List<Renderer> SeatRings = new List<Renderer>();
            public int CorrectSeatMask;
            /// <summary>餐邊櫃中間的抽屜：上鎖（Lock）→ 用鐵盒裡的鑰匙打開（Keyhole）→ 變成可以拉開的抽屜（Drawer），裡面有便條。</summary>
            public LanternUsable DrawerLock;
            public LanternPlaceSlot DrawerKeyhole;
            public LanternToggle Drawer;
            public LanternInspectable DrawerNote;
            public Transform DrawerSlide;
            public Vector3 DrawerOpenOffset;
            public Bounds DrawerFront;
            /// <summary>坐在扶手椅上時腳的位置（地面高度）、面向、椅墊頂的高度；起身後站的位置。</summary>
            public Vector3 SeatSpot, StandSpot;
            public float SeatYaw, SeatTopY;
            /// <summary>椅子正面（外框）到前方第一個家具的距離（量測用）。</summary>
            public float StandGap;
            /// <summary>椅子正前方第一個擋到的東西（量空間用）。</summary>
            public string StandGapBy;
            /// <summary>鐵盒在高櫃頂上時，手要伸到的高度（拿下來之後就不限）。</summary>
            public float TinHomeReach = float.NegativeInfinity;
            public readonly List<LanternToggle> Doors = new List<LanternToggle>();
            /// <summary>使用者 2026-12-09：廚房進門右邊擋視線的胖櫃子；側院門前倒下來的高櫃（扶起來 → 門才出現，幼年扶不動）。</summary>
            public Transform EntryCabinet, YardCabinet;
            public LanternUsable YardCabinetUse;
            public Vector3 YardCabinetUprightPos, YardCabinetPushedPos;
            public Quaternion YardCabinetUprightRot, YardCabinetLeanRot;
            public Vector3 YardCabinetLeanPos;
            /// <summary>0＝倒著（擋住門）、1＝正在扶起來、2＝立回角落了（門出現）。</summary>
            public int YardCabinetState;
            public float YardCabinetAnim = 1f;
            /// <summary>地下室（使用者 2026-12-09，LanternBasement.cs）。</summary>
            public BasementProps Basement;
        }

        /// <summary>
        /// 廚房兩個大櫃子（使用者 2026-12-09）：
        ///   進門右邊一座高櫃，側面朝門口突出來，擋住看向冰箱那一側的視線（走道照留）。
        ///   側院門前一座倒下來橫躺的高櫃（原本立在門邊角落）；扶起來立回角落之後，櫃子後面的門才會出現（外面進不來，幼年扶不動）。
        /// 模型先借用廚房原本的乾貨高櫃（v2_tall_cupboard），之後美術再換成各自的模型。
        /// </summary>
        /// <summary>進門右邊的胖櫃子：往北突出的寬度、東西向的深度、高度（約成人身高）。</summary>
        public const float EntryCabinetWide = 1.05f, EntryCabinetDeep = 0.62f, EntryCabinetHeight = 1.75f;

        private void BuildKitchenCabinets(GroundFloorProps h)
        {
            if (V2KitchenRoom.size.sqrMagnitude <= 0f) return;
            var door = V2Root.GetComponentsInChildren<Transform>(true).Where(t => t.name == "DN_ThresholdN").Select(t => t.position).DefaultIfEmpty(new Vector3(V2KitchenRoom.center.x, 0f, V2KitchenRoom.min.z)).First();
            // 進門右邊（東側）：又寬又胖的櫃子（使用者 2026-12-09 第二輪：原本太細長，擋不到視線）。
            // 正面朝西（朝門口的走道），背靠廚房南牆、往北突出 EntryCabinetWide，高度大約成人身高。
            var entry = CustomModel("V2EntryCabinet", "v2_tall_cupboard", Vector3.zero, -90f, true);
            if (entry != null)
            {
                var b = RB(entry);
                // 轉了 -90°：世界的 x 是模型的 z、世界的 z 是模型的 x。
                var ls = entry.localScale;
                entry.localScale = new Vector3(ls.x * EntryCabinetWide / b.size.z, ls.y * EntryCabinetHeight / b.size.y, ls.z * EntryCabinetDeep / b.size.x);
                b = RB(entry);
                float x0 = door.x + 0.47f + 0.33f;        // 門洞東緣再留 0.33 m（走道照留）
                float z0 = V2KitchenRoom.min.z + 0.08f;   // 貼著南牆
                entry.position += new Vector3(x0 - b.min.x, V2Origin.y - b.min.y, z0 - b.min.z);
                h.EntryCabinet = entry;
                // 米袋原本在冰箱西側（現在被胖櫃子占了）：移到門洞西邊的牆角。
                var rice = V2Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "V2RiceSack");
                if (rice != null)
                {
                    var rb = RB(rice);
                    rice.position += new Vector3(V2KitchenRoom.min.x + 0.85f - rb.center.x, 0f, V2KitchenRoom.min.z + 0.42f - rb.center.z);
                }
            }
            // 側院門：東牆封住的那段牆（KitchenYardSeal）就是門洞的位置（這裡不能用 HP，房子蓋完 HP 已經換回別的座標）。
            if (KitchenYardSeal == null) return;
            var sealB = RB(KitchenYardSeal);
            var yard = CustomModel("V2YardCabinet", "v2_tall_cupboard", Vector3.zero, -90f, true);
            if (yard != null)
            {
                var b = RB(yard);
                float wallIn = sealB.min.x - 0.02f;
                yard.position += new Vector3(wallIn - b.max.x, V2Origin.y - b.min.y, sealB.center.z - b.center.z);
                b = RB(yard);
                h.YardCabinetUprightPos = yard.position;
                h.YardCabinetUprightRot = yard.rotation;
                // 推開：往北滑，讓出門洞（門框外再留一點），但不碰到後牆。
                float push = sealB.extents.z + b.extents.z + 0.12f;
                push = Mathf.Min(push, V2KitchenRoom.max.z - 0.05f - b.max.z);
                h.YardCabinetPushedPos = yard.position + Vector3.forward * Mathf.Max(0.5f, push);
                // 倒下來（使用者 2026-12-09 第二輪）：原本立在門邊角落的櫃子往旁邊倒，側躺在牆邊、整個擋住門。
                // 不往房間裡倒：往西倒會橫在水槽、高櫃前的走道上。扶起來＝立回門邊的角落（YardCabinetPushedPos），一步就讓出門洞。
                var fall = Quaternion.AngleAxis(-90f, Vector3.right);   // 上方往 -z（南）倒（不再斜擺：斜了會擋到側院門前的走道）
                yard.rotation = fall * yard.rotation;
                var fb = RB(yard);
                yard.position += new Vector3(wallIn - fb.max.x, V2Origin.y - fb.min.y, sealB.center.z - fb.center.z);
                h.YardCabinetLeanRot = yard.rotation;
                h.YardCabinetLeanPos = yard.position;
                h.YardCabinet = yard;
                h.YardCabinetState = 0;
                h.YardCabinetAnim = 1f;
                var u = yard.gameObject.AddComponent<LanternUsable>();
                u.Label = "倒下的櫃子";
                h.YardCabinetUse = u;
                Usables.Add(u);
            }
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

        /// <summary>鐵盒放到書櫃頂靠北（靠走廊門那一頭）的空處；原處、搆得到的高度跟著改。</summary>
        private static void PlaceTinOnBookcase(LanternPickup tin, Transform bookcase)
        {
            var bb = RB(bookcase);
            var tb = RB(tin.transform);
            // 書櫃頂上有收音機、小檯燈之類的擺設（和書櫃是同一個模型）：用暫時的網格碰撞往下打，
            // 沿著書櫃長邊找最低（＝沒有擺東西）的那一段，鐵盒放在那裡（一樣低時偏好中間）。
            var temp = new List<MeshCollider>();
            foreach (var mf in bookcase.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; temp.Add(mc); }
            Physics.SyncTransforms();
            bool alongZ = bb.size.z >= bb.size.x;
            float half = Mathf.Max(0f, (alongZ ? bb.extents.z : bb.extents.x) - Mathf.Max(tb.extents.x, tb.extents.z) - 0.03f);
            var spot = new Vector3(bb.center.x, 0f, bb.center.z);
            float top = bb.max.y, best = float.PositiveInfinity;
            for (int i = 0; i <= 8; i++)
            {
                float k = Mathf.Lerp(-half, half, i / 8f);
                var p = new Vector3(bb.center.x + (alongZ ? 0f : k), bb.max.y + 0.5f, bb.center.z + (alongZ ? k : 0f));
                float worst = float.NegativeInfinity;   // 鐵盒底面四個角都要落在平面上
                foreach (var o in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                {
                    var q = p + new Vector3(o.x * tb.extents.x, 0f, o.y * tb.extents.z);
                    foreach (var hit in Physics.RaycastAll(q, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.collider is MeshCollider mc && temp.Contains(mc)) worst = Mathf.Max(worst, hit.point.y);
                }
                if (float.IsNegativeInfinity(worst)) continue;
                float score = worst + Mathf.Abs(k) * 0.01f;
                if (score < best) { best = score; top = worst; spot = new Vector3(p.x, 0f, p.z); }
            }
            foreach (var mc in temp) Object.DestroyImmediate(mc);
            // 書櫃的碰撞盒原本連頂上的收音機一起包進去：壓到書櫃頂面，鐵盒才不會埋在碰撞裡瞄不到。
            foreach (var box in bookcase.GetComponentsInChildren<BoxCollider>(true))
            {
                var cb = box.bounds;
                float sy = Mathf.Abs(box.transform.lossyScale.y);
                if (cb.max.y <= top + 0.01f || sy < 1e-4f || Vector3.Dot(box.transform.up, Vector3.up) < 0.99f) continue;
                float cut = (cb.max.y - top) / sy;
                var size = box.size; size.y = Mathf.Max(0.05f, size.y - cut); box.size = size;
                var cen = box.center; cen.y -= cut / 2f; box.center = cen;
            }
            Physics.SyncTransforms();
            tin.transform.position += new Vector3(spot.x - tb.center.x, top - tb.min.y + 0.002f, spot.z - tb.center.z);
            tin.ReachY = RB(tin.transform).min.y;
            tin.MoveHomeHere();
        }

        public void BuildHomeInteractables()
        {
            if (V2Root == null || homeInteractRoot == V2Root.GetInstanceID()) return;
            if (!DiningLayoutIsB || !KitchenLayoutIsB) return;
            homeInteractRoot = V2Root.GetInstanceID();
            Toggles.RemoveAll(x => x == null);
            Inspectables.RemoveAll(x => x == null);
            Usables.RemoveAll(x => x == null);
            Pickups.RemoveAll(x => x == null);
            Slots.RemoveAll(x => x == null);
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
                    BuildLockedDrawer(h, sb, M("DrawerWood", new Color(0.42f, 0.28f, 0.17f)), mPaper);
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
                // 使用者 2026-12-09：「找不到鑰匙」——鐵盒從廚房高櫃頂（2 m 高、從地上看不到）搬到客廳風扇旁的矮書櫃上。
                // 書櫃頂約 1.3 m：成人、青春期拿得到，幼年還是搆不到（要長大才拿得到）。
                var bookcase = Find("DN_Bookcase");
                if (tin != null && bookcase != null) PlaceTinOnBookcase(tin, bookcase);
                // 使用者 2026-12-09：電扇原本塞在走廊門旁的角落（吹不到人）→ 移到電視左邊，朝扶手椅吹；走道不動。
                var fan = Find("V2Fan");
                var tvCab = Find("V2TVCabinet");
                if (fan != null && tvCab != null)
                {
                    var fb = RB(fan); var tvb = RB(tvCab);
                    var at = new Vector3(tvb.max.x + fb.extents.x + 0.18f, fb.min.y, tvb.center.z + 0.08f);
                    fan.position += new Vector3(at.x - fb.center.x, 0f, at.z - fb.center.z);
                    var fanAt = Find("DN_Armchair");
                    var target = fanAt != null ? RB(fanAt).center : at + Vector3.forward;
                    var d = target - fan.position; d.y = 0f;
                    fan.rotation = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
                }
                BuildKitchenCabinets(h);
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
                    // 鑰匙：拿得起來（拿起來順便轉著看），之後拿去打開餐邊櫃的抽屜。
                    var key = Box("GF_Key", P(W * 0.22f, t + 0.016f, W * 0.2f), new Vector3(0.05f, 0.012f, 0.03f), mBrass, true, e + new Vector3(0f, 25f, 0f), g);
                    h.Key = AddPickup(key, "鑰匙", "kitchen.key", h.TinLid);
                    h.Key.InspectOnPickup = true;
                    var ki = key.gameObject.AddComponent<LanternInspectable>();   // 只給「拿起來看」用，不登記成近看物件（E＝拿起）
                    ki.Type = LanternInspectable.Kind.Object;
                    ki.Title = "鑰匙";
                    ki.EventId = "kitchen.key";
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

                // ---------- 廚房：杯子真正的位置＝牆上最上層的架子（離罐子最遠的那一端）----------
                Transform Named(string n) => V2Root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == n);
                var shelfTop = Named("KT_PlateShelf2");
                if (shelfTop != null && h.Cup != null)
                {
                    var s2 = shelfTop.GetComponent<Renderer>().bounds;
                    var jars = V2Root.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "KT_ShelfJar" && Mathf.Abs(r.bounds.min.y - s2.max.y) < 0.06f).Select(r => r.bounds.center).ToList();
                    // 環境引導（2026-12-08 第一輪試玩：不看清單不知道杯子要放哪）：最上層排著同一套的杯子，中間空了一個位子，
                    // 從下面抬頭就看得出「少了一個」；空位上有一圈比較乾淨的杯印。
                    var spots = ShelfSpots(s2, jars, 3, 0.14f);
                    var spot = spots[1];
                    h.CupShelfSpot = spot;
                    var ring = Cyl("GF_CupShelfRing", spot + Vector3.up * 0.0012f, new Vector3(0.085f, 0.0008f, 0.085f), M("ShelfRing", new Color(0.72f, 0.62f, 0.48f)));
                    ring.SetParent(V2Root, true);
                    foreach (var at in new[] { spots[0], spots[2] })
                    {
                        var dc = new GameObject("GF_ShelfCup").transform;
                        dc.SetParent(V2Root, false);
                        dc.position = at;
                        Cyl("GF_ShelfCupBody", at + Vector3.up * 0.05f, new Vector3(0.08f, 0.05f, 0.08f), mCup, null, dc);
                        Box("GF_ShelfCupHandle", at + new Vector3(0.05f, 0.055f, 0f), new Vector3(0.02f, 0.05f, 0.012f), mCup, false, null, dc);
                    }
                    h.CupShelf = new GameObject("GF_CupShelfSlot").AddComponent<LanternPlaceSlot>();
                    h.CupShelf.transform.SetParent(V2Root, false);
                    h.CupShelf.transform.position = spot + Vector3.up * 0.05f;
                    h.CupShelf.Label = "最上層的架子";
                    h.CupShelf.Radius = 0.18f;
                    Slots.Add(h.CupShelf);

                    // 青春期搆不到最上層：廚房裡的小凳子（原本 B 布局把它收起來了，這次留下來當墊腳用；模型不變）。
                    // 搬到架子前面附近放下就會自己靠過去（StoolSpot），站上去、放杯子、下來。
                    var ks = Named("V2KitchenStool");
                    if (ks != null)
                    {
                        ks.gameObject.SetActive(true);
                        var rs = ks.GetComponentsInChildren<Renderer>(true);
                        if (rs.Length > 0)
                        {
                            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                            foreach (var c in ks.GetComponents<BoxCollider>()) Object.DestroyImmediate(c);
                            h.KitchenStool = MakeMovable(ks, "小凳子", b);
                            h.StoolSpot = FindStoolSpot(s2, spot, b.size, ks);
                        }
                    }
                }

                // ---------- 擺碗筷：三副碗筷收在廚房下層的架子上（青春期以後搆得到），餐桌四個座位 ----------
                var shelfLow = Named("KT_PlateShelf");
                var table = Named("DN_Table");
                if (shelfLow != null && table != null)
                {
                    var s1 = shelfLow.GetComponent<Renderer>().bounds;
                    // 原本架上的裝飾碗收起來，換成拿得起來的三副碗筷（放在離盤子最遠的那一端）。
                    foreach (var r in V2Root.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "KT_ShelfBowl")) r.gameObject.SetActive(false);
                    var plates = V2Root.GetComponentsInChildren<Renderer>(true).Where(r => r.name == "KT_ShelfPlate" && Mathf.Abs(r.bounds.min.y - s1.max.y) < 0.06f).Select(r => r.bounds.center).ToList();
                    var mBowl = M("Bowl", new Color(0.92f, 0.9f, 0.84f));
                    var mBowlIn = M("BowlInside", new Color(0.78f, 0.74f, 0.66f));
                    var mSticks = M("Chopsticks", new Color(0.55f, 0.36f, 0.2f));
                    int i = 0;
                    foreach (var at in ShelfSpots(s1, plates, 3, 0.14f))
                    {
                        var b = new GameObject("GF_Bowl" + i).transform;
                        b.SetParent(V2Root, false);
                        b.position = at;
                        Cyl("GF_BowlBody", at + Vector3.up * 0.03f, new Vector3(0.12f, 0.03f, 0.12f), mBowl, null, b);
                        Cyl("GF_BowlInside", at + Vector3.up * 0.0605f, new Vector3(0.1f, 0.001f, 0.1f), mBowlIn, null, b);
                        Box("GF_Chopstick", at + new Vector3(0f, 0.064f, 0.012f), new Vector3(0.006f, 0.006f, 0.2f), mSticks, false, null, b);
                        Box("GF_Chopstick", at + new Vector3(0f, 0.064f, -0.012f), new Vector3(0.006f, 0.006f, 0.2f), mSticks, false, null, b);
                        var bc = b.gameObject.AddComponent<BoxCollider>();
                        bc.center = Vector3.up * 0.035f; bc.size = new Vector3(0.12f, 0.07f, 0.12f);
                        var p = AddPickup(b, "碗筷", "kitchen.bowl" + i, null);
                        p.ReachY = s1.max.y;
                        h.Bowls.Add(p);
                        i++;
                    }
                    // 餐桌的四個座位（四張椅子前面）；桌上靠南那一排已經放了醬油、面紙盒，碗放在它們前面。
                    var top = table.GetComponentsInChildren<Renderer>(true).FirstOrDefault(r => r.name.StartsWith("Top"));
                    var tb = top != null ? top.bounds : RB(table);
                    var chairs = new[] { "DN_ChairN1", "DN_ChairN2", "DN_ChairS1", "DN_ChairPushed" }.Select(Named).ToArray();
                    var pushed = chairs[3];
                    var offsets = new[] { new Vector2(-0.4f, 0.26f), new Vector2(0.44f, 0.26f), new Vector2(-0.38f, -0.14f), new Vector2(0.4f, -0.14f) };
                    int pushedSeat = -1; float best = float.MaxValue;
                    for (int s = 0; s < 4; s++)
                    {
                        var spot = new Vector3(tb.center.x + offsets[s].x, tb.max.y, tb.center.z + offsets[s].y);
                        h.SeatSpots.Add(spot);
                        if (pushed != null)
                        {
                            float d = new Vector2(spot.x - pushed.position.x, spot.z - pushed.position.z).magnitude;
                            if (d < best) { best = d; pushedSeat = s; }
                        }
                    }
                    // 那天晚上的兩個位子：被推開的那張椅子，和它斜對面的那張（原本桌上那兩副碗筷就是這樣擺的）。
                    if (pushedSeat < 0) pushedSeat = 3;
                    int diag = 0; float far = -1f;
                    for (int s = 0; s < 4; s++) { float d = Vector3.Distance(h.SeatSpots[s], h.SeatSpots[pushedSeat]); if (d > far) { far = d; diag = s; } }
                    h.CorrectSeatMask = (1 << pushedSeat) | (1 << diag);
                    var mRing = Mat("GF_MemoryRing", Mode.RealOnly, new Color(1f, 0.82f, 0.5f), new Color(1f, 0.82f, 0.5f), null, null, 0.2f, 0.2f, 0f);
                    mRing.SetColor("_EmissionColor", new Color(1.2f, 0.8f, 0.33f));   // 第一輪試玩後調亮一點：提燈掃過桌面時容易注意到
                    for (int s = 0; s < 4; s++)
                    {
                        var slot = new GameObject("GF_Seat" + s).AddComponent<LanternPlaceSlot>();
                        slot.transform.SetParent(V2Root, false);
                        slot.transform.position = h.SeatSpots[s] + Vector3.up * 0.04f;
                        slot.Label = "座位";
                        slot.Radius = 0.12f;
                        Slots.Add(slot);
                        h.Seats.Add(slot);
                        if ((h.CorrectSeatMask & (1 << s)) != 0)
                        {
                            // 提燈照到才看得到：桌面上一圈碗底的痕跡（那天晚上碗放過的地方）。
                            var rr = Cyl("GF_SeatRing", h.SeatSpots[s] + Vector3.up * 0.0015f, new Vector3(0.15f, 0.0006f, 0.15f), mRing).GetComponent<Renderer>();
                            rr.transform.SetParent(V2Root, true);
                            h.SeatRings.Add(rr);
                        }
                    }
                    // 原本桌上的兩副碗筷先收起來（擺回去才算數）。
                    var setting = Named("V2DiningSetting");
                    if (setting != null)
                        foreach (var r in setting.GetComponentsInChildren<Renderer>(true))
                            if (r.name.StartsWith("Bowl") || r.name.StartsWith("Chopsticks")) r.enabled = false;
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
                    h.SeatSpot = new Vector3(sbnd.center.x, ab.min.y, sbnd.center.z) + face * 0.14f;   // 坐在椅墊偏前（起身時往前移的距離短一點）
                    // 起身的位置：一律在椅子正前方（2026-12-08 第一輪試玩：側邊起身很不自然）。
                    // 站在「椅子正面」和「前方第一個家具（電視櫃）」中間，兩邊留一樣的空；椅子已經往後挪了一點（LanternDining）。
                    Physics.SyncTransforms();
                    int mask = ~(1 << LanternRig.ViewLayer);
                    var flatC = new Vector3(ab.center.x, ab.min.y, ab.center.z);
                    float front = Mathf.Abs(Vector3.Dot(ab.extents, new Vector3(Mathf.Abs(face.x), 0f, Mathf.Abs(face.z))));   // 中心到正面（外框）
                    float gapEnd = front + 1.4f;
                    foreach (float y in new[] { 0.15f, 0.5f, 0.9f })
                        foreach (var hit in Physics.RaycastAll(flatC + Vector3.up * y, face, 3f, mask, QueryTriggerInteraction.Ignore))
                            if (!hit.collider.transform.IsChildOf(arm) && hit.distance > front * 0.6f && hit.distance < gapEnd) { gapEnd = hit.distance; h.StandGapBy = hit.collider.name; }
                    // 外框是斜放椅子的軸對齊外框，比真正的椅面前緣大一點，所以中間點本身就離椅子夠遠。
                    // 使用者 2026-12-08：起身時被往前推太遠很突兀 → 站在椅子前面一點點就好（不再站到中間點），平移距離短很多。
                    float standAt = Mathf.Min((front + gapEnd) * 0.5f, front + 0.38f);
                    standAt = Mathf.Max(front + 0.25f, standAt);
                    h.StandSpot = flatC + face * standAt;
                    h.StandGap = gapEnd - front;
                    h.Armchair = arm.gameObject.AddComponent<LanternUsable>();
                    h.Armchair.Label = "扶手椅";
                    Usables.Add(h.Armchair);
                }

                // ---------- 地下室（從廚房地板的活板門下去）----------
                BuildBasement(h);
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

        /// <summary>架子上放 n 樣東西的位置：沿著架子長的方向，從離 avoid（罐子、盤子）最遠的那一端開始排，間隔 spacing。</summary>
        /// <summary>
        /// 小凳子該放的位置（地面上、凳子底部中心）：架子正前方，盡量對著杯子的空位；找第一個放得下（不碰牆、不碰家具）的點。
        /// </summary>
        private Vector3 FindStoolSpot(Bounds shelf, Vector3 cupSpot, Vector3 stoolSize, Transform stool)
        {
            Physics.SyncTransforms();
            var room = V2KitchenRoom.size.sqrMagnitude > 0f ? V2KitchenRoom.center : shelf.center + Vector3.right;
            var outDir = AxisDir(room - shelf.center);                          // 架子朝向廚房的那一面
            var along = new Vector3(Mathf.Abs(outDir.z), 0f, Mathf.Abs(outDir.x));
            float floorY = V2KitchenRoom.size.sqrMagnitude > 0f ? V2KitchenRoom.min.y : 0f;
            float half = Mathf.Max(stoolSize.x, stoolSize.z) * 0.5f;
            float faceOut = Mathf.Abs(Vector3.Dot(shelf.extents, new Vector3(Mathf.Abs(outDir.x), 0f, Mathf.Abs(outDir.z))));
            var basePt = new Vector3(cupSpot.x, floorY, cupSpot.z) + outDir * (faceOut + half + 0.06f);
            int mask = ~(1 << LanternRig.ViewLayer);
            // 站在凳子上的人（約 0.27 m 半徑、1.75 m 高）也要放得下：架子上方的吊櫃比架子凸出，太貼牆頭會撞到、被推下凳子（實測）。
            const float person = 0.27f, personH = 1.75f;
            foreach (float push in new[] { 0f, 0.06f, 0.12f, 0.18f, 0.24f, 0.30f, 0.36f })
                foreach (float s in new[] { 0f, -0.06f, 0.06f, -0.12f, 0.12f, -0.18f, 0.18f, -0.24f, 0.24f })
                {
                    var p = basePt + outDir * push + along * s;
                    var c = p + Vector3.up * (stoolSize.y * 0.5f + 0.03f);
                    bool hit = Physics.OverlapBox(c, new Vector3(half, stoolSize.y * 0.5f - 0.02f, half), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)
                        .Any(cl => cl.enabled && !cl.transform.IsChildOf(stool));
                    if (hit) continue;
                    var pc = p + Vector3.up * (stoolSize.y + 0.08f + personH * 0.5f);
                    bool head = Physics.OverlapBox(pc, new Vector3(person, personH * 0.5f, person), Quaternion.identity, mask, QueryTriggerInteraction.Ignore)
                        .Any(cl => cl.enabled && !cl.transform.IsChildOf(stool));
                    if (!head) return p;
                }
            return basePt + outDir * 0.24f;
        }

        private static List<Vector3> ShelfSpots(Bounds shelf, List<Vector3> avoid, int n, float spacing)
        {
            var axis = shelf.size.z >= shelf.size.x ? Vector3.forward : Vector3.right;
            float half = Along(shelf, axis) - 0.07f;
            float Clear(Vector3 p) => avoid.Count == 0 ? 9f : avoid.Min(a => new Vector2(a.x - p.x, a.z - p.z).magnitude);
            var c = new Vector3(shelf.center.x, shelf.max.y, shelf.center.z);
            var end = Clear(c + axis * half) >= Clear(c - axis * half) ? axis : -axis;
            var list = new List<Vector3>();
            for (int k = 0; k < n; k++) list.Add(c + end * (half - spacing * k));
            return list;
        }

        /// <summary>
        /// 餐邊櫃中間的抽屜：抽屜面板（模型原本就分開）掛到一個會滑動的空物件下，後面補一個灰盒抽屜（底、兩側、背板）和一張便條。
        /// 一開始上鎖：對著它只會說「鎖著」；拿著鐵盒裡的鑰匙對準它按 E → UnlockDrawer（變成可以拉開的抽屜，順便拉開）。
        /// </summary>
        private void BuildLockedDrawer(GroundFloorProps h, Transform sb, Material mWood, Material mPaper)
        {
            var front = sb.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name == "Drawer.001");
            if (front == null) return;
            var pull = sb.GetComponentsInChildren<Renderer>(true).FirstOrDefault(x => x.name == "DrawerPull.001");
            Physics.SyncTransforms();
            var body = RB(sb);
            var db = front.bounds;
            bool thinX = db.size.x < db.size.z;
            var f = thinX ? new Vector3(Mathf.Sign(db.center.x - body.center.x + 1e-5f), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(db.center.z - body.center.z + 1e-5f));
            var w = new Vector3(Mathf.Abs(f.z), 0f, Mathf.Abs(f.x));
            var d = -f;
            float width = Along(db, w) * 2f, height = db.size.y;
            var slide = new GameObject("GF_DrawerSlide").transform;
            slide.SetParent(sb, false);
            slide.position = db.center;
            slide.rotation = Quaternion.identity;
            var ls = sb.lossyScale;
            slide.localScale = new Vector3(1f / Mathf.Max(1e-4f, ls.x), 1f / Mathf.Max(1e-4f, ls.y), 1f / Mathf.Max(1e-4f, ls.z));   // 子物件用公尺
            front.transform.SetParent(slide, true);
            if (pull != null) pull.transform.SetParent(slide, true);
            Vector3 S(float dl, float hh, float wl) => new Vector3(Mathf.Abs(d.x) * dl + w.x * wl, hh, Mathf.Abs(d.z) * dl + w.z * wl);
            const float depth = 0.36f;
            float inner = width - 0.04f, boxH = height - 0.04f;
            var back = db.center + d * Along(db, f);
            float bottomY = db.center.y - height / 2f + 0.02f;
            Vector3 At(float along, float y, float side) => new Vector3(back.x, y, back.z) + d * along + w * side;
            Box("GF_DrawerBottom", At(depth / 2f, bottomY, 0f), S(depth, 0.008f, inner), mWood, false, null, slide);
            Box("GF_DrawerSideA", At(depth / 2f, bottomY + boxH / 2f, inner / 2f - 0.004f), S(depth, boxH, 0.008f), mWood, false, null, slide);
            Box("GF_DrawerSideB", At(depth / 2f, bottomY + boxH / 2f, -inner / 2f + 0.004f), S(depth, boxH, 0.008f), mWood, false, null, slide);
            Box("GF_DrawerBack", At(depth, bottomY + boxH / 2f, 0f), S(0.008f, boxH, inner), mWood, false, null, slide);
            var note = Box("GF_DrawerNote", At(0.12f, bottomY + 0.009f, 0.02f), S(0.12f, 0.01f, 0.16f), mPaper, true, null, slide);
            h.DrawerNote = AddInspect(note, LanternInspectable.Kind.Pages, "便條", new[] { "（抽屜裡的便條。——佔位，字跡與內容待劇本）", "（背面。——佔位）" });
            h.DrawerNote.EventId = "living.drawerNote";
            var lockGo = new GameObject("GF_DrawerLock");
            lockGo.transform.SetParent(slide, false);
            lockGo.transform.position = db.center + f * 0.006f;
            var lc = lockGo.AddComponent<BoxCollider>();
            lc.size = S(0.02f, height, width);
            h.DrawerLock = lockGo.AddComponent<LanternUsable>();
            h.DrawerLock.Label = "抽屜";
            Usables.Add(h.DrawerLock);
            // 環境引導：上鎖的抽屜有一片小小的黃銅鎖片（和鐵盒裡那把黃銅鑰匙同一種顏色），只有這個抽屜有。
            var brass = Mat("GF_KeyPlate", Mode.Dual, new Color(0.78f, 0.62f, 0.3f), new Color(0.55f, 0.55f, 0.55f), null, null, 0.6f, 0.4f, 0f);
            var slit = Mat("GF_KeySlit", Mode.Dual, new Color(0.05f, 0.04f, 0.03f), new Color(0.08f, 0.08f, 0.08f), null, null, 0.2f, 0.2f, 0f);
            var plateAt = (pull != null ? pull.bounds.center : db.center) + Vector3.up * Mathf.Min(0.045f, height * 0.3f) + f * 0.002f;
            Box("GF_DrawerKeyPlate", plateAt, S(0.004f, 0.04f, 0.026f), brass, false, null, slide);
            Box("GF_DrawerKeySlit", plateAt + f * 0.0025f, S(0.002f, 0.016f, 0.004f), slit, false, null, slide);
            h.DrawerKeyhole = new GameObject("GF_DrawerKeyhole").AddComponent<LanternPlaceSlot>();
            h.DrawerKeyhole.transform.SetParent(V2Root, false);
            h.DrawerKeyhole.transform.position = (pull != null ? pull.bounds.center : db.center) + f * 0.02f;
            h.DrawerKeyhole.Label = "抽屜的鑰匙孔";
            h.DrawerKeyhole.Radius = 0.16f;
            Slots.Add(h.DrawerKeyhole);
            h.DrawerSlide = slide;
            h.DrawerOpenOffset = f * 0.26f;
            h.DrawerFront = db;
        }

        /// <summary>用鑰匙打開抽屜：鎖拿掉，換成可以拉開／推回的抽屜，並且直接拉開。</summary>
        public void UnlockDrawer()
        {
            var h = Home;
            if (h == null || h.Drawer != null || h.DrawerSlide == null) return;
            var slide = h.DrawerSlide;
            var lc = h.DrawerLock != null ? h.DrawerLock.GetComponent<BoxCollider>() : null;
            var col = slide.gameObject.AddComponent<BoxCollider>();
            if (lc != null) { col.center = slide.InverseTransformPoint(lc.transform.TransformPoint(lc.center)); col.size = lc.size; }
            if (h.DrawerLock != null) { Usables.Remove(h.DrawerLock); h.DrawerLock.gameObject.SetActive(false); }
            if (h.DrawerKeyhole != null) { Slots.Remove(h.DrawerKeyhole); h.DrawerKeyhole.gameObject.SetActive(false); }
            h.Drawer = AddToggle(slide, LanternToggle.Kind.Slide, "抽屜", "living.sideboardDrawer");
            h.Drawer.OpenVerb = "拉開"; h.Drawer.CloseVerb = "推回";
            h.Drawer.OpenLocal = h.Drawer.ClosedLocal + slide.parent.InverseTransformVector(h.DrawerOpenOffset);
            if (h.DrawerNote != null) h.DrawerNote.Inside = h.Drawer;
            h.Drawer.Toggle();
            Physics.SyncTransforms();
        }
    }
}
