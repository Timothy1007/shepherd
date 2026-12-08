using System.Collections.Generic;
using Shepherd.Battle.UI.Arena;
using UnityEngine;
using Mode = Shepherd.Exploration.Lantern.LanternReveal.Mode;

namespace Shepherd.Exploration.Lantern
{
    // =====================================================================================
    // Case01 一樓共用互動底座（Phase 1，2026-12-08）。規格：docs/level/CASE01_GROUND_FLOOR_IMPLEMENTATION_ROADMAP_2026-12-07.md §1、
    // 設計總綱 §16。沿用既有系統，不另寫一套：
    //   開關（冰箱門、櫃門、抽屜、盒蓋、鍋蓋）＝ LanternToggle（Rotate／Slide），新增「裝在哪個容器裡」「搆不搆得到」「事件 ID」。
    //   專注檢視（相簿、信封、照片、保鮮盒日期）＝ LanternInspectable ＋ 既有近看（拿到眼前、滑鼠轉、左鍵／A D 翻頁翻面、E／Esc 放下）。
    //   拿起／放下／放回原處 ＝ 新的 LanternPickup（一隻手拿的小東西；不用物理，不會滾走卡死）。
    //   事件狀態 ＝ LanternEventState（開過、拿過、放回、看過、一次性記憶事件）；長大不會清掉，只有整個重新開始才清。
    //   字幕 ＝ LanternSubtitles（§16.4：純文字、無框無底無陰影、「說話者：台詞」、淡入淡出、不暫停探索、和 E 提示分開）。
    // =====================================================================================

    /// <summary>
    /// 互動事件狀態：記錄「開過／關過／拿過／放下／放回／看過」與一次性記憶事件。
    /// 規則（§16）：長大（記憶年齡改變）不會清掉任何紀錄；只有整個重新開始（StartV2、ResetScene）才清。
    /// ID 慣例：「動作:物件」，例如 opened:kitchen.fridge、taken:kitchen.cookieTin、memory:living.sofa。
    /// </summary>
    public sealed class LanternEventState
    {
        private readonly Dictionary<string, int> counts = new Dictionary<string, int>();
        public int Count(string id) { int n; return id != null && counts.TryGetValue(id, out n) ? n : 0; }
        public bool Has(string id) => Count(id) > 0;
        public void Mark(string id) { if (!string.IsNullOrEmpty(id)) counts[id] = Count(id) + 1; }
        /// <summary>一次性事件：第一次呼叫回傳 true（並記下），之後永遠回傳 false。</summary>
        public bool Once(string id) { if (string.IsNullOrEmpty(id) || Has(id)) return false; Mark(id); return true; }
        public void Clear() => counts.Clear();
        /// <summary>QA 用：忘掉一個紀錄（例如重設「第一次熄燈」字幕）。正式流程不呼叫。</summary>
        public void Forget(string id) { if (id != null) counts.Remove(id); }
        public int Total => counts.Count;
        public IEnumerable<KeyValuePair<string, int>> All => counts;
    }

    /// <summary>
    /// 一隻手拿得起來的小東西（杯子、保鮮盒、餅乾鐵盒）：E 拿起 → 拿在手上（右下）→ 對著平的地方 E 放下、對著原處 E 放回。
    /// 不用物理：放下時找準心下的平面，放不下就不放（不會滾走、掉進牆裡或卡住造成軟鎖）。
    /// 掉出世界、傳送、重新開始時自動回到原處。拿著它時不能再拿別的東西或搬大東西。
    /// </summary>
    public sealed class LanternPickup : MonoBehaviour
    {
        public string Label = "東西";
        /// <summary>事件 ID（例如 kitchen.cookieTin）；沒填就用物件名稱。</summary>
        public string EventId;
        /// <summary>放在某個容器裡（冰箱、抽屜、鐵盒）：容器打開才拿得到、放得回去。</summary>
        public LanternToggle Inside;
        /// <summary>手要伸到的高度（世界座標 y）；負無限＝不限。幼年／青春期搆不到的高處要墊腳。</summary>
        public float ReachY = float.NegativeInfinity;
        /// <summary>拿起來時順便拿到眼前看（同一個物件上的 LanternInspectable，例如保鮮盒上的日期）。</summary>
        public bool InspectOnPickup;
        /// <summary>拿在手上時最大的邊長（超過才縮小；杯子、保鮮盒都是原尺寸）。</summary>
        public float HoldSize = 0.26f;

