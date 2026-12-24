using UnityEngine;

namespace PetProto.ToyFactory
{
    // 試走用的簡單文字，不是正式介面。
    public sealed partial class ToyFactoryGame
    {
        private const float DesignHeight = 720f;   // 以 720 高排版，再照視窗高度放大
        private GUIStyle goalStyle, noteStyle, promptStyle;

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

        private void OnGUI()
        {
            if (goalStyle == null)
            {
                goalStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
                noteStyle = new GUIStyle(GUI.skin.label) { fontSize = 15 };
                promptStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }
            float scale = Screen.height / DesignHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            Write(new Rect(20f, 14f, 900f, 34f), Goal(), goalStyle);
            string side = HasSideTreasure ? "支路小寶物：拿到了" : "支路小寶物：還沒拿（堆場南邊，可以不拿）";
            Write(new Rect(20f, 46f, 900f, 26f), side, noteStyle);
            ShowPrompt(Screen.width / scale);
            string mouse = looking ? "滑鼠 轉鏡頭　Esc 放開滑鼠" : "點一下畫面，用滑鼠轉鏡頭";
            Write(new Rect(20f, DesignHeight - 58f, 1200f, 26f), $"WASD 走　空白鍵 跳　E 抓／放／裝　按住右鍵瞄準＋左鍵丟　Q 換目標　R 回到上個位置　{mouse}", noteStyle);
            Write(new Rect(20f, DesignHeight - 34f, 1200f, 26f), "藍＝可以抓　黃＝寶物　棕＝挖掘點　紅＝敵人或靶子　綠＝安全落點　深灰＝輸送帶", noteStyle);
        }

        // 一句話說清楚現在按 E 會怎樣。做成手機版時，這句就是那顆情境按鈕上的字
        private string Prompt()
        {
            if (Hands.Note != "") return Hands.Note;
            if (Hands.Aiming) return "左鍵 丟出　放開右鍵 取消";
            if (Hands.Socket != null) return $"E 裝到{Hands.Socket.Title}";
            if (Hands.Load != null) return $"E 放下{Hands.Load.Title}（搬著不能跳）";
            if (Hands.Small != null) return $"E 放下{Hands.Small.Title}　按住右鍵 瞄準";
            if (Hands.Target == null) return "";
            string verb = Hands.Target.Weight == ItemWeight.Large ? "雙手搬" : "抓";
            return $"E {verb}{Hands.Target.Title}" + (Hands.Choices > 1 ? "　Q 換一個" : "");
        }

        private void ShowPrompt(float wide)
        {
            if (Hands.Aiming)
                Write(new Rect(Hands.Crosshair.x * wide - 20f, (1f - Hands.Crosshair.y) * DesignHeight - 20f, 40f, 40f), "＋", promptStyle);
            Write(new Rect(0f, DesignHeight - 118f, wide, 34f), Prompt(), promptStyle);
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
