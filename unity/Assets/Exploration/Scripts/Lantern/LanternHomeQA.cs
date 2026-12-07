using System.Linq;
using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 一樓互動 QA 場景（選單「Shepherd/一樓互動 QA（測試道具＋字幕）」）：把 QA 房間牆上的按鈕接到字幕、年齡、一次性記憶事件，
    /// 並在畫面右上角顯示目前的事件狀態。只在 LanternPrototypeQA.HomeInteractQA 勾選時建立；正式遊戲沒有這些。
    /// 台詞全部是測試用的佔位句子，不是劇本。
    /// </summary>
    public sealed class LanternHomeQA
    {
        public const string MemoryId = "memory:qa.test";
        private readonly LanternPrototypeQA qa;
        public LanternGraybox.HomeQAProps Props { get; }
        public int MemoryFired { get; private set; }
        public bool Dim { get; private set; }
        private GUIStyle title, body;

        public LanternHomeQA(LanternPrototypeQA qa)
        {
            this.qa = qa;
            Props = qa.World.HomeQA;
            if (Props == null) return;
            var s = qa.Subtitles;
            Props.SubShort.PromptFn = () => "E 播放測試字幕（單句）";
            Props.SubShort.OnUse = () => s.Say("測試者", "這是一句測試字幕。");
            Props.SubSequence.PromptFn = () => "E 播放測試字幕（連續三句，含沒有說話者的旁白）";
            Props.SubSequence.OnUse = () => { s.Say("測試者甲", "第一句，從下方淡入。"); s.Say("測試者乙", "第二句，換另一個人說。"); s.Say("", "（第三句：沒有說話者的聲音描述）"); };
            Props.SubLong.PromptFn = () => "E 播放測試字幕（很長的一句，測換行與停留時間）";
            Props.SubLong.OnUse = () => s.Say("測試者", "這是一句故意寫得很長的測試字幕，用來確認文字超過一行時會自動換行、置中，停留時間也會跟著字數變長，而且不會擋到準心下方的互動提示。");
            Props.SubClear.PromptFn = () => "E 清除字幕";
            Props.SubClear.OnUse = () => s.Clear();
            Props.AgeCycle.PromptFn = () => "E 切換年齡（現在：" + AgeName(qa.Age) + "）";
            Props.AgeCycle.OnUse = () => qa.DebugSetAge((LanternPrototypeQA.MemoryAge)(((int)qa.Age + 1) % 3));
            Props.MemoryOnce.PromptFn = () => qa.World.Events.Has(MemoryId) ? "（這段測試記憶已經觸發過，不會再發生）" : "E 觸發一次性記憶事件（只會發生一次）";
            // 字幕可讀性要在明亮、昏暗（只剩提燈）兩種光線下看（§16.4 驗收）。
            Props.Lights.PromptFn = () => "E 房間燈光：" + (Dim ? "暗（只剩提燈）→ 亮" : "亮 → 暗（只剩提燈）");
            Props.Lights.OnUse = () => { Dim = !Dim; foreach (var l in Props.RoomLights) if (l != null) l.intensity = Dim ? 0.05f : 1.6f; };
            Props.MemoryOnce.OnUse = () => { if (qa.World.Events.Once(MemoryId)) { MemoryFired++; s.Say("", "（測試：一次性記憶事件觸發）"); } };
        }

        public static string AgeName(LanternPrototypeQA.MemoryAge a) => a == LanternPrototypeQA.MemoryAge.Child ? "幼年" : a == LanternPrototypeQA.MemoryAge.Teen ? "青春期" : "成年";

        public void OnGUI()
        {
            if (title == null)
            {
                title = new GUIStyle(GUI.skin.label) { fontSize = 17, font = LanternFonts.UI };
                title.normal.textColor = new Color(1f, 0.97f, 0.9f);
                body = new GUIStyle(title) { fontSize = 13, wordWrap = true };
                body.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            }
            float w = Screen.width;
            var ev = qa.World.Events.All.OrderBy(kv => kv.Key).Select(kv => kv.Key + (kv.Value > 1 ? " ×" + kv.Value : "")).ToList();
            float h = 128f + Mathf.Min(12, ev.Count) * 17f;
            GUI.color = new Color(0f, 0f, 0f, 0.55f);
            GUI.DrawTexture(new Rect(w - 430, 6, 424, h), Texture2D.whiteTexture);
            GUI.color = Color.white;
            float reach = qa.Actions.ReachTop != null ? qa.Actions.ReachTop() : 0f;
            GUI.Label(new Rect(w - 422, 10, 410, 24), "一樓互動 QA（測試道具，不是正式場景）", title);
            GUI.Label(new Rect(w - 422, 34, 410, 18), "年齡 " + AgeName(qa.Age) + "　眼高 " + qa.Player.EyeHeightValue.ToString("0.00") + " m　手搆得到 " + reach.ToString("0.00") + " m", body);
            GUI.Label(new Rect(w - 422, 52, 410, 18), "手上：" + (qa.Actions.Carrying != null ? qa.Actions.Carrying.Label : "（沒有）") + "　字幕排隊 " + qa.Subtitles.Queued, body);
            GUI.Label(new Rect(w - 422, 70, 410, 36), "E 開關／拿起／放下／放回／近看；近看中滑鼠轉、左鍵或 A D 翻頁、E 或 Esc 放下", body);
            GUI.Label(new Rect(w - 422, 106, 410, 18), "事件紀錄（長大不會清掉）：" + (ev.Count == 0 ? "（還沒有）" : ""), body);
            for (int i = 0; i < Mathf.Min(12, ev.Count); i++) GUI.Label(new Rect(w - 410, 124 + i * 17, 400, 18), ev[i], body);
        }
    }
}
