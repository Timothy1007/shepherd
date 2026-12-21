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
        public bool FrameHighland;
        public float RiverView;
        public float RiverClimb;
        public float RiverReturn;
        private float wideFov, wideNear;
        private bool trackingRiver;
        private float boom=1f;
        private readonly RaycastHit[] sight=new RaycastHit[24];
        private Vector3 focus;
        public Vector3 HighlandOffset { get; private set; }

        // Ease toward the interior before hitting the rim. Leave more of the east vista visible.
        private Vector3 HighlandFocus(Vector3 target)
        {
            float h = Distance * Mathf.Tan(Camera.fieldOfView * Mathf.Deg2Rad * .5f);
            float w = h * Camera.aspect;
            float reach = Mathf.Min(w, h * 1.6f);
            float Push(float gap)
            {
                float t = Mathf.Clamp01(1f - gap / Mathf.Max(.1f, reach));
                return .36f * reach * t * t;
            }
            float x = Push(target.x + PetRedEarth.WestReach) - .58f * Push(PetRiver.EastRim(target.z) - target.x);
            float z = Push(target.z + PetRedEarth.SouthReachAt(target.x) - 2f) - Push((PetRedEarth.WestV42 ? PetRedEarth.V42NorthReach : PetRedEarth.HalfD + (Mathf.Abs(PetRiver.Lc(target).z)<8f ? PetRiver.Extension : 0f)) - 3f - target.z);
            return target + Vector3.ClampMagnitude(new Vector3(x, 0, z), Mathf.Min(w * .46f, h * .55f));
        }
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
            if (RiverView>0 && !trackingRiver)
            {
                wideFov=Camera.fieldOfView;
                wideNear=Camera.nearClipPlane;
                trackingRiver=true;
            }
            if (trackingRiver)
            {
                Camera.fieldOfView=Mathf.Lerp(wideFov,52f+13f*RiverClimb,RiverView);
                Camera.nearClipPlane=Mathf.Lerp(wideNear,.08f,RiverView);
                if(RiverView<=0) trackingRiver=false;
            }
            var bias = FrameHighland && !Anchor.HasValue
                ? (HighlandFocus(want)-want)*(1f-RiverView) : Vector3.zero;
            HighlandOffset = snapped ? Vector3.Lerp(HighlandOffset,bias,1f-Mathf.Exp(-FollowSharpness*dt)) : bias;
            want += bias;
            // Keep lateral controls consistent on the return. Look downstream without a half-turn.
            float ahead = Mathf.Lerp(Mathf.Lerp(1.32f,.45f,RiverClimb),-2.1f,RiverReturn);
            float lift = Mathf.Lerp(.16f + RiverClimb*1.55f, .1f, RiverReturn);
            want += RiverView * (YawRotation*Vector3.forward*ahead + Vector3.up*lift);
            if (Anchor.HasValue) want = Vector3.Lerp(Anchor.Value, want, AnchorPull);
            focus = snapped ? Vector3.Lerp(focus, want, 1f - Mathf.Exp(-FollowSharpness * dt)) : want;
            snapped = true;
            var rot = Quaternion.Euler(Pitch, Yaw, 0f);
            float range=Mathf.Lerp(Distance,Mathf.Lerp(8.1f,10.65f,RiverClimb),RiverView);
            float available=1;
            if(RiverView>.94f)
            {
                var axis=rot*Vector3.back;
                int hits=Physics.SphereCastNonAlloc(focus,.20f,axis,sight,range,~(1<<PetTrio.SelfLayer),QueryTriggerInteraction.Ignore);
                for(int i=0;i<hits;i++)
                {
                    var hit=sight[i];
                    if(hit.distance<.1f || hit.collider.transform.IsChildOf(Target) || hit.collider.name!="Ground") continue;
                    available=Mathf.Min(available,Mathf.Max(.52f,(hit.distance-.13f)/range));
                }
            }
            boom=available<boom?available:Mathf.MoveTowards(boom,available,dt*1.5f);
            Camera.transform.SetPositionAndRotation(focus + rot * Vector3.back * (range*boom), rot);
        }

        public void Snap() { snapped = false; }
    }
}
