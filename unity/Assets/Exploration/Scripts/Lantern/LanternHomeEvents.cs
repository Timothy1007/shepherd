using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    // =====================================================================================
    // Case01 一樓 Phase 2（2026-12-08）：兩段成長事件與三個小謎題的灰盒演出（設計總綱 §16.1；台詞是佔位，待劇本）。
    //   客廳：E 坐進扶手椅 → 可以轉頭看 → 幼年時播一段記憶 → 主動 E 起身（從椅子正前方站起來）→ 平順地長成青春期。只發生一次。
    //   廚房：杯子真正的位置在牆上最上層的架子（那一排同款杯子中間的空位）。
    //         第一輪試玩回饋（2026-12-08）：取消「按住 E 踮腳慢慢長高」。改成——
    //         青春期直接伸手搆不到 → 把廚房的小凳子搬到架子前（放在附近就會自己靠過去）→ E 站上凳子 → E 把杯子放上去 →
    //         短暫的記憶 → E（或往任何方向走）從凳子上下來；下來的過程中平順地長成成人（下來時眼睛幾乎沒有變低）。只發生一次。
    //   餐廳：擺碗筷——三副碗筷收在廚房下層的架子（青春期以後搆得到），餐桌四個座位只有兩個是那天晚上的位子；
    //         提燈照到桌面才看得到碗底的痕跡。只擺對的兩個位子（其他位子空著）→ 播記憶；擺錯會說「好像不是這樣擺的」。
    //   客廳：鐵盒裡的鑰匙 → 拿去對準餐邊櫃中間的抽屜 → 打開 → 裡面的便條（內容待劇本）。
    // 普通房門、跨越房間都不再改變年齡。事件紀錄跟著 World.Events（整個重新開始才清）。
    // =====================================================================================
    public sealed partial class LanternPrototypeQA
    {
        public const string ArmchairMemoryId ="memory:living.armchair", CupMemoryId = "memory:kitchen.cup", TableMemoryId = "memory:dining.table";
        /// <summary>佔位台詞（之後換成劇本）。</summary>
        public static readonly string[] ArmchairLines = { "（陷進扶手椅裡。椅墊的味道很熟悉。）", "（記憶片段——佔位：客廳的生活記憶，台詞待劇本）" };
        public static readonly string[] CupLines = { "（記憶片段——佔位：廚房的杯子記憶，台詞待劇本）", "（……）" };
        public static readonly string[] TableLines = { "（記憶片段——佔位：那天晚上的餐桌，台詞待劇本）", "（……）" };
        public const string CupShelfHint = "（這個杯子平常收在牆上最高那一層架子上。）";
        public const string CupTooHighTeen = "（還差一點，搆不到最上面那一層……要墊高一點）";
        public const string CupTooHigh = "（太高了，放不上去）";
        public const string TableWrong = "（好像不是這樣擺的……）";
        /// <summary>扶手椅起身、上下凳子的動作秒數。</summary>
        public const float StandUpSeconds = 1.25f,   // 從扶手椅起身：前傾→站直，不趕（使用者 2026-12-08：還是太突兀）
            StandLeanPitch = 9f, StandLeanDip = 0.05f,   // 起身前傾時低頭幾度、頭往下多少
            StoolUpSeconds = 0.7f, StoolDownSeconds = 0.9f;
        /// <summary>小凳子放在架子前多近會自己靠過去（水平距離，公尺）。</summary>
        public const float StoolSnapRadius = 0.85f;

        /// <summary>坐在客廳的扶手椅上。</summary>
        public bool HomeSeated { get; private set; }
        /// <summary>正在從扶手椅站起來（動作播放中）。</summary>
        public bool HomeStandingUp { get; private set; }
        /// <summary>扶手椅上正在播記憶（播完才能起身）。</summary>
        public bool ArmchairRecalling { get; private set; }
        /// <summary>杯子放上架子之後的記憶正在播（播完才能下凳子）。</summary>
        public bool CupRecalling { get; private set; }
        /// <summary>杯子已經放上去、記憶也有了，等下凳子時長大（傳送、離開凳子也會補上，不會卡在青春期）。</summary>
        public bool CupGrowPending { get; private set; }
        /// <summary>0＝沒有、1＝正在站上凳子、2＝正在走下凳子。</summary>
        public int StoolStep { get; private set; }
        /// <summary>擺好碗筷之後的記憶正在播。</summary>
        public bool TableRecalling { get; private set; }
        /// <summary>坐著、站在凳子上時取代一般的 E 提示（null＝用一般提示）。</summary>
        public string HomePrompt { get; private set; }

        private bool armchairRecalled, homeInteractWas, carryingCupWas, stoolMoveWish, stoolGliding, homeClaimE;
        private int lastSeatMask;
        private float? growEye;
        private float standFromEye;
        private LanternGraybox.GroundFloorProps boundHome;

        /// <summary>記憶年齡只會往前（不會倒退、這裡也不會跳級：呼叫的地方決定下一級）。</summary>
        public void GrowTo(MemoryAge a) { if (a > Age) Age = a; }

        /// <summary>坐在扶手椅上的眼高（椅墊頂再往上；小孩比較矮）。</summary>
        public float ArmchairEyeHeight
        {
            get
            {
                var h = World != null ? World.Home : null;
                float seat = h != null ? h.SeatTopY - h.SeatSpot.y - 0.06f : 0.4f;   // 坐下去椅墊會陷一點
                return seat + Mathf.Lerp(0.5f, 0.72f, Mathf.InverseLerp(ChildEyeHeight, AdultEyeHeight, eyeNow));
            }
        }

        /// <summary>現在餐桌上哪幾個座位擺了碗筷（位元）。</summary>
        public int SeatMask
        {
            get
            {
                var h = World != null ? World.Home : null;
                if (h == null) return 0;
                int m = 0;
                for (int s = 0; s < h.SeatSpots.Count; s++) if (SeatTaken(h, s)) m |= 1 << s;
                return m;
            }
        }

        private static bool SeatTaken(LanternGraybox.GroundFloorProps h, int s)
        {
            var at = h.SeatSpots[s];
            foreach (var b in h.Bowls)
            {
                if (b == null || b.Held) continue;
                var p = b.transform.position;
                if (new Vector2(p.x - at.x, p.z - at.z).magnitude < 0.06f && Mathf.Abs(p.y - at.y) < 0.06f) return true;
            }
            return false;
        }

        // ---------------- 廚房的小凳子 ----------------

        private LanternMovable KitchenStool => World != null && World.Home != null ? World.Home.KitchenStool : null;

        /// <summary>小凳子在架子前的位置（已經靠好）。</summary>
        public bool StoolAtShelf
        {
            get
            {
                var s = KitchenStool;
                if (s == null || s.Grabbed || stoolGliding) return false;
                return FlatDist(StoolBottom(s), World.Home.StoolSpot) < 0.04f;
            }
        }

        /// <summary>玩家站在廚房的小凳子上（不論是按 E 站上去還是頂著走上去的）。</summary>
        public bool OnKitchenStool
        {
            get
            {
                var s = KitchenStool;
                if (s == null || s.Box == null || !s.Box.enabled || s.Grabbed) return false;
                var b = s.Box.bounds;
                var feet = Player.transform.position;
                float m = 0.15f;   // 身體有一半以上踩在凳面上就算（凳子很窄）
                return feet.x > b.min.x - m && feet.x < b.max.x + m && feet.z > b.min.z - m && feet.z < b.max.z + m
                    && Mathf.Abs(feet.y - b.max.y) < 0.15f;
            }
        }

        private static float FlatDist(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        private static Vector3 StoolBottom(LanternMovable s) { var b = s.Box.bounds; return new Vector3(b.center.x, b.min.y, b.center.z); }

        private void SetStoolKinematic(bool on)
        {
            var s = KitchenStool;
            var rb = s != null && s.Tether != null ? s.Tether.Body : null;
            if (rb == null || rb.isKinematic == on) return;
            if (on) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
            rb.isKinematic = on;
        }

        /// <summary>放在架子前附近、已經停下來的凳子：慢慢靠到正確的位置（不要求玩家放得很準）。</summary>
        private void StepStoolSnap(float dt)
        {
            var s = KitchenStool;
            stoolGliding = false;
            if (s == null || s.Grabbed || s.Box == null) return;
            var rb = s.Tether != null ? s.Tether.Body : null;
            var at = StoolBottom(s);
            var spot = World.Home.StoolSpot;
            float d = FlatDist(at, spot);
            if (d < 0.005f || d > StoolSnapRadius) return;
            if (rb != null && !rb.isKinematic && rb.velocity.magnitude > 0.35f) return;   // 還在滑、還在掉：等它停
            if (Mathf.Abs(at.y - spot.y) > 0.12f) return;                                // 不是放在地上（例如疊在別的東西上）
            stoolGliding = true;
            var step = Vector3.MoveTowards(new Vector3(at.x, 0f, at.z), new Vector3(spot.x, 0f, spot.z), Mathf.Max(0.02f, dt * 1.6f)) - new Vector3(at.x, 0f, at.z);
            var yaw = Quaternion.Euler(0f, s.transform.eulerAngles.y, 0f);
            if (rb != null) { rb.velocity = Vector3.zero; rb.angularVelocity = Vector3.zero; rb.position += step; rb.rotation = yaw; }
            s.transform.position += step;
            s.transform.rotation = yaw;
            Physics.SyncTransforms();
            if (FlatDist(StoolBottom(s), spot) < 0.005f) { stoolGliding = false; Audio?.Play(LanternAudio.Placed, 0.3f); }
        }

        /// <summary>站上凳子（E）：可以的時候回傳提示文字，否則 null。</summary>
        private string StoolUpPrompt()
        {
            var s = KitchenStool;
            if (s == null || !StoolAtShelf || OnKitchenStool || StoolStep != 0 || seatAnim < 1f || Actions.Held != null || HomeSeated || HomeStandingUp) return null;
            var feet = Player.transform.position;
            var top = new Vector3(s.Box.bounds.center.x, s.TopY, s.Box.bounds.center.z);
            if (FlatDist(feet, top) > 1.15f) return null;
            var to = top - Cam.transform.position;
            if (Vector3.Angle(Cam.transform.forward, to) > 32f) return null;
            if (s.TopY - feet.y > Carry.MaxClimb + 0.05f) return "（太高了，踩不上去）";
            return "E 站上小凳子";
        }

        private void StepOntoStool()
        {
            var s = KitchenStool;
            var b = s.Box.bounds;
            var top = new Vector3(b.center.x, b.max.y + 0.02f, b.center.z);
            var h = World.Home;
            var toShelf = h.CupShelfSpot - top; toShelf.y = 0f;
            float yaw = toShelf.sqrMagnitude > 1e-4f ? Mathf.Atan2(toShelf.x, toShelf.z) * Mathf.Rad2Deg : Player.Yaw;
            // 頭頂撞到吊櫃就往外站一點（最多 0.15 m，身體大半還在凳面上），不要一站上去就被推開。
            if (toShelf.sqrMagnitude > 1e-4f)
            {
                var away = -toShelf.normalized;
                float r = Player.Body.radius, ht = Player.Body.height;
                int mask = ~(1 << LanternRig.ViewLayer);
                for (float o = 0f; o <= 0.151f; o += 0.03f)
                {
                    var p = top + away * o;
                    bool blocked = false;
                    foreach (var c in Physics.OverlapCapsule(p + Vector3.up * (r + 0.04f), p + Vector3.up * (ht - r), r * 0.95f, mask, QueryTriggerInteraction.Ignore))
                        if (c.enabled && !c.transform.IsChildOf(s.transform) && !c.transform.IsChildOf(Player.transform)) { blocked = true; break; }
                    if (!blocked) { top = p; break; }
                }
            }
            SetStoolKinematic(true);   // 站上去的時候凳子不會被身體推走
            StoolStep = 1;
            BeginSeatAnim(top, yaw, -8f, StoolUpSeconds, true);
            Audio?.Play(LanternAudio.Placed, 0.3f);
        }

        /// <summary>從凳子上下來：往離開架子的方向走一步到地上；杯子事件之後在這個過程中長成成人。</summary>
        private void StepOffStool()
        {
            var s = KitchenStool;
            var b = s.Box.bounds;
            var h = World.Home;
            var away = new Vector3(b.center.x - h.CupShelfSpot.x, 0f, b.center.z - h.CupShelfSpot.z);
            if (away.sqrMagnitude < 1e-4f) away = -(Quaternion.Euler(0f, Player.Yaw, 0f) * Vector3.forward);
            away.Normalize();
            float floorY = b.min.y + 0.02f;
            float r = BodyRadiusForHeight(BodyHeightForEye(AdultEyeHeight));
            float half = Mathf.Max(b.extents.x, b.extents.z);
            Vector3 to = new Vector3(b.center.x, floorY, b.center.z) + away * (half + r + 0.06f);
            // 正後方被擋住：試左右兩邊。
            var side = Vector3.Cross(Vector3.up, away);
            foreach (var dir in new[] { away, (away + side).normalized, (away - side).normalized, side, -side })
            {
                var p = new Vector3(b.center.x, floorY, b.center.z) + dir * (half + r + 0.06f);
                if (!Physics.CheckCapsule(p + Vector3.up * (r + 0.05f), p + Vector3.up * 1.7f, r * 0.9f, ~(1 << LanternRig.ViewLayer), QueryTriggerInteraction.Ignore)) { to = p; break; }
            }
            StoolStep = 2;
            BeginSeatAnim(to, Player.Yaw, 0f, StoolDownSeconds, false);
        }

        private void ResetHomeEvents()
        {
            HomeSeated = HomeStandingUp = ArmchairRecalling = CupRecalling = TableRecalling = CupGrowPending = false;
            StoolStep = 0;
            growEye = null;
            armchairRecalled = carryingCupWas = stoolGliding = homeClaimE = false;
            lastSeatMask = 0;
            HomePrompt = null;
            boundHome = null;
        }

        /// <summary>
        /// 傳送：放棄坐著（還沒起身就不算經歷過這段記憶）；站凳子、下凳子中斷。
        /// 杯子已經放上去、記憶也播過了（事件只會發生一次）：直接補上成人，不會卡在青春期、也不會重複長大。
        /// </summary>
        private void CancelHomeSeat()
        {
            if (StoolStep != 0 || CupRecalling || CupGrowPending)
            {
                StoolStep = 0;
                if (CupRecalling) { CupRecalling = false; Subtitles.Clear(); }
                FinishCupGrowth();
                SetStoolKinematic(false);
            }
            if (!HomeSeated && !HomeStandingUp) return;
            HomeSeated = HomeStandingUp = ArmchairRecalling = false;
            armchairRecalled = false;
            HomePrompt = null;
            SetArmchairCollider(true);
        }

        private void FinishCupGrowth()
        {
            growEye = null;
            if (!CupGrowPending) return;
            CupGrowPending = false;
            if (Age == MemoryAge.Teen) GrowTo(MemoryAge.Adult);
        }

        private void SetArmchairCollider(bool on)
        {
            var a = World != null && World.Home != null ? World.Home.Armchair : null;
            if (a == null) return;
            foreach (var c in a.GetComponents<Collider>()) c.enabled = on;
        }

        private void BindHomeEvents()
        {
            var h = World.Home;
            if (h == null || h == boundHome) return;
            boundHome = h;
            lastSeatMask = SeatMask;
            if (h.Armchair != null)
            {
                h.Armchair.PromptFn = () => "E 坐進扶手椅";
                h.Armchair.OnUse = SitInArmchair;
            }
            if (h.CupShelf != null)
            {
                h.CupShelf.PromptFn = p =>
                {
                    if (p != h.Cup || CupRecalling || World.Events.Has(CupMemoryId)) return null;   // 放上去之後架子就是原處（照一般的「放回原處」）
                    if (Age == MemoryAge.Teen && CanReachCupShelf) return "E 把杯子放上去";
                    return Age == MemoryAge.Teen && !OnKitchenStool ? CupTooHighTeen : CupTooHigh;
                };
                h.CupShelf.OnPlace = p =>
                {
                    if (Age != MemoryAge.Teen || !CanReachCupShelf)
                    {
                        Flow.ShowToast(Age == MemoryAge.Teen && !OnKitchenStool ? CupTooHighTeen : "（踮起腳也搆不到最上面那一層。）", 2.5f);
                        return;
                    }
                    PutCupOnShelf();
                    if (World.Events.Once(CupMemoryId))
                    {
                        CupRecalling = true;
                        CupGrowPending = true;
                        foreach (var line in CupLines) Subtitles.Say("", line);
                    }
                };
            }
            for (int s = 0; s < h.Seats.Count; s++)
            {
                int seat = s;
                h.Seats[s].PromptFn = p => !h.Bowls.Contains(p) ? null : SeatTaken(h, seat) ? "（這個位子已經擺了）" : "E 把碗筷擺在這個位子";
                h.Seats[s].OnPlace = p => { if (!SeatTaken(h, seat)) Actions.PlaceCarried(h.SeatSpots[seat], 0f); };
            }
            if (h.DrawerLock != null)
            {
                h.DrawerLock.PromptFn = () => "（抽屜鎖著）";
                h.DrawerLock.OnUse = () => Flow.ShowToast("（抽屜上了鎖。鎖片是黃銅的，鑰匙孔很小。）", 2.5f);
            }
            if (h.DrawerKeyhole != null)
            {
                h.DrawerKeyhole.PromptFn = p => p == h.Key && h.Drawer == null ? "E 用鑰匙打開抽屜" : null;
                h.DrawerKeyhole.OnPlace = p =>
                {
                    Actions.ConsumeCarried();
                    World.UnlockDrawer();
                    World.Events.Mark("unlocked:living.sideboardDrawer");
                    Audio?.Play(LanternAudio.Toggle, 0.6f);
                    Flow.ShowToast("（鑰匙轉了一圈。抽屜開了。）", 2.5f);
                };
            }
        }

        /// <summary>手搆得到最上層架子的杯子空位嗎（跟著身高與腳下的高度走：青春期要站在凳子上）。</summary>
        public bool CanReachCupShelf => World.Home != null && Actions.ReachTop != null && Actions.ReachTop() >= World.Home.CupShelfSpot.y + 0.05f;

        private void SitInArmchair()
        {
            var h = World.Home;
            if (h == null || HomeSeated || HomeStandingUp || seatAnim < 1f || (V2 != null && V2.Seated)) return;
            HomeSeated = true;
            armchairRecalled = false;
            ArmchairRecalling = false;
            SetArmchairCollider(false);   // 坐進去：身體和椅子的碰撞先關掉（起身後再開）
            bool child = Age == MemoryAge.Child;
            BeginSeatAnim(h.SeatSpot + Vector3.up * 0.02f, h.SeatYaw, 4f, child ? 1.1f : 0.8f, child);
            Audio?.Play(LanternAudio.Toggle, 0.3f);
        }

        /// <summary>從扶手椅正前方站起來：身體往前、眼睛跟著動作平順抬高（UpdateEyeHeight 用 standFromEye 接著動作的進度）。</summary>
        private void StandFromArmchair()
        {
            var h = World.Home;
            HomeSeated = false;
            HomeStandingUp = true;
            standFromEye = camEyeNow;
            // 經歷過記憶、主動起身就長大（一次性）。在起身「一開始」就長：
            // 這樣站起來的那一下視線一路往上到青春期的高度（以前是小孩先滑下椅子變矮、站好後才又長高，一上一下很突兀）。
            if (armchairRecalled && Age == MemoryAge.Child && World.Events.Once(ArmchairMemoryId)) GrowTo(MemoryAge.Teen);
            armchairRecalled = false;
            BeginSeatAnim(h.StandSpot + Vector3.up * 0.02f, h.SeatYaw, 0f, StandUpSeconds, false);
        }

        private void FinishStand()
        {
            HomeStandingUp = false;
            SetArmchairCollider(true);
        }

        /// <summary>杯子放上最上層的架子；從此架子就是它的原處（只有成人搆得到）。</summary>
        private void PutCupOnShelf()
        {
            var h = World.Home;
            if (h == null || Actions.Carrying != h.Cup) return;
            Actions.PlaceCarried(h.CupShelfSpot, 0f);
            h.Cup.MoveHomeHere();
            h.Cup.ReachY = h.CupShelfSpot.y;
        }

        private bool SubtitlesDone => !Subtitles.Showing && Subtitles.Queued == 0;

        /// <summary>
        /// 在 Actions 之前：這一格的 E 要不要由一樓事件接手（站上／走下小凳子）。接手時 Actions 收不到 E（不會同時抓起凳子或放下杯子）。
        /// </summary>
        private LanternActionInput PreStepHomeEvents(LanternActionInput act, Vector2 move)
        {
            stoolMoveWish = move.sqrMagnitude > 0.25f;
            homeClaimE = false;
            if (World.Home == null || KitchenStool == null) return act;
            bool onStool = OnKitchenStool && StoolStep == 0 && seatAnim >= 1f;
            if (onStool && !CupRecalling && Actions.Carrying == null) homeClaimE = true;
            else if (!onStool && StoolUpPrompt() == "E 站上小凳子") homeClaimE = true;
            if (homeClaimE) act.Interact = false;
            return act;
        }

        private void StepHomeEvents(float dt, LanternActionInput act)
        {
            bool eDown = act.Interact && !homeInteractWas;
            homeInteractWas = act.Interact;
            HomePrompt = null;
            var h = World.Home;
            if (h == null) { growEye = null; return; }
            BindHomeEvents();
            StepYardCabinet(dt);
            StepBasement(dt);
            // 鐵盒在高櫃頂上時，蓋子和裡面的東西也要搆得到高處；拿下來放在別處就不限。
            var tin = World.V2CookieTin;
            if (tin != null)
            {
                float reach = tin.AtHome ? h.TinHomeReach : float.NegativeInfinity;
                if (h.TinLid != null) h.TinLid.ReachY = reach;
                if (h.Envelope != null) h.Envelope.ReachY = reach;
                if (h.Key != null) h.Key.ReachY = reach;
            }
            // 第一次拿起杯子（還沒放上去過）：提示它平常放在哪裡。
            bool carryingCup = h.Cup != null && Actions.Carrying == h.Cup;
            if (carryingCup && !carryingCupWas && !World.Events.Has(CupMemoryId)) Flow.ShowToast(CupShelfHint, 3f);
            carryingCupWas = carryingCup;
            if (HomeSeated)
            {
                if (seatAnim < 1f) HomePrompt = "";
                else
                {
                    if (!armchairRecalled && !ArmchairRecalling && Age == MemoryAge.Child && !World.Events.Has(ArmchairMemoryId))
                    {
                        ArmchairRecalling = true;
                        foreach (var line in ArmchairLines) Subtitles.Say("", line);
                    }
                    if (ArmchairRecalling && SubtitlesDone) { ArmchairRecalling = false; armchairRecalled = true; }
                    if (ArmchairRecalling) HomePrompt = "";
                    else
                    {
                        HomePrompt = "E 起身";
                        if (eDown) StandFromArmchair();
                    }
                }
            }
            else if (HomeStandingUp)
            {
                HomePrompt = "";
                if (seatAnim >= 1f) FinishStand();
            }
            StepKitchenStool(dt, act, eDown);
            // 擺碗筷：座位有變化時才判斷；只有那天晚上的兩個位子擺了（其他位子空著）才算。
            if (h.Seats.Count > 0 && !World.Events.Has(TableMemoryId))
            {
                int mask = SeatMask;
                if (mask != lastSeatMask)
                {
                    lastSeatMask = mask;
                    int filled = 0; for (int m = mask; m != 0; m &= m - 1) filled++;
                    if (mask == h.CorrectSeatMask && World.Events.Once(TableMemoryId))
                    {
                        TableRecalling = true;
                        foreach (var line in TableLines) Subtitles.Say("", line);
                        Audio?.Play(LanternAudio.RestoreDone, 0.6f);
                    }
                    else if (filled >= 2) { Flow.ShowToast(TableWrong, 2.5f); Audio?.Play(LanternAudio.Toggle, 0.5f); }
                }
            }
            if (TableRecalling && SubtitlesDone) TableRecalling = false;
        }

        private void StepKitchenStool(float dt, LanternActionInput act, bool eDown)
        {
            var s = KitchenStool;
            if (s == null) { if (CupGrowPending) FinishCupGrowth(); return; }
            // act 是原始輸入（Actions 那邊被接手時收不到 E，這裡收得到）。
            bool claimedDown = homeClaimE && eDown;
            if (StoolStep == 1)
            {
                HomePrompt = "";
                if (seatAnim >= 1f) StoolStep = 0;
                return;
            }
            if (StoolStep == 2)
            {
                HomePrompt = "";
                // 下凳子的過程中長大：眼高跟著動作從青春期變成成人，所以下來時眼睛幾乎沒有變低。
                if (CupGrowPending && Age == MemoryAge.Teen) growEye = Mathf.Lerp(TeenEyeHeight, AdultEyeHeight, Mathf.SmoothStep(0f, 1f, seatAnim));
                if (seatAnim >= 1f) { StoolStep = 0; FinishCupGrowth(); SetStoolKinematic(false); }
                return;
            }
            bool onStool = OnKitchenStool;
            if (onStool)
            {
                SetStoolKinematic(true);
                if (CupRecalling)
                {
                    HomePrompt = "";
                    if (SubtitlesDone)
                    {
                        CupRecalling = false;
                        if (Actions.Carrying == null) HomePrompt = "E 從小凳子上下來";   // 下一格起 E 由這裡接手
                    }
                    return;
                }
                if (homeClaimE)
                {
                    HomePrompt = "E 從小凳子上下來";
                    if (claimedDown || stoolMoveWish) StepOffStool();
                }
                else if (stoolMoveWish) StepOffStool();
                return;
            }
            // 不在凳子上：記憶播完、等著長大卻已經離開凳子（例如被推下來）→ 直接補上。
            if (CupRecalling && SubtitlesDone) CupRecalling = false;
            if (CupGrowPending && !CupRecalling) FinishCupGrowth();
            SetStoolKinematic(false);
            StepStoolSnap(dt);
            var up = StoolUpPrompt();
            if (up != null)
            {
                if (homeClaimE) { HomePrompt = up; if (claimedDown) StepOntoStool(); }
                else if (Actions.Carrying == null && Actions.Held == null && string.IsNullOrEmpty(Actions.Prompt)) HomePrompt = up;
            }
        }
    }
}
