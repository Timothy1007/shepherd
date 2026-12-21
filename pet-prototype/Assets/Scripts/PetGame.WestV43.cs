using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 西部 V4.3 灰盒的鏡頭（施工單 07）：轉過最後一個彎、進到廣場半徑 7 m，鏡頭用 1.8 秒從 45° 緩轉到 15°（正對轉過的壁畫），
    /// 廣場和所有池子共用這個角度；走出 9 m 才轉回來。進出範圍不一樣，在邊上來回走不會一直轉。
    /// </summary>
    public partial class PetGame
    {
        private const float V43OpenYaw = 45f, V43PlazaYaw = 15f, V43TurnSeconds = 1.8f;
        private float v43TurnWeight;
        private bool v43TurnWant, v43YawOwned;

        private void StepWestV43Camera(float dt)
        {
            if (!PetRedEarth.WestV43 || Rig == null || Player == null) return;
            var pp = Player.transform.position;
            float distance = PetMural.Dist(pp);
            if (distance <= PetMural.FlatR) v43TurnWant = true;
            else if (distance >= PetMural.ClearR) v43TurnWant = false;
            v43TurnWeight = Mathf.MoveTowards(v43TurnWeight, v43TurnWant ? 1f : 0f, dt / V43TurnSeconds);
            // 只在轉鏡的時候接手 Yaw；轉回 45° 以後放手，不跟河上的鏡頭搶。
            if (v43TurnWeight > 0f || v43YawOwned)
            {
                Rig.Yaw = Mathf.Lerp(V43OpenYaw, V43PlazaYaw, Mathf.SmoothStep(0f, 1f, v43TurnWeight));
                v43YawOwned = v43TurnWeight > 0f;
            }
        }
    }
}
