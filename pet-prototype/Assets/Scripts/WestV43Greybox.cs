using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.3 灰盒副本（Assets/Scenes/WestV43Greybox.unity）的開關：疊在 V4.2 上，所以兩個旗標一起開、一起關。
    /// 正式場景和 V4.2 副本都不受影響。跟 WestV42Greybox 一樣：自己蓋高原、從工坊隧道出口開始。
    /// </summary>
    public sealed class WestV43Greybox : MonoBehaviour
    {
        // OnEnable 比場景裡其他元件的 Start 早，PaintedWorld 和 PetGame 蓋地形時就已經是 V4.3 的地形
        [SerializeField] private bool naturalRelief;
        private void OnEnable() { PetRedEarth.WestV44 = naturalRelief; PetRedEarth.WestV42 = true; PetRedEarth.WestV43 = true; }
        // 切場景、重開、停止播放都會走到這裡，回到正式版（地形快取和測試都看這兩個旗標）
        private void OnDisable() { PetRedEarth.WestV44 = false; PetRedEarth.WestV43 = false; PetRedEarth.WestV42 = false; }

        private void Start()
        {
            if (FindObjectOfType<PetGame>() != null) return;
            var oldGround = GameObject.Find("Ground");
            if (oldGround != null) oldGround.SetActive(false);
            PetGame.CreateRedEarth(true);
        }
    }
}
