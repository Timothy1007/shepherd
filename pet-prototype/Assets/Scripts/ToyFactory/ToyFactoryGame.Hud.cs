using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>一顆按鍵和它現在會做的事。</summary>
    public readonly struct KeyHint
    {
        public readonly string Key, Words;
        public KeyHint(string key, string words) { Key = key; Words = words; }
    }

    // 試走用的簡單介面，不是正式美術。
    public sealed partial class ToyFactoryGame
    {
        private const float DesignHeight = 720f;   // 以 720 高排版，再照視窗高度放大
        private const float RowHeight = 30f, KeyPad = 9f, WordGap = 7f, HintGap = 22f, BoxPad = 12f;
        private static readonly Color Panel = new Color(0.08f, 0.09f, 0.12f, 0.72f), Cap = new Color(1f, 0.86f, 0.35f);
        private static readonly Color RefusalPanel = new Color(0.45f, 0.12f, 0.1f, 0.85f), CheerPanel = new Color(0.12f, 0.36f, 0.2f, 0.85f);
        private readonly List<KeyHint> hints = new List<KeyHint>();
        private GUIStyle goalStyle, noteStyle, wordStyle, keyStyle, objectKey, actionStyle;
        private const float KeySize = 24f; // 720p 下仍可辨識，跟著視窗高度縮放。

        private string Goal()
        {
            switch (Leg)
            {
                case FactoryLeg.ToVillage when !World.LidOpen: return "撿起地上的木扣，裝到扣座上，打開盒蓋";
                case FactoryLeg.ToVillage: return "走出玩具盒，沿著淺色的路到聚落";
                case FactoryLeg.ToYard: return "穿過拱門，下到零件堆場";
                case FactoryLeg.ToLine: return "找到輸送帶，往上走";
                case FactoryLeg.ToTreasure: return "沿著輸送帶走到盡頭拿小夜燈";
                case FactoryLeg.ToHome: return "從平台西邊跳到軟墊，帶燈回家";
                default: return $"走完一圈了！{Mathf.FloorToInt(Clock / 60f)} 分 {Mathf.FloorToInt(Clock % 60f)} 秒，回到上個位置 {Returns} 次";
            }
        }

        /// <summary>現在按得到的互動鍵。做成手機版時，每一項就是一顆情境按鈕。</summary>
        public IReadOnlyList<KeyHint> Hints()
        {
            hints.Clear();
            if (Hands.Aiming)
            {
                hints.Add(new KeyHint("左鍵", "丟出"));
                hints.Add(new KeyHint("放開右鍵", "取消"));
            }
            else if (Hands.Load != null) hints.Add(new KeyHint("E", "放下"));
            else if (Hands.Small != null)
            {
                hints.Add(new KeyHint("E", Hands.Socket != null ? "裝上" : "放下"));
                hints.Add(new KeyHint("F", Hands.TossTarget != null ? $"丟向{Hands.TossTarget.Title}" : "往前丟"));
                if (Hands.TossChoices > 1) hints.Add(new KeyHint("Q", $"換丟的目標 {Hands.TossNumber}/{Hands.TossChoices}"));
            }
            else if (Hands.Target != null)
            {
                hints.Add(new KeyHint("E", GrabWords()));
                if (Hands.Choices > 1) hints.Add(new KeyHint("Q", "換抓的東西"));
            }
            return hints;
        }

        private string GrabWords() => Hands.Target.Weight == ItemWeight.Large ? "搬起" : "拿起";

        private void OnGUI() => DrawHud(Screen.width, Screen.height);

        private void DrawHud(float screenWide, float screenHigh)
        {
            if (goalStyle == null)
            {
                objectKey = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, padding = new RectOffset()
                };
                objectKey.normal.textColor = new Color(.15f, .12f, .1f);
                actionStyle = new GUIStyle(objectKey) { fontSize = 15, alignment = TextAnchor.MiddleLeft };
                goalStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                noteStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                wordStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
                keyStyle = new GUIStyle(wordStyle) { fontSize = 16, alignment = TextAnchor.MiddleCenter };
            }
            float scale = screenHigh / DesignHeight, wide = screenWide / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Write(new Rect(20f, 14f, wide - 40f, 34f), Goal(), goalStyle);
            string side = HasSideTreasure ? "支路小寶物：拿到了" : "支路小寶物：還沒拿（堆場南邊，可以不拿）";
            Write(new Rect(20f, 46f, wide - 40f, 26f), side, noteStyle);

            Hints();
            // 物件在鏡頭外時保留下方提示。畫面上只顯示一次 E。
            if (ShowTags(wide) && hints.Count > 0 && hints[0].Key == "E") hints.RemoveAt(0);
            if (Hands.Aiming)
                Write(new Rect(Hands.Crosshair.x * wide - 20f, (1f - Hands.Crosshair.y) * DesignHeight - 20f, 40f, 40f), "＋", keyStyle);
            if (Toast != "") Row(wide * 0.5f, DesignHeight - 188f, new[] { new KeyHint("", Toast) }, ToastIsRefusal ? RefusalPanel : CheerPanel);
            Row(wide * 0.5f, DesignHeight - 140f, hints, Panel);

            Fill(new Rect(10f, DesignHeight - 88f, Mathf.Min(wide - 20f, 860f), 82f), Panel);
            const string keys = "WASD 走　Shift 加速　空白鍵 跳　方向鍵 看四周　C 鏡頭回正　F 丟　Q 換目標　R 回安全點";
            Write(new Rect(20f, DesignHeight - 82f, wide - 40f, 26f), keys, noteStyle);
            string mouse = looking ? "滑鼠轉鏡頭，按住右鍵瞄準＋左鍵丟，Esc 放開滑鼠" : "點一下畫面可以改用滑鼠轉鏡頭";
            Write(new Rect(20f, DesignHeight - 58f, wide - 40f, 26f), $"滑鼠（不用也能玩）：{mouse}", noteStyle);
            Write(new Rect(20f, DesignHeight - 34f, wide - 40f, 26f), "藍＝可以抓　黃＝寶物　棕＝挖掘點　紅＝敵人或靶子　綠＝安全落點　深灰＝輸送帶", noteStyle);
        }

        // 按鍵直接標在會被影響的東西旁邊，不用一直低頭看畫面下方
        private bool ShowTags(float wide)
        {
            if (Hands.Aiming || Hands.Load != null) return false;
            if (Hands.Small == null)
                return Hands.Target != null && ObjectKey(wide, targetMark.position, GrabWords());
            if (Hands.Socket != null) return ObjectKey(wide, Hands.Socket.AimAt + Vector3.up * .5f, "裝上");
            if (Hands.TossTarget != null) Tag(wide, targetMark.position, "F", "丟這裡");
            return false;
        }

        private bool ObjectKey(float wide, Vector3 at, string verb)
        {
            Vector3 point = Eye.WorldToViewportPoint(at);
            if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1) return false;
            float x = Mathf.Clamp(point.x * wide - KeySize / 2, 4, wide - KeySize - 48);
            float y = Mathf.Clamp((1 - point.y) * DesignHeight - KeySize / 2, 76, DesignHeight - 172);
            var key = new Rect(x, y, KeySize, KeySize);
            GUI.DrawTexture(new Rect(x, y + 2, KeySize, KeySize), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, new Color(0, 0, 0, .48f), 0, 4);
            GUI.DrawTexture(key, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, new Color(.95f, .93f, .88f), 0, 4);
            GUI.Label(key, "E", objectKey);
            Write(new Rect(x + KeySize + 5, y, 40, KeySize), verb, actionStyle);
            return true;
        }

        private void Tag(float wide, Vector3 at, string key, string words)
        {
            var seen = Eye.WorldToViewportPoint(at);
            if (seen.z <= 0f) return;
            Row(Mathf.Clamp(seen.x, 0.08f, 0.92f) * wide, Mathf.Clamp((1f - seen.y) * DesignHeight - RowHeight - 16f, 80f, DesignHeight - 240f),
                new[] { new KeyHint(key, words) }, Panel);
        }

        private void Row(float middle, float top, IReadOnlyList<KeyHint> parts, Color panel)
        {
            if (parts.Count == 0) return;
            float length = BoxPad * 2f + HintGap * (parts.Count - 1);
            foreach (var part in parts) length += CapWidth(part.Key) + WordWidth(part.Words);
            float x = middle - length * 0.5f;
            Fill(new Rect(x, top, length, RowHeight + 8f), panel);
            x += BoxPad;
            foreach (var part in parts)
            {
                float cap = CapWidth(part.Key), words = WordWidth(part.Words);
                if (part.Key != "")
                {
                    var box = new Rect(x, top + 6f, cap - WordGap, RowHeight - 4f);
                    Fill(box, Cap);
                    keyStyle.normal.textColor = Color.black;
                    GUI.Label(box, part.Key, keyStyle);
                }
                Write(new Rect(x + cap, top + 4f, words + 2f, RowHeight), part.Words, wordStyle);
                x += cap + words + HintGap;
            }
        }

        private float WordWidth(string words) => wordStyle.CalcSize(new GUIContent(words)).x;

        private float CapWidth(string key) => key == "" ? 0f : Mathf.Max(26f, keyStyle.CalcSize(new GUIContent(key)).x + KeyPad) + WordGap;

        private static void Fill(Rect place, Color colour)
        {
            var old = GUI.color;
            GUI.color = colour;
            GUI.DrawTexture(place, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void Write(Rect place, string text, GUIStyle style)
        {
            style.normal.textColor = new Color(0f, 0f, 0f, 0.75f);
            GUI.Label(new Rect(place.x + 1.5f, place.y + 1.5f, place.width, place.height), text, style);
            style.normal.textColor = Color.white;
            GUI.Label(place, text, style);
        }
    }
}