        public bool Held { get; private set; }
        public bool HomeKnown { get; private set; }
        /// <summary>原處記在父物件的座標裡：放在會移動的容器裡（鐵盒裡的鑰匙），原處跟著容器走。</summary>
        public Vector3 HomePosition => HomeParent != null ? HomeParent.TransformPoint(homeLocalPos) : homeLocalPos;
        public Quaternion HomeRotation => HomeParent != null ? HomeParent.rotation * homeLocalRot : homeLocalRot;
        public Transform HomeParent { get; private set; }
        private Vector3 homeLocalPos;
        private Quaternion homeLocalRot = Quaternion.identity;
        public int Taken { get; private set; }
        public int Returned { get; private set; }
        public string Id => string.IsNullOrEmpty(EventId) ? name : EventId;
        /// <summary>在原處（沒被拿走、也沒被放到別的地方）。</summary>
        public bool AtHome => !Held && (!HomeKnown || (transform.position - HomePosition).sqrMagnitude < 0.0004f);

        private Vector3 homeScale;
        private float bottomOffset;
        private Vector3 footprint;
        private readonly Dictionary<GameObject, int> layers = new Dictionary<GameObject, int>();

        /// <summary>記下原處（第一次互動之前才記，讓布局切換後的位置也算數）。</summary>
        public void EnsureHome()
        {
            if (HomeKnown) return;
            HomeKnown = true;
            HomeParent = transform.parent;
            SetHomePose(transform.position, transform.rotation);
            homeScale = transform.localScale;
            shown = new List<Renderer>();
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.enabled) shown.Add(r);
            var b = WorldBounds();
            bottomOffset = transform.position.y - b.min.y;
            footprint = b.size;
        }

        private void SetHomePose(Vector3 pos, Quaternion rot)
        {
            homeLocalPos = HomeParent != null ? HomeParent.InverseTransformPoint(pos) : pos;
            homeLocalRot = HomeParent != null ? Quaternion.Inverse(HomeParent.rotation) * rot : rot;
        }

        /// <summary>換一個原處（例如杯子放上架子之後，架子就是它的原處）：用現在的位置。</summary>
        public void MoveHomeHere()
        {
            EnsureHome();
            if (!Held) SetHomePose(transform.position, transform.rotation);
        }

