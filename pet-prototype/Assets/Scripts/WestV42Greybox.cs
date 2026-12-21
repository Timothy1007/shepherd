using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.2 灰盒場景（Assets/Scenes/WestV42Greybox.unity）的開關。正式場景沒有這個元件，地形和壁畫都是原版。
    /// 跟 PetGame.Boot 一樣自己蓋遊戲（Boot 只認 PetPrototype 這個場景名），但直接從工坊隧道出口開始，省掉工坊那一段。
    /// </summary>
    public sealed class WestV42Greybox : MonoBehaviour
    {
        // OnEnable 比所有元件的 Start 早，PaintedWorld 和 PetGame 蓋地形時就已經是灰盒地形。
        private void OnEnable() => PetRedEarth.WestV42 = true;
        // 一定要關回來：旗標是靜態的，不關的話換回正式場景（或跑測試）會拿到灰盒地形。
        private void OnDisable() => PetRedEarth.WestV42 = false;

        private void Start()
        {
            if (FindObjectOfType<PetGame>() != null) return;
            var oldGround = GameObject.Find("Ground");
            if (oldGround != null) oldGround.SetActive(false);
            PetGame.CreateRedEarth(true);
        }
    }
}
