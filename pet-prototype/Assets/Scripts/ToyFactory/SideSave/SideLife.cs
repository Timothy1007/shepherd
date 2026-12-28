using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>三格縫線。只管次數和無敵時間，不知道場景。</summary>
    public sealed class SideLife
    {
        public const int Full = 3;
        public const float SafeTime = 1.2f;   // 秒。走路約 4 m，夠離開碰到的東西，又不會長到能硬闖一整排

        private float safe;

        public int Stitches { get; private set; } = Full;
        public bool Empty => Stitches == 0;
        /// <summary>剛受傷或剛醒來，這段時間不會再扣。</summary>
        public bool Safe => safe > 0f;

        /// <returns>這一下有沒有扣到。</returns>
        public bool Hurt()
        {
            if (Safe || Empty) return false;
            Stitches--;
            safe = SafeTime;
            return true;
        }

        public void Step(float dt) => safe = Mathf.Max(0f, safe - dt);

        public void Refill()
        {
            Stitches = Full;
            safe = 0f;
        }

        /// <summary>在燈旁醒來：滿血，並給一小段無敵。</summary>
        public void Wake()
        {
            Refill();
            safe = SafeTime;
        }
    }
}