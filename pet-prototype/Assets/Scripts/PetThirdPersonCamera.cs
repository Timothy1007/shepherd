using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 試玩用的背後跟隨鏡頭（交接單 WORKSHOP_THIRD_PERSON_TRIAL.md）。
    /// 使用者 2026-12-23：「還是會亂跑」→ 鏡頭和人物的距離固定，不因為牆或家具伸縮，也不自己轉向。
    /// 遠近只看人在哪個場所（窯裡、大廳、地窖…）；擋住視線的牆由 WorkshopScreens 收起來。
    /// </summary>
    public sealed class PetThirdPersonCamera
    {
        public const float Fov = 50f, Near = 0.05f;
        // 最低 4°：鏡頭一定比矮家具高，不會鑽進桌子裡
        public const float StartPitch = 18f, MinPitch = 4f, MaxPitch = 60f;
        public const float MinZoom = 0.7f, MaxZoom = 1.3f;
        // 各場所的距離（m）。窯裡和地窖牆洞後面只有小球會進去，拉近才看得清楚
        public const float HallArm = 3.1f, KilnArm = 2.55f, CellarArm = 2.7f, NookArm = 2.1f;
        private const float FootDrop = 0.2f;            // 腳底在畫面中心下方多少畫高（0.5 + 0.2 = 70%）
        private const float ArmSmooth = 0.7f;           // 換場所時慢慢拉遠拉近
        private const float SideSharpness = 25f, UpSmooth = 0.28f, StepIgnore = 0.05f;
        private const float JumpCut = 1.2f;             // 一幀移動超過這麼多＝換球或換房間，直接到位

        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = StartPitch;
        public float Zoom { get; private set; } = 1f;
        /// <summary>現在的距離（m），隧道鏡頭從這裡接過去。</summary>
        public float Arm { get; private set; } = HallArm;

        private Vector3 foot;
        private float floor, footVelocity, armVelocity;
        private bool snapped;

        /// <summary>回到球的正後方。</summary>
        public void Begin(float facingYaw)
        {
            Yaw = facingYaw;
            Pitch = StartPitch;
            footVelocity = armVelocity = 0f;
            snapped = false;
        }

        /// <param name="degrees">x＝水平、y＝垂直（正＝往上看）。</param>
        public void Look(Vector2 degrees, float zoom)
        {
            Zoom = Mathf.Clamp(Zoom - zoom, MinZoom, MaxZoom);
            Yaw += degrees.x;
            Pitch = Mathf.Clamp(Pitch - degrees.y, MinPitch, MaxPitch);
        }

        /// <param name="placeArm">這個場所的距離。</param>
        public void Place(Camera camera, Vector3 player, float placeArm, float dt)
        {
            float want = placeArm * Zoom;
            if (!snapped || (player - foot).sqrMagnitude > JumpCut * JumpCut)
            {
                foot = player;
                floor = player.y;
                Arm = want;
                armVelocity = footVelocity = 0f;
                snapped = true;
            }
            else
            {
                float side = 1f - Mathf.Exp(-SideSharpness * dt);
                if (Mathf.Abs(player.y - floor) > StepIgnore) floor = player.y;   // 地板的小起伏不帶著鏡頭上下
                foot = new Vector3(Mathf.Lerp(foot.x, player.x, side), Mathf.SmoothDamp(foot.y, floor, ref footVelocity, UpSmooth, Mathf.Infinity, dt), Mathf.Lerp(foot.z, player.z, side));
                Arm = Mathf.SmoothDamp(Arm, want, ref armVelocity, ArmSmooth, Mathf.Infinity, dt);
            }
            var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
            float raise = 2f * FootDrop * Arm * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            camera.fieldOfView = Fov;
            camera.nearClipPlane = Near;
            camera.transform.SetPositionAndRotation(foot + Vector3.up * raise + rotation * Vector3.back * Arm, rotation);
        }
    }
}
