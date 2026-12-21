using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.2 灰盒的壁畫谷流程（使用者 2026-12-21）：壁畫廣場平地解謎 → 解完，斜坡前的褪色石階打開 →
    /// 爬到望台，看得到下面的峽谷、對岸高台的主村和遠處的瀑布 → 歌者提醒先回渡口造筏。望台下不去（掉進河會被送回岸上）。
    /// </summary>
    public partial class PetGame
    {
        private bool v42GateOpen, v42OverlookTold;
        private const float OverlookHintRadius = 3.5f;

        private void StepWestV42Canyon()
        {
            if (!PetRedEarth.WestV42 || mural == null) return;
            if (!v42GateOpen && mural.Solved)
            {
                v42GateOpen = true;
                PetRedEarth.OpenV42RampGate();
                if (PetRedEarth.WestV43) PetRedEarth.OpenV43Shortcut();   // 坡底往南穿過長崖回主路的捷徑
                Banner("壁畫的顏色流到旁邊的岩壁上，褪色的石階也回來了。右邊可以爬上去了。", 6f);
            }
            if (v42GateOpen && !v42OverlookTold && PetPhys.FlatDist(Player.transform.position,
                    new Vector3(PetRedEarth.V42Overlook.x, 0f, PetRedEarth.V42Overlook.y)) < OverlookHintRadius)
            {
                v42OverlookTold = true;
                // 提示用台詞和看到的景色帶出來：對岸高台上是主村，風要到瀑布那邊才吹得上去。
                Banner("♪「看見對岸的大燈了嗎？風要到瀑布那邊才吹得上去……先回渡口，撿木頭造一艘筏。」", 9f);
            }
        }
    }
}