        public Bounds WorldBounds()
        {
            var rs = GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return new Bounds(transform.position, Vector3.one * 0.1f);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        public Vector3 HomeCenter => HomePosition + Vector3.up * (footprint.y * 0.5f - bottomOffset);

        private void SetColliders(bool on) { foreach (var c in GetComponentsInChildren<Collider>(true)) c.enabled = on; }

        public void PickUp(Transform hand, int viewLayer)
        {
            EnsureHome();
            Held = true;
            Taken++;
            SetColliders(false);
            // 握在右手（hand＝LanternRig.ItemAnchor）：保持真實大小（太大的才縮到 HoldSize），保持直立。
            // 小東西（杯子）握在拳頭裡；大一點的（保鮮盒、鐵盒）放在手掌上。
            var worldScale = HomeParent != null ? Vector3.Scale(HomeParent.lossyScale, homeScale) : homeScale;
            float maxDim = Mathf.Max(footprint.x, Mathf.Max(footprint.y, footprint.z));
            float s = Mathf.Min(1f, HoldSize / Mathf.Max(0.01f, maxDim));
            transform.SetParent(hand, false);
            var hs = hand.lossyScale;
            transform.localScale = new Vector3(worldScale.x / hs.x, worldScale.y / hs.y, worldScale.z / hs.z) * s;
            var homeYaw = Quaternion.Euler(0f, HomeRotation.eulerAngles.y, 0f);
            var camYaw = Quaternion.Euler(0f, hand.rotation.eulerAngles.y + 20f, 0f);
            transform.rotation = camYaw * Quaternion.Inverse(homeYaw) * HomeRotation;
            transform.localPosition = Vector3.zero;
            var b = WorldBounds();
            bool small = maxDim * s < 0.13f;
            var target = small ? hand.position : hand.position + hand.up * (b.extents.y + 0.03f);
            transform.position += target - b.center;
            layers.Clear();
            foreach (var t in GetComponentsInChildren<Transform>(true)) { layers[t.gameObject] = t.gameObject.layer; t.gameObject.layer = viewLayer; }
        }

        private void Release()
        {
            Held = false;
            transform.SetParent(HomeParent, true);
            transform.localScale = homeScale;
            foreach (var kv in layers) if (kv.Key != null) kv.Key.layer = kv.Value;
            layers.Clear();
            SetColliders(true);
            SetVisible(true);
        }

        public void ReturnHome()
        {
            if (!HomeKnown) return;
            bool wasAway = Held || !AtHome;
            if (Held) Release();
            transform.SetPositionAndRotation(HomePosition, HomeRotation);
            if (wasAway) Returned++;
        }

        /// <summary>放在 surface 這個點（平面上），面向 yaw。</summary>
        public void PutDown(Vector3 surface, float yaw)
        {
            if (Held) Release();
            var homeYaw = Quaternion.Euler(0f, HomeRotation.eulerAngles.y, 0f);
            transform.SetPositionAndRotation(surface + Vector3.up * (bottomOffset + 0.002f), Quaternion.Euler(0f, yaw, 0f) * Quaternion.Inverse(homeYaw) * HomeRotation);
        }

        /// <summary>放在 surface 會不會撞到別的東西（只看實體碰撞體，略過 ignore）。</summary>
        public bool Fits(Vector3 surface, int mask, Collider ignore)
        {
            var half = new Vector3(footprint.x, footprint.y, footprint.z) * 0.45f;
            var c = surface + Vector3.up * (footprint.y * 0.5f + 0.02f);
            foreach (var h in Physics.OverlapBox(c, half, Quaternion.identity, mask, QueryTriggerInteraction.Ignore))
                if (h != null && h != ignore && !h.transform.IsChildOf(transform)) return false;
            return true;
        }

        /// <summary>只切換原本就顯示的那些（模型裡原本關掉的玻璃等不會被打開）。</summary>
        public void SetVisible(bool on) { if (shown == null) return; foreach (var r in shown) if (r != null) r.enabled = on; }
        private List<Renderer> shown;
    }

    /// <summary>
    /// 放置點（2026-12-08 一樓謎題）：手上拿著某樣東西、準心對著它時，取代一般的「放下／放回」。
    /// 例如：餐桌上的四個座位（擺碗筷）、杯子在最上層架子的位置、抽屜的鑰匙孔。
    /// PromptFn 回傳空字串或 null＝這樣東西不適用（照一般的放下）；E 時呼叫 OnPlace，放不放由呼叫的地方決定。
    /// </summary>
    public sealed class LanternPlaceSlot : MonoBehaviour
    {
        public string Label = "";
        /// <summary>準心離它多近才算對準（公尺，越遠稍微放寬）。</summary>
        public float Radius = 0.14f;
        public System.Func<LanternPickup, string> PromptFn;
        public System.Action<LanternPickup> OnPlace;
        public int Uses { get; private set; }
        public string PromptFor(LanternPickup p) => PromptFn != null ? PromptFn(p) : null;
        public void Place(LanternPickup p) { Uses++; OnPlace?.Invoke(p); }
    }

    /// <summary>
    /// 純文字字幕（設計總綱 §16.4）：沒有框、底色、陰影、描邊或名字牌；格式「說話者：台詞」；畫面下方中央；淡入淡出；
    /// 不暫停探索、不搶 E 提示的位置。這個類別只管排隊與時間，畫面上的那一行字由 LanternPrototypeQA 畫。
    /// 正式場景：Phase 2 的兩段成長事件（扶手椅、杯子）用它播佔位台詞；舊的影子殘影字幕仍用原本的樣式。
    /// </summary>
    public sealed class LanternSubtitles
    {
        public struct Line { public string Who; public string Text; public float Seconds; }
        public const float FadeIn = 0.3f, FadeOut = 0.45f, MinSeconds = 2.2f, MaxSeconds = 7f;
        private readonly Queue<Line> queue = new Queue<Line>();
        private float t;
        public Line Current { get; private set; }
        public bool Showing { get; private set; }
        public int Shown { get; private set; }
        public int Queued => queue.Count;

