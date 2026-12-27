using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>吊台只走一條固定路線：左下 → 垂直升高 → 水平向右靠站，反方向也一樣。</summary>
    public sealed class SideHoist
    {
        public const float HalfWidth = 1.5f;
        public static readonly Vector2 Bottom = new Vector2(-3f, 3.3f), Top = new Vector2(2f, 7.18f);
        private const float Rise = 2.8f, Turn = 0.25f, Slide = 3.2f;   // 秒。轉彎前停一下，看得出要改方向
        private const float EmptyRate = 1.6f;                          // 空台叫回來時走快一點，不讓玩家乾等
        private float time, way;

        /// <summary>台面中心（X, 台面高度）。</summary>
        public Vector2 At => Along(time);
        public bool Moving => way != 0f;
        public bool AtBottom => !Moving && time <= 0f;
        public bool AtTop => !Moving && time > 0f;

        public void Go() { if (!Moving) way = time > 0f ? -1f : 1f; }

        public void Reset() { time = way = 0f; }

        /// <returns>這一步移動了多少，乘客照這個量跟著走。</returns>
        public Vector2 Step(float dt, bool carrying)
        {
            if (!Moving) return Vector2.zero;
            const float end = Rise + Turn + Slide;
            var from = At;
            time = Mathf.Clamp(time + way * dt * (carrying ? 1f : EmptyRate), 0f, end);
            if (time <= 0f || time >= end) way = 0f;
            return At - from;
        }

        private static Vector2 Along(float t) => new Vector2(
            Mathf.SmoothStep(Bottom.x, Top.x, (t - Rise - Turn) / Slide), Mathf.SmoothStep(Bottom.y, Top.y, t / Rise));
    }
}