using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    // =====================================================================================
    // Case01 一樓 Phase 2（2026-12-08）：兩段成長事件與三個小謎題的灰盒演出（設計總綱 §16.1；台詞是佔位，待劇本）。
    //   客廳：E 坐進扶手椅 → 可以轉頭看 → 幼年時播一段記憶 → 主動 E 起身 → 平順地長成青春期。只發生一次。
    //   廚房：杯子真正的位置在牆上最上層的架子（使用者 2026-12-08：放回去就直接變高太突兀，要有轉變的契機）。
    //         幼年搆不到；青春期對著架子「按住 E 踮起腳」→ 一邊播記憶、一邊慢慢長高 → 放上去的那一刻剛好成人。放開 E 就停在那裡。只發生一次。
    //   餐廳：擺碗筷——三副碗筷收在廚房下層的架子（青春期以後搆得到），餐桌四個座位只有兩個是那天晚上的位子；
    //         提燈照到桌面才看得到碗底的痕跡。只擺對的兩個位子（其他位子空著）→ 播記憶；擺錯會說「好像不是這樣擺的」。
    //   客廳：鐵盒裡的鑰匙 → 拿去對準餐邊櫃中間的抽屜 → 打開 → 裡面的便條（內容待劇本）。
    // 普通房門、跨越房間都不再改變年齡。事件紀錄跟著 World.Events（整個重新開始才清）。
    // =====================================================================================
    public sealed partial class LanternPrototypeQA
    {
        public const string ArmchairMemoryId = "memory:living.armchair", CupMemoryId = "memory:kitchen.cup", TableMemoryId = "memory:dining.table";
        /// <summary>佔位台詞（之後換成劇本）。</summary>
        public static readonly string[] ArmchairLines = { "（陷進扶手椅裡。椅墊的味道很熟悉。）", "（記憶片段——佔位：客廳的生活記憶，台詞待劇本）" };
        public static readonly string[] CupLines = { "（記憶片段——佔位：廚房的杯子記憶，台詞待劇本）", "（……）" };
        public static readonly string[] TableLines = { "（記憶片段——佔位：那天晚上的餐桌，台詞待劇本）", "（……）" };
        public const string CupShelfHint = "（這個杯子平常收在牆上最高那一層架子上。）";
        public const string TableWrong = "（好像不是這樣擺的……）";
        /// <summary>青春期踮腳把杯子放上去要按住 E 多久（秒）。</summary>
        public const float CupReachSeconds = 5f;

        /// <summary>坐在客廳的扶手椅上。</summary>
        public bool HomeSeated { get; private set; }
        /// <summary>正在從扶手椅站起來（動作播放中）。</summary>
        public bool HomeStandingUp { get; private set; }
        /// <summary>扶手椅上正在播記憶（播完才能起身）。</summary>
        public bool ArmchairRecalling { get; private set; }
        /// <summary>踮腳把杯子放上架子的過程中（一邊播記憶、一邊長高）。</summary>
        public bool CupRecalling { get; private set; }
        /// <summary>踮腳的進度（0～1；按住 E 才會往前）。</summary>
        public float CupReachProgress { get; private set; }
        /// <summary>擺好碗筷之後的記憶正在播。</summary>
        public bool TableRecalling { get; private set; }
        /// <summary>坐著、踮腳時取代一般的 E 提示（null＝用一般提示）。</summary>
        public string HomePrompt { get; private set; }

        private bool armchairRecalled, homeInteractWas, carryingCupWas;
        private int lastSeatMask;
        private float? growEye;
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

        private void ResetHomeEvents()
        {
            HomeSeated = HomeStandingUp = ArmchairRecalling = CupRecalling = TableRecalling = false;
            CupReachProgress = 0f;
            growEye = null;
            armchairRecalled = carryingCupWas = false;
            lastSeatMask = 0;
            HomePrompt = null;
            boundHome = null;
        }

        /// <summary>傳送：放棄坐著（還沒起身就不算經歷過這段記憶）；踮腳放杯子也中斷（回到青春期的身高）。</summary>
        private void CancelHomeSeat()
        {
            if (CupRecalling) { CupRecalling = false; CupReachProgress = 0f; growEye = null; HomePrompt = null; }
            if (!HomeSeated && !HomeStandingUp) return;
            HomeSeated = HomeStandingUp = ArmchairRecalling = false;
            armchairRecalled = false;
            HomePrompt = null;
            SetArmchairCollider(true);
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
                h.Armchair.PromptFn = () => "E 坐下";
                h.Armchair.OnUse = SitInArmchair;
            }
            if (h.CupShelf != null)
            {
                h.CupShelf.PromptFn = p =>
                {
                    if (p != h.Cup || CupRecalling || World.Events.Has(CupMemoryId)) return null;   // 放上去之後架子就是原處（照一般的「放回原處」）
                    return Age == MemoryAge.Child ? "（太高了，放不上去）" : Age == MemoryAge.Teen ? "按住 E 踮起腳，把杯子放上去" : "E 把杯子放上去";
                };
                h.CupShelf.OnPlace = p =>
                {
                    if (Age == MemoryAge.Child) { Flow.ShowToast("（踮起腳也搆不到最上面那一層。）", 2.5f); return; }
                    if (Age == MemoryAge.Teen) BeginCupReach();
                    else PutCupOnShelf();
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
                h.DrawerLock.OnUse = () => Flow.ShowToast("（抽屜上了鎖。鑰匙孔很小。）", 2.5f);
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

        private void StandFromArmchair()
        {
            var h = World.Home;
            HomeSeated = false;
            HomeStandingUp = true;
            BeginSeatAnim(h.StandSpot + Vector3.up * 0.02f, Player.Yaw, 0f, 0.6f, false);
        }

        private void FinishStand()
        {
            HomeStandingUp = false;
            SetArmchairCollider(true);
            // 經歷過記憶、主動起身之後才長大（一次性）。眼高、身體跟著平順過渡（UpdateEyeHeight）。
            if (armchairRecalled && Age == MemoryAge.Child && World.Events.Once(ArmchairMemoryId)) GrowTo(MemoryAge.Teen);
            armchairRecalled = false;
        }

        /// <summary>青春期：踮起腳開始把杯子往上放（記憶開始播；按住 E 才會往上）。</summary>
        private void BeginCupReach()
        {
            if (CupRecalling) return;
            CupRecalling = true;
            CupReachProgress = 0f;
            foreach (var line in CupLines) Subtitles.Say("", line);
            Audio?.Play(LanternAudio.Toggle, 0.3f);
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

        private void StepHomeEvents(float dt, LanternActionInput act)
        {
            bool eDown = act.Interact && !homeInteractWas;
            homeInteractWas = act.Interact;
            HomePrompt = null;
            var h = World.Home;
            if (h == null) { growEye = null; return; }
            BindHomeEvents();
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
            if (carryingCup && !carryingCupWas && !CupRecalling && !World.Events.Has(CupMemoryId)) Flow.ShowToast(CupShelfHint, 3f);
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
            // 踮腳放杯子：按住 E 往上伸（眼高跟著從青春期慢慢變成成人），放開就停；伸到頂＝放上去、長成成人。
            if (CupRecalling)
            {
                if (!carryingCup) { CupRecalling = false; CupReachProgress = 0f; growEye = null; }
                else
                {
                    if (act.Interact) CupReachProgress = Mathf.Min(1f, CupReachProgress + dt / CupReachSeconds);
                    growEye = Mathf.Lerp(TeenEyeHeight, AdultEyeHeight, Mathf.SmoothStep(0f, 1f, CupReachProgress));
                    HomePrompt = act.Interact ? "" : "按住 E 往上伸";
                    if (CupReachProgress >= 1f)
                    {
                        CupRecalling = false;
                        growEye = null;
                        PutCupOnShelf();
                        if (World.Events.Once(CupMemoryId)) GrowTo(MemoryAge.Adult);
                        HomePrompt = null;
                    }
                }
            }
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
    }
}