        /// <summary>依字數估顯示秒數（中文約每秒 7～8 字，最短 2.2 秒、最長 7 秒）。</summary>
        public static float AutoSeconds(string text) => Mathf.Clamp(1.2f + (text ?? "").Length * 0.14f, MinSeconds, MaxSeconds);
        public static string Format(string who, string text) => string.IsNullOrEmpty(who) ? text : who + "：" + text;

        public void Say(string who, string text, float seconds = 0f)
        {
            if (string.IsNullOrEmpty(text)) return;
            queue.Enqueue(new Line { Who = who, Text = text, Seconds = seconds > 0f ? seconds : AutoSeconds(text) });
            if (!Showing) Next();
        }

        public void Clear() { queue.Clear(); Showing = false; t = 0f; }

        private void Next()
        {
            if (queue.Count == 0) { Showing = false; return; }
            Current = queue.Dequeue();
            Showing = true;
            Shown++;
            t = 0f;
        }

        public void Step(float dt)
        {
            if (!Showing) return;
            t += dt;
            if (t >= Current.Seconds + FadeOut) Next();
        }

        public string Visible => Showing ? Format(Current.Who, Current.Text) : "";
        public float Alpha => !Showing ? 0f : t < FadeIn ? t / FadeIn : t > Current.Seconds ? Mathf.Clamp01(1f - (t - Current.Seconds) / FadeOut) : 1f;
    }

    public sealed partial class LanternGraybox
    {
        public readonly List<LanternPickup> Pickups = new List<LanternPickup>();
        public readonly List<LanternPlaceSlot> Slots = new List<LanternPlaceSlot>();
        /// <summary>互動事件狀態（跨房子重建保留；整個重新開始才清）。</summary>
        public readonly LanternEventState Events = new LanternEventState();

        // ---------------- 正式場景的第一個互動：廚房高櫃頂上的餅乾鐵盒 ----------------
        // 拿下來、拿到眼前轉著看、放到流理台或地上、放回高櫃頂。成人才搆得到（幼年／青春期要墊腳，墊腳的方式之後再接）。
        // 鐵盒裡的信封與鑰匙、能不能打開蓋子：劇本待定，蓋子要等模型拆出可動的蓋子（目前 v2_cookie_tin 是一整塊）。
        public LanternPickup V2CookieTin { get; private set; }

        private void MakeCookieTinPickup(Transform tin)
        {
            if (tin == null) return;
            var rs = tin.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds Of(Renderer[] list) { var bb = list[0].bounds; foreach (var r in list) bb.Encapsulate(r.bounds); return bb; }
            var b = Of(rs);
            // 盤點發現：鐵盒原本的高度（底 2.0 m）陷在高櫃模型頂端（2.19 m）裡、從地上看不到。
            // 改成坐在高櫃頂上、靠前緣（高櫃靠後牆，房間在 -z 那一側）；只是把道具擺正，不動高櫃或格局。
            var cupboard = V2Root != null ? V2Root.Find("V2TallCupboard") : null;
            var crs = cupboard != null ? cupboard.GetComponentsInChildren<Renderer>(true) : new Renderer[0];
            if (crs.Length > 0)
            {
                var cb = Of(crs);
                tin.position += new Vector3(cb.center.x - b.center.x, cb.max.y - b.min.y + 0.002f, cb.min.z + b.extents.z + 0.05f - b.center.z);
                b = Of(rs);
            }
            var col = tin.gameObject.AddComponent<BoxCollider>();
            col.center = tin.InverseTransformPoint(b.center);
            var ls = tin.lossyScale;
            col.size = new Vector3(b.size.x / Mathf.Max(1e-4f, ls.x), b.size.y / Mathf.Max(1e-4f, ls.y), b.size.z / Mathf.Max(1e-4f, ls.z)) * 0.95f;
            var p = tin.gameObject.AddComponent<LanternPickup>();
            p.Label = "餅乾鐵盒";
            p.EventId = "kitchen.cookieTin";
            p.ReachY = b.min.y;   // 手搆到盒底的邊就拉得下來：成人（約 2.2 m）剛好搆得到，幼年／青春期要墊腳
            p.InspectOnPickup = true;
            var insp = tin.gameObject.AddComponent<LanternInspectable>();
            insp.Type = LanternInspectable.Kind.Object;
            insp.Title = "餅乾鐵盒";
            Pickups.Add(p);
            V2CookieTin = p;
        }

