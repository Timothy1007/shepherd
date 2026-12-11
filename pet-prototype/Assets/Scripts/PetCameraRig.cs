using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 固定俯視鏡頭（使用者 2026-12-09：固定視角）：不會轉；WASD＝畫面的上下左右。滑鼠空出來點目標。滾輪拉遠近。
    /// 小區域（使用者 2026-12-10，參考《垂釣手記》）：斜 45 度、從高處用窄鏡頭往下看，像在看一個小模型；
    /// 拉得比較遠、一眼看得到整塊區域，滾輪可以拉近。
    /// </summary>
    public sealed class PetCameraRig
    {
        // 使用者 2026-12-09：55° 太垂直、看到太多 → 壓低、拉近。
        public const float DefaultPitch = 40f;
        public const float DefaultDistance = 11f;
        public const float FollowSharpness = 8f, LookHeight = 0.9f;

        public Camera Camera;
        public Transform Target;
        public float Yaw, Pitch = DefaultPitch, Distance = DefaultDistance;
        public float MinDistance = 7f, MaxDistance = 16f;
        /// <summary>箱庭鏡頭：畫面固定看著這個點（整塊小景），只稍微跟著主角（AnchorPull＝跟多少）。</summary>
        public Vector3? Anchor;
        public float AnchorPull = 0.3f;
        private Vector3 focus;
        private bool snapped;

        /// <summary>小區域的「模型」鏡頭：斜 45 度、窄視角、遠距離。</summary>
        public void UseDioramaView()
        {
            Yaw = 45f; Pitch = 48f;
            if (Camera != null) { Camera.fieldOfView = 28f; Camera.farClipPlane = 250f; Camera.nearClipPlane = 1f; }
            Distance = 34f; MinDistance = 18f; MaxDistance = 50f;
        }

        /// <summary>鏡頭水平朝向（畫面的「上」）。</summary>
        public Quaternion YawRotation => Quaternion.Euler(0f, Yaw, 0f);

        public void ApplyInput(Vector2 look, float zoom)
        {
            // 遠距離時滾一格拉比較多，近的時候比較細。
            Distance = Mathf.Clamp(Distance - zoom * Mathf.Max(1f, Distance / 11f), MinDistance, MaxDistance);
        }

        public void Follow(float dt)
        {
            if (Camera == null || Target == null) return;
            var want = Target.position + Vector3.up * LookHeight;
            if (Anchor.HasValue) want = Vector3.Lerp(Anchor.Value, want, AnchorPull);
            focus = snapped ? Vector3.Lerp(focus, want, 1f - Mathf.Exp(-FollowSharpness * dt)) : want;
            snapped = true;
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            Camera.transform.SetPositionAndRotation(focus + rot * Vector3.back * Distance, rot);
        }

        public void Snap() { snapped = false; }
    }
}
