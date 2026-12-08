using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    // =====================================================================================
    // Case01 一樓 Phase 2（2026-12-08）：兩段成長事件的灰盒演出（設計總綱 §16.1；台詞是佔位，待劇本）。
    //   客廳：E 坐進扶手椅 → 可以轉頭看 → 幼年時播一段記憶 → 主動 E 起身 → 平順地長成青春期。只發生一次。
    //   廚房：拿起杯子 → 放回原處 → 青春期時播一段記憶 → 平順地長成成人。只發生一次；幼年放回去只會「想不起來」，不會跳級。
    // 普通房門、跨越房間都不再改變年齡。事件紀錄跟著 World.Events（整個重新開始才清）。
    // =====================================================================================
    public sealed partial class LanternPrototypeQA
    {
        public const string ArmchairMemoryId = "memory:living.armchair", CupMemoryId = "memory:kitchen.cup";
        /// <summary>佔位台詞（之後換成劇本）。</summary>
        public static readonly string[] ArmchairLines = { "（陷進扶手椅裡。椅墊的味道很熟悉。）", "（記憶片段——佔位：客廳的生活記憶，台詞待劇本）" };
        public static readonly string[] CupLines = { "（記憶片段——佔位：廚房的杯子記憶，台詞待劇本）", "（……）" };
        public const string CupTooYoung = "（好像想起了什麼……又想不起來。）";

        /// <summary>坐在客廳的扶手椅上。</summary>
        public bool HomeSeated { get; private set; }
        /// <summary>正在從扶手椅站起來（動作播放中）。</summary>
        public bool HomeStandingUp { get; private set; }
        /// <summary>扶手椅上正在播記憶（播完才能起身）。</summary>
        public bool ArmchairRecalling { get; private set; }
        /// <summary>杯子的記憶正在播（播完就長成成人）。</summary>
        public bool CupRecalling { get; private set; }
        /// <summary>坐著時取代一般的 E 提示（null＝用一般提示）。</summary>
        public string HomePrompt { get; private set; }

        private bool armchairRecalled, homeInteractWas;
        private LanternUsable boundArmchair;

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

        private void ResetHomeEvents()
        {
            HomeSeated = HomeStandingUp = ArmchairRecalling = CupRecalling = false;
            armchairRecalled = false;
            HomePrompt = null;
            boundArmchair = null;
        }

        /// <summary>傳送：放棄坐著（還沒起身就不算經歷過這段記憶）。</summary>
        private void CancelHomeSeat()
        {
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
            if (h == null || h.Armchair == null || h.Armchair == boundArmchair) return;
            boundArmchair = h.Armchair;
            h.Armchair.PromptFn = () => "E 坐下";
            h.Armchair.OnUse = SitInArmchair;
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

        private void OnHomePutBack(LanternPickup p)
        {
            var h = World.Home;
            if (h == null || p == null || p != h.Cup || CupRecalling || World.Events.Has(CupMemoryId)) return;
            if (Age == MemoryAge.Teen)
            {
                CupRecalling = true;
                foreach (var line in CupLines) Subtitles.Say("", line);
            }
            else if (Age == MemoryAge.Child) Flow.ShowToast(CupTooYoung, 3f);   // 幼年可以先探索，但不能跳級
        }

        private bool SubtitlesDone => !Subtitles.Showing && Subtitles.Queued == 0;

        private void StepHomeEvents(float dt, LanternActionInput act)
        {
            bool eDown = act.Interact && !homeInteractWas;
            homeInteractWas = act.Interact;
            HomePrompt = null;
            var h = World.Home;
            if (h == null) return;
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
            if (CupRecalling && SubtitlesDone)
            {
                CupRecalling = false;
                if (Age == MemoryAge.Teen && World.Events.Once(CupMemoryId)) GrowTo(MemoryAge.Adult);
            }
        }
    }
}