        // ---------------- 一樓互動 QA 房間（獨立 QA 場景用；不在正式遊戲裡） ----------------
        public static readonly Vector3 HomeQAOrigin = new Vector3(-60f, 0f, -120f);
        public const float HomeQASize = 9f;
        public Transform HomeQARoot { get; private set; }
        public Bounds HomeQABounds { get; private set; }
        public bool InHomeQA(Vector3 p) => HomeQARoot != null && HomeQABounds.Contains(p + Vector3.up * 0.5f);

        /// <summary>QA 房間裡的測試道具（測試與 QA 面板用）。</summary>
        public sealed class HomeQAProps
        {
            public LanternToggle FridgeDoor, Drawer, TinLid, PotLid;
            public LanternPickup FoodBox, Cup, HighBox;
            public LanternInspectable Album, Envelope, Photo;
            public LanternUsable SubShort, SubSequence, SubLong, SubClear, AgeCycle, MemoryOnce, Lights;
            public readonly List<Light> RoomLights = new List<Light>();
            public Vector3 Spawn, CounterTop;
        }
        public HomeQAProps HomeQA { get; private set; }

        public HomeQAProps BuildHomeInteractQA()
        {
            if (HomeQARoot != null) ArenaArt.Kill(HomeQARoot.gameObject);
            Toggles.RemoveAll(x => x == null);
            Inspectables.RemoveAll(x => x == null);
            Usables.RemoveAll(x => x == null);
            Pickups.RemoveAll(x => x == null);
            var o = HomeQAOrigin;
            float S = HomeQASize;
            HomeQARoot = new GameObject("HomeInteractQA").transform;
            HomeQARoot.SetParent(Root, false);
            HomeQABounds = new Bounds(o + new Vector3(S / 2f, 1.5f, S / 2f), new Vector3(S, 3f, S));
            var saved = into;
            into = HomeQARoot;
            var q = new HomeQAProps();
            try
            {
                Material M(string n, Color c) => Mat("HQA_" + n, Mode.Dual, c, c, null, null, 0.35f, 0.35f, 0f);
                var mFloor = M("Floor", new Color(0.55f, 0.45f, 0.36f));
                var mWall = M("Wall", new Color(0.82f, 0.79f, 0.72f));
                var mWood = M("Wood", new Color(0.5f, 0.36f, 0.24f));
                var mWhite = M("White", new Color(0.92f, 0.92f, 0.9f));
                var mDark = M("Dark", new Color(0.18f, 0.18f, 0.2f));
                var mTin = M("Tin", new Color(0.25f, 0.42f, 0.62f));
                var mRed = M("Red", new Color(0.7f, 0.2f, 0.16f));
                var mPaper = M("Paper", new Color(0.95f, 0.92f, 0.84f));
                var mGlow = M("Panel", new Color(0.3f, 0.55f, 0.4f));
                Box("HQA_Floor", o + new Vector3(S / 2f, -0.05f, S / 2f), new Vector3(S, 0.1f, S), mFloor);
                Box("HQA_Ceiling", o + new Vector3(S / 2f, 3.05f, S / 2f), new Vector3(S, 0.1f, S), mWall);
                Box("HQA_WallS", o + new Vector3(S / 2f, 1.5f, -0.05f), new Vector3(S, 3f, 0.1f), mWall);
                Box("HQA_WallN", o + new Vector3(S / 2f, 1.5f, S + 0.05f), new Vector3(S, 3f, 0.1f), mWall);
                Box("HQA_WallW", o + new Vector3(-0.05f, 1.5f, S / 2f), new Vector3(0.1f, 3f, S), mWall);
                Box("HQA_WallE", o + new Vector3(S + 0.05f, 1.5f, S / 2f), new Vector3(0.1f, 3f, S), mWall);
                foreach (var lp in new[] { new Vector3(2.5f, 2.7f, 2.5f), new Vector3(6.5f, 2.7f, 2.5f), new Vector3(2.5f, 2.7f, 6.5f), new Vector3(6.5f, 2.7f, 6.5f) })
                {
                    var lg = new GameObject("HQA_Light").AddComponent<Light>();
                    lg.transform.SetParent(HomeQARoot, false);
                    lg.transform.position = o + lp;
                    lg.type = LightType.Point;
                    lg.range = 7f;
                    lg.intensity = 1.6f;
                    lg.color = WarmLamp;
                    lg.shadows = LightShadows.None;
                    q.RoomLights.Add(lg);
                }

                // 1. 冰箱：門（Rotate，鉸鏈在左邊）＋裡面一個保鮮盒（拿起來會看日期；放回去要開著門）。
                var fb = o + new Vector3(1.0f, 0f, 8.3f);
                Box("HQA_FridgeBack", fb + new Vector3(0f, 0.9f, 0.32f), new Vector3(0.7f, 1.8f, 0.06f), mWhite);
                Box("HQA_FridgeL", fb + new Vector3(-0.32f, 0.9f, 0f), new Vector3(0.06f, 1.8f, 0.7f), mWhite);
                Box("HQA_FridgeR", fb + new Vector3(0.32f, 0.9f, 0f), new Vector3(0.06f, 1.8f, 0.7f), mWhite);
                Box("HQA_FridgeTop", fb + new Vector3(0f, 1.77f, 0f), new Vector3(0.7f, 0.06f, 0.7f), mWhite);
                Box("HQA_FridgeBottom", fb + new Vector3(0f, 0.03f, 0f), new Vector3(0.7f, 0.06f, 0.7f), mWhite);
                Box("HQA_FridgeShelf", fb + new Vector3(0f, 0.9f, 0f), new Vector3(0.58f, 0.03f, 0.6f), mWhite);
                var hinge = new GameObject("HQA_FridgeHinge").transform;
                hinge.SetParent(HomeQARoot, false);
                hinge.position = fb + new Vector3(-0.35f, 0f, -0.36f);
                // 注意：子物件一律掛在沒有縮放的空物件下（方塊本身有縮放，掛在方塊下面會被拉變形）。
                Box("HQA_FridgeDoor", fb + new Vector3(0f, 0.9f, -0.37f), new Vector3(0.7f, 1.8f, 0.05f), mWhite, true, null, hinge);
                Box("HQA_FridgeHandle", fb + new Vector3(0.27f, 1.1f, -0.41f), new Vector3(0.03f, 0.35f, 0.03f), mDark, false, null, hinge);
                q.FridgeDoor = AddToggle(hinge, LanternToggle.Kind.Rotate, "冰箱門", "qa.fridge");
                q.FridgeDoor.ClosedRot = Quaternion.identity;
                q.FridgeDoor.OpenRot = Quaternion.Euler(0f, 105f, 0f);
                var food = Group("HQA_FoodBox", fb + new Vector3(0f, 0.92f, -0.05f));
                Box("HQA_FoodBoxBody", fb + new Vector3(0f, 0.97f, -0.05f), new Vector3(0.22f, 0.1f, 0.16f), mPaper, true, null, food);
                Box("HQA_FoodBoxLabel", fb + new Vector3(0f, 0.975f, -0.135f), new Vector3(0.12f, 0.05f, 0.005f), mRed, false, null, food);
                q.FoodBox = AddPickup(food, "保鮮盒", "qa.foodBox", q.FridgeDoor);
                q.FoodBox.InspectOnPickup = true;
                var fi = food.gameObject.AddComponent<LanternInspectable>();
                fi.Type = LanternInspectable.Kind.Pages;
                fi.Title = "保鮮盒";
                fi.Pages = new[] { "（盒蓋上的膠帶寫著日期：測試用 10／19）", "（背面：測試用第二頁——A／D 或左鍵翻頁）" };

                // 2. 矮櫃：抽屜（Slide）＋抽屜裡的信封（打開抽屜才拿得到）。
                var cb = o + new Vector3(3.2f, 0f, 8.4f);
                Box("HQA_Cabinet", cb + new Vector3(0f, 0.38f, 0.05f), new Vector3(0.9f, 0.76f, 0.5f), mWood);
                var drawer = Group("HQA_Drawer", cb + new Vector3(0f, 0.62f, -0.22f));
                Box("HQA_DrawerFront", cb + new Vector3(0f, 0.62f, -0.22f), new Vector3(0.8f, 0.16f, 0.06f), mWood, true, null, drawer);
                Box("HQA_DrawerBottom", cb + new Vector3(0f, 0.55f, -0.0f), new Vector3(0.76f, 0.02f, 0.42f), mWood, false, null, drawer);
                Box("HQA_DrawerKnob", cb + new Vector3(0f, 0.62f, -0.27f), new Vector3(0.08f, 0.03f, 0.03f), mDark, false, null, drawer);
                q.Drawer = AddToggle(drawer, LanternToggle.Kind.Slide, "抽屜", "qa.drawer");
                q.Drawer.ClosedLocal = drawer.localPosition;
                q.Drawer.OpenLocal = drawer.localPosition + new Vector3(0f, 0f, -0.38f);
                var env = Box("HQA_Envelope", cb + new Vector3(0f, 0.575f, -0.05f), new Vector3(0.24f, 0.01f, 0.14f), mPaper, true, null, drawer);
                q.Envelope = AddInspect(env, LanternInspectable.Kind.Pages, "信封", new[] { "（信封裡的紙：測試第一頁）", "（測試第二頁）", "（測試第三頁）" });
                q.Envelope.Inside = q.Drawer;

                // 3. 桌子：餅乾鐵盒（蓋子 Rotate 掀開）＋盒裡的照片（可翻面）、鍋子（鍋蓋 Slide 往上提）、杯子（拿起／放下／放回）、相簿（翻頁）。
                var tb = o + new Vector3(5.4f, 0f, 8.0f);
                Box("HQA_Table", tb + new Vector3(0f, 0.74f, 0f), new Vector3(1.6f, 0.05f, 0.8f), mWood);
                foreach (var lx in new[] { -0.72f, 0.72f }) foreach (var lz in new[] { -0.32f, 0.32f })
                    Box("HQA_TableLeg", tb + new Vector3(lx, 0.36f, lz), new Vector3(0.05f, 0.72f, 0.05f), mWood);
                q.CounterTop = tb + new Vector3(0f, 0.765f, 0f);
                var tinC = tb + new Vector3(-0.5f, 0.765f, 0f);
                Box("HQA_TinBase", tinC + new Vector3(0f, 0.05f, 0f), new Vector3(0.3f, 0.1f, 0.3f), mTin);
                var lidHinge = new GameObject("HQA_TinLidHinge").transform;
                lidHinge.SetParent(HomeQARoot, false);
                lidHinge.position = tinC + new Vector3(0f, 0.105f, 0.15f);
                Box("HQA_TinLid", tinC + new Vector3(0f, 0.115f, 0f), new Vector3(0.31f, 0.025f, 0.31f), mTin, true, null, lidHinge);
                q.TinLid = AddToggle(lidHinge, LanternToggle.Kind.Rotate, "餅乾鐵盒的蓋子", "qa.tinLid");
                q.TinLid.OpenVerb = "掀開"; q.TinLid.CloseVerb = "蓋上";
                q.TinLid.OpenRot = Quaternion.Euler(110f, 0f, 0f);
                var photo = Box("HQA_Photo", tinC + new Vector3(0f, 0.1035f, 0f), new Vector3(0.16f, 0.004f, 0.11f), mPaper);
                q.Photo = AddInspect(photo, LanternInspectable.Kind.Object, "鐵盒裡的照片", null);
                q.Photo.Inside = q.TinLid;
                var potC = tb + new Vector3(0.1f, 0.765f, 0.1f);
                Cyl("HQA_Pot", potC + new Vector3(0f, 0.09f, 0f), new Vector3(0.28f, 0.09f, 0.28f), mDark).gameObject.AddComponent<CapsuleCollider>();
                var lid = Cyl("HQA_PotLid", potC + new Vector3(0f, 0.19f, 0f), new Vector3(0.3f, 0.01f, 0.3f), mDark);
                lid.gameObject.AddComponent<BoxCollider>().size = new Vector3(1f, 4f, 1f);
                q.PotLid = AddToggle(lid, LanternToggle.Kind.Slide, "鍋蓋", "qa.potLid");
                q.PotLid.OpenVerb = "掀起"; q.PotLid.CloseVerb = "蓋回";
                q.PotLid.ClosedLocal = lid.localPosition;
                q.PotLid.OpenLocal = lid.localPosition + new Vector3(0f, 0.18f, -0.12f);
                var cup = Cyl("HQA_Cup", tb + new Vector3(0.55f, 0.82f, -0.15f), new Vector3(0.08f, 0.055f, 0.08f), mRed);
                cup.gameObject.AddComponent<CapsuleCollider>();
                q.Cup = AddPickup(cup, "杯子", "qa.cup", null);
                var album = Box("HQA_Album", tb + new Vector3(0.45f, 0.785f, 0.22f), new Vector3(0.3f, 0.04f, 0.24f), mRed);
                q.Album = AddInspect(album, LanternInspectable.Kind.Pages, "相簿", new[] { "（第一頁：測試照片 A）", "（第二頁：測試照片 B）", "（第三頁：空白）" });

                // 4. 高櫃：頂上的小盒子（只有成人搆得到；用來測三年齡的可及性）。
                var hb = o + new Vector3(7.8f, 0f, 8.3f);
                Box("HQA_TallCupboard", hb + new Vector3(0f, 1.0f, 0f), new Vector3(0.7f, 2.0f, 0.55f), mWood);
                var high = Box("HQA_HighBox", hb + new Vector3(0f, 2.07f, -0.135f), new Vector3(0.26f, 0.14f, 0.2f), mTin);   // 靠前緣，成人看得到上半部
                q.HighBox = AddPickup(high, "高櫃頂上的盒子", "qa.highBox", null);
                q.HighBox.ReachY = 2.07f + o.y;

                // 5. QA 面板（牆上的按鈕，E 使用）：字幕、年齡、一次性記憶事件。
                Box("HQA_PanelBoard", o + new Vector3(S - 0.06f, 1.4f, 4.5f), new Vector3(0.04f, 1.1f, 3.4f), mDark, false);
                LanternUsable Btn(string n, float z, float y) { var t = Box("HQA_Btn_" + n, o + new Vector3(S - 0.1f, y, z), new Vector3(0.06f, 0.22f, 0.5f), mGlow); var u = t.gameObject.AddComponent<LanternUsable>(); u.Label = n; Usables.Add(u); return u; }
                q.SubShort = Btn("字幕：單句", 3.2f, 1.65f);
                q.SubSequence = Btn("字幕：連續三句", 4.0f, 1.65f);
                q.SubLong = Btn("字幕：長句", 4.8f, 1.65f);
                q.SubClear = Btn("字幕：清除", 5.6f, 1.65f);
                q.AgeCycle = Btn("切換年齡", 3.6f, 1.15f);
                q.MemoryOnce = Btn("一次性記憶事件", 5.2f, 1.15f);
                q.Lights = Btn("房間燈光亮／暗", 4.4f, 0.75f);
            }
            finally { into = saved; }
            q.Spawn = o + new Vector3(S / 2f, 0.05f, 2.2f);
            var mark = new GameObject("Mark_HomeQA").transform;
            mark.SetParent(HomeQARoot, false);
            mark.position = q.Spawn;
            mark.rotation = Quaternion.identity;
            Marks["HomeQA"] = mark;
            HomeQA = q;
            Physics.SyncTransforms();
            return q;
        }

        private Transform Group(string name, Vector3 at)
        {
            var g = new GameObject(name).transform;
            g.SetParent(Into, false);
            g.position = at;
            return g;
        }

        private LanternToggle AddToggle(Transform moving, LanternToggle.Kind kind, string label, string id)
        {
            var t = moving.gameObject.AddComponent<LanternToggle>();
            t.Type = kind;
            t.Label = label;
            t.Moving = moving;
            t.EventId = id;
            t.ClosedLocal = t.OpenLocal = moving.localPosition;
            t.ClosedRot = moving.localRotation;
            Toggles.Add(t);
            return t;
        }

        private LanternPickup AddPickup(Transform t, string label, string id, LanternToggle inside)
        {
            var p = t.gameObject.AddComponent<LanternPickup>();
            p.Label = label;
            p.EventId = id;
            p.Inside = inside;
            Pickups.Add(p);
            return p;
        }

        private LanternInspectable AddInspect(Transform t, LanternInspectable.Kind kind, string title, string[] pages)
        {
            var i = t.gameObject.AddComponent<LanternInspectable>();
            i.Type = kind;
            i.Title = title;
            if (pages != null) i.Pages = pages;
            Inspectables.Add(i);
            return i;
        }
    }
}
