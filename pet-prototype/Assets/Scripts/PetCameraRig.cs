using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 固定俯視鏡頭（使用者 2026-12-09：固定視角）：從南邊斜上方看，不會轉；WASD＝畫面的上下左右。
    /// 滑鼠空出來點目標。滾輪拉遠近。
    /// </summary>
    public sealed class PetCameraRig
    {
        // 使用者 2026-12-09：55° 太垂直、看到太多 → 壓低、拉近。
        public const float DefaultPitch = 40f;
        public const float DefaultDistance = 11f, MinDistance = 7f, MaxDistance = 16f;
        public const float FollowSharpness = 8f, LookHeight = 0.9f;

        public Camera Camera;
        public Transform Target;
        public float Yaw, Pitch = DefaultPitch, Distance = DefaultDistance;
        private Vector3 focus;
        private bool snapped;

        /// <summary>鏡頭水平朝向（畫面的「上」）。</summary>
        public Quaternion YawRotation => Quaternion.Euler(0f, Yaw, 0f);

        public void ApplyInput(Vector2 look, float zoom)
        {
            Distance = Mathf.Clamp(Distance - zoom, MinDistance, MaxDistance);
        }

        public void Follow(float dt)
        {
            if (Camera == null || Target == null) return;
            var want = Target.position + Vector3.up * LookHeight;
            focus = snapped ? Vector3.Lerp(focus, want, 1f - Mathf.Exp(-FollowSharpness * dt)) : want;
            snapped = true;
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Camera.transform.SetPositionAndRotation(focus + rot * Vector3.back * Distance, rot);
        }

        public void Snap() { snapped = false; }
    }
}
