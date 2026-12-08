using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 提燈能量 QA 場景（選單「Shepherd/提燈能量 QA（能量＋雙態互動）」）：接上暗房裡的測試物件與牆上按鈕，
    /// 並在畫面右上角顯示能量（簡單的測試讀數，不是正式 UI）。只在 LanternPrototypeQA.LanternEnergyQA 勾選時建立。
    /// </summary>
    public sealed class LanternEnergyQA
    {
        public static readonly float[] DrainChoices = { 30f, 60f, 15f };
        public static readonly float[] RechargeChoices = { 10f, 20f, 5f };
        /// <summary>細部操作：有光、按住 E 時，從 0 到 1 要幾秒。</summary>
        public const float FineSeconds = 3f;
        public const string StandWarn = "（腳下的記憶在變淡……把燈點亮，或先下來）";

        private readonly LanternPrototypeQA qa;
        public LanternGraybox.EnergyQAProps Props { get; }
        public float FineProgress { get; private set; }
        public bool FineDone { get; private set; }
        /// <summary>這一格正在按住 E 對刻度。</summary>
        public bool FineHolding { get; private set; }
        public bool FinePausedByDark { get; private set; }
        public int StandWarnings { get; private set; }
        private bool looseWarned, anchorWarned;
        private int drainIdx, rechargeIdx;
        private GUIStyle title, body;

        public LanternEnergyQA(LanternPrototypeQA qa)
        {
            this.qa = qa;
            Props = qa.World.EnergyQA;
            if (Props == null) return;
            var e = qa.Energy;
            var v2 = qa.V2;
            Props.FloorSpot.PromptFn = () => v2.LanternPlaced ? "" : "E 把提燈放在地上";
            Props.FloorSpot.OnUse = () => { if (!v2.LanternPlaced) v2.PlaceLanternAt(Props.FloorSpotAt, "（把提燈放在地上）"); };
            Props.TableSpot.PromptFn = () => v2.LanternPlaced ? "" : "E 把提燈放在桌上";
            Props.TableSpot.OnUse = () => { if (!v2.LanternPlaced) v2.PlaceLanternAt(Props.TableSpotAt, "（把提燈放在桌上）"); };
            Props.FineDial.PromptFn = FinePrompt;
            Props.FineDial.OnUse = null;   // 按住才算（Step 裡處理）
            Props.AnchorBtn.PromptFn = () => Props.Anchorable.Anchored ? "E 解除右邊平台的錨定" : "E 錨定右邊的平台（之後沒有光也會留著）";
            Props.AnchorBtn.OnUse = ToggleAnchor;
            Props.Refill.PromptFn = () => "E 能量補滿";
            Props.Refill.OnUse = () => e.Refill();
            Props.Set20.PromptFn = () => "E 能量設為 20%";
            Props.Set20.OnUse = () => e.Value = 0.2f;
            Props.Set3.PromptFn = () => "E 能量設為 3%（馬上看耗盡）";
            Props.Set3.OnUse = () => e.Value = 0.03f;
            Props.DrainCycle.PromptFn = () => "E 從滿到空的時間：" + e.DrainSeconds.ToString("0") + " 秒 → " + DrainChoices[(drainIdx + 1) % DrainChoices.Length].ToString("0") + " 秒";
            Props.DrainCycle.OnUse = () => { drainIdx = (drainIdx + 1) % DrainChoices.Length; e.DrainSeconds = DrainChoices[drainIdx]; };
            Props.RechargeCycle.PromptFn = () => "E 從空到滿的時間：" + e.RechargeSeconds.ToString("0") + " 秒 → " + RechargeChoices[(rechargeIdx + 1) % RechargeChoices.Length].ToString("0") + " 秒";
            Props.RechargeCycle.OnUse = () => { rechargeIdx = (rechargeIdx + 1) % RechargeChoices.Length; e.RechargeSeconds = RechargeChoices[rechargeIdx]; };
            Props.AgeCycle.PromptFn = () => "E 切換年齡（現在：" + LanternHomeQA.AgeName(qa.Age) + "）";
            Props.AgeCycle.OnUse = () => qa.DebugSetAge((LanternPrototypeQA.MemoryAge)(((int)qa.Age + 1) % 3));
            Props.ResetFirstDark.PromptFn = () => qa.World.Events.Has(LanternPrototypeQA.FirstDarkEvent) ? "E 重設「第一次熄燈」字幕（可以再看一次）" : "（第一次熄燈的字幕還沒出現過）";
            Props.ResetFirstDark.OnUse = () => qa.World.Events.Forget(LanternPrototypeQA.FirstDarkEvent);
            Props.Loose.StoodOn = () => StandingOn(Props.Loose);
            Props.Anchorable.StoodOn = () => StandingOn(Props.Anchorable);
        }

        /// <summary>細部操作是否「照得到」（提燈的顯形範圍蓋到刻度盤）。</summary>
        public bool DialLit => qa.Rig.On && LanternReveal.IsReal(Props.FineDial.transform.position);

        private string FinePrompt()
        {
            if (FineDone) return "（刻度對好了）";
            int pct = Mathf.RoundToInt(FineProgress * 100f);
            if (!DialLit) return "（太暗了，看不清刻度……先停著，進度 " + pct + "% 不會丟）";
            return "按住 E 慢慢對準刻度（" + pct + "%）";
        }

        private void ToggleAnchor()
        {
            var m = Props.Anchorable;
            if (m.Anchored) { m.Anchored = false; qa.Flow.ShowToast("（解除錨定：右邊的平台又只在光下才存在）", 2.5f); return; }
            if (!m.Present) { qa.Flow.ShowToast("（要先用提燈照出平台，才錨定得住）", 2.5f); return; }
            m.Anchored = true;
            qa.Audio?.Play(LanternAudio.Placed, 0.45f);
            qa.Flow.ShowToast("（右邊的平台錨定了：沒有光也會留著）", 2.5f);
        }

        /// <summary>玩家的腳在這座平台頂上嗎。</summary>
        public bool StandingOn(LanternMemory m)
        {
            if (m == null || m.Solid == null) return false;
            var b = m.Solid.bounds;
            var feet = qa.Player.transform.position;
            float r = qa.Player.Body != null ? qa.Player.Body.radius * 0.5f : 0.1f;
            return feet.x > b.min.x - r && feet.x < b.max.x + r && feet.z > b.min.z - r && feet.z < b.max.z + r
                && feet.y > b.max.y - 0.2f && feet.y < b.max.y + 0.35f;
        }

        /// <summary>現在正在做需要提燈的事（細部操作、站在沒錨定的記憶平台上）。</summary>
        public bool LanternDependent => FineHolding || StandingOn(Props.Loose) || !Props.Anchorable.Anchored && StandingOn(Props.Anchorable);

        public void Step(float dt, LanternActionInput act)
        {
            if (Props == null) return;
            // 放著的提燈模型也跟著呼吸、開關（同一盞燈）。
            if (qa.Rig.PlacedGlow == null && qa.World.V2PlacedLantern != null)
                qa.Rig.PlacedGlow = qa.World.V2PlacedLantern.GetComponentInChildren<Renderer>(true);
            // C. 細部操作：按住 E 對準刻度；有光才前進，沒光先停（不失敗、不倒退）。
            FineHolding = !FineDone && act.Interact && qa.Inspecting == null && qa.Actions.Aimed == Props.FineDial;
            FinePausedByDark = FineHolding && !DialLit;
            if (FineHolding && !FinePausedByDark)
            {
                FineProgress = Mathf.Min(1f, FineProgress + dt / FineSeconds);
                if (FineProgress >= 1f) { FineDone = true; qa.Audio?.Play(LanternAudio.RestoreDone, 0.4f); qa.Flow.ShowToast("（刻度對好了）", 2f); }
            }
            // D. 站在沒錨定的平台上、光離開：先提醒一次（平台在緩衝時間內慢慢變淡）。
            Warn(Props.Loose, ref looseWarned);
            Warn(Props.Anchorable, ref anchorWarned);
        }

        private void Warn(LanternMemory m, ref bool warned)
        {
            if (m.Buffering && !warned) { warned = true; StandWarnings++; qa.Flow.ShowToast(StandWarn, 2.5f); qa.Audio?.Play(LanternAudio.LanternLow, 0.35f); }
            if (!m.Buffering) warned = false;
        }

        public void OnGUI()
        {
            if (Props == null) return;
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 17, font = LanternFonts.UI };
                title.normal.textColor = new Color(1f, 0.97f, 0.9f);
                body = new GUIStyle(title) { fontSize = 13, wordWrap = true };
                body.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            }
            var e = qa.Energy;
            float w = Screen.width;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(w - 430, 6, 424, 214), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(w - 422, 10, 410, 24), "提燈能量 QA（測試讀數，不是正式 UI）", title);
            // 能量條：偏低時變橘、可以重新點亮的門檻畫一條細線。
            var bar = new Rect(w - 422, 38, 300, 12);
            GUI.color = new Color(1f, 1f, 1f, 0.2f); GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = e.Low ? new Color(1f, 0.55f, 0.2f) : new Color(1f, 0.85f, 0.5f);
            GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * e.Value, bar.height), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 1f, 1f, 0.7f); GUI.DrawTexture(new Rect(bar.x + bar.width * e.RelightMin, bar.y - 2, 1, bar.height + 4), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(w - 114, 33, 110, 20), (e.Value * 100f).ToString("0") + "%" + (e.Low ? " 偏低" : ""), body);
            string where = qa.V2.LanternPlaced ? (Vector3.Distance(qa.V2.LanternSpot, Props.TableSpotAt) < 0.1f ? "放在桌上" : "放在地上") : "拿在手上";
            GUI.Label(new Rect(w - 422, 56, 410, 18), "提燈：" + (qa.Rig.On ? "亮" : "熄") + "・" + where + "　光圈 " + qa.Rig.CurrentRadius.ToString("0.00") + " m　呼吸 ×" + qa.Rig.Breath.ToString("0.000"), body);
            GUI.Label(new Rect(w - 422, 74, 410, 18), "滿→空 " + e.DrainSeconds.ToString("0") + " 秒・空→滿 " + e.RechargeSeconds.ToString("0") + " 秒・偏低 " + (e.LowFraction * 100f).ToString("0") + "%・可重新點亮 " + (e.RelightMin * 100f).ToString("0") + "%", body);
            GUI.Label(new Rect(w - 422, 92, 410, 18), "耗盡 ×" + e.Depletions + "　偏低提醒 ×" + e.LowWarnings + "　點不亮 ×" + qa.RelightRefused + "　年齡 " + LanternHomeQA.AgeName(qa.Age), body);
            GUI.Label(new Rect(w - 422, 110, 410, 18), "刻度 " + Mathf.RoundToInt(FineProgress * 100f) + "%" + (FinePausedByDark ? "（太暗，暫停）" : "") + "　左平台 " + MemState(Props.Loose) + "　右平台 " + MemState(Props.Anchorable), body);
            GUI.Label(new Rect(w - 422, 128, 410, 18), "便條記憶頁（光下看過）：" + Bits(Props.Note.MemorySeenMask, Props.Note.MemoryPages.Length) + "　第一次熄燈字幕：" + (qa.World.Events.Has(LanternPrototypeQA.FirstDarkEvent) ? "已出現" : "還沒"), body);
            GUI.Label(new Rect(w - 422, 148, 410, 70), "F 開關提燈（放著也能開關）・E 放下／拿回／互動・按住 E 對刻度\n站上平台再熄燈：左邊會先警告再慢慢消失；右邊錨定後不會\n西牆按鈕：能量、消耗／恢復時間、年齡、重設字幕", body);
        }

        private static string MemState(LanternMemory m) => m.Anchored ? "錨定" : m.Buffering ? "不穩 " + (m.Instability * 100f).ToString("0") + "%" : m.Present ? "存在" : "消失";
        private static string Bits(int mask, int n) { var s = ""; for (int i = 0; i < n; i++) s += (mask & (1 << i)) != 0 ? "■" : "□"; return s; }
    }
}
