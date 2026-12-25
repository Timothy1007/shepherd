using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 半自動跟鏡和 C 回正（TOY_CAMERA_INPUT.md），只有灰盒用；鏡頭本身還是 PetThirdPersonCamera。
    /// 不會繞圈的原因：按鍵的「前方」在按下那一刻就記住，鏡頭之後怎麼轉都不影響正在走的方向，換按鍵才重新對齊畫面。
    /// </summary>
    public sealed class FactoryFollow
    {
        public const float StartAngle = 25f;             // 走的方向和畫面差這麼多才開始跟
        public const float BackAngle = 120f;             // 差更多就是往鏡頭方向退，不強轉，要轉按 C
        public const float TurnSpeed = 80f;              // 度／秒
        public const float ManualWait = 1.2f;            // 自己轉過鏡頭後，放手多久才再跟
        private const float SteadyTime = 0.35f;          // 同一方向走這麼久才算轉彎，短暫橫移不算
        private const float FollowSmooth = 0.25f, StopSmooth = 0.12f, DoneAngle = 1f;
        private const float LeastSpeed = 0.8f;           // 頂著牆沒有真的在走就不跟
        private const float RecentreSmooth = 0.16f, RecentreSpeed = 300f, RecentreDone = 0.5f;
        private const float LookNoise = 0.02f;           // 手掌碰到觸控板的小抖動不算手動（度）
        private const float LookTurn = 110f, LookTilt = 55f, LookEase = 9f;   // 方向鍵看四周：度／秒，起步和放開都緩一下
        private const float SameKeys = 15f;              // 鍵盤一次差 45 度，這以內都當作沒換方向

        /// <summary>現在按 W 會走的方向（世界座標，度）。</summary>
        public float MoveYaw { get; private set; }
        public bool Following { get; private set; }
        public bool Recentring { get; private set; }

        private Vector2 keys, lookSpeed;
        private float sinceLook, steady, side, turnVelocity, pitchVelocity, recentreYaw;

        public void Reset(float yaw)
        {
            MoveYaw = yaw;
            Following = Recentring = false;
            keys = lookSpeed = Vector2.zero;
            sinceLook = ManualWait;
            steady = turnVelocity = pitchVelocity = 0f;
        }

        /// <summary>方向鍵看四周，回傳這一步轉幾度。跟滑鼠走同一條路，所以一樣優先、一樣會等 1.2 秒。</summary>
        public Vector2 KeyLook(Vector2 held, float dt)
        {
            lookSpeed = Vector2.Lerp(lookSpeed, held, 1f - Mathf.Exp(-LookEase * dt));
            if (held == Vector2.zero && lookSpeed.sqrMagnitude < 0.0004f) lookSpeed = Vector2.zero;
            return new Vector2(lookSpeed.x * LookTurn, lookSpeed.y * LookTilt) * dt;
        }

        /// <summary>走之前呼叫：決定這一步的「前方」是哪裡。</summary>
        public void ReadKeys(Vector2 move, Vector2 look, float viewYaw, bool aiming, float dt)
        {
            sinceLook += dt;
            if (look.sqrMagnitude > LookNoise * LookNoise)
            {
                sinceLook = 0f;
                Following = Recentring = false;
                turnVelocity = pitchVelocity = 0f;
                MoveYaw += look.x;   // 手動轉鏡頭時，走的方向跟著一起轉
            }
            bool changed = keys == Vector2.zero || move == Vector2.zero || Vector2.Angle(keys, move) > SameKeys;
            if (!changed && !aiming) return;
            // 按了 C 馬上往前走：照轉完之後的方向走，不要走成斜的
            // 鏡頭正在收住的話，用它停下來的角度，放開轉彎鍵後 W 才會剛好是畫面前方
            MoveYaw = Recentring ? recentreYaw : viewYaw + turnVelocity * StopSmooth;
            keys = move;
        }

        public void Recentre(float facingYaw)
        {
            Recentring = true;
            Following = false;
            recentreYaw = facingYaw;
            pitchVelocity = 0f;
        }

        /// <summary>走完之後呼叫。回傳鏡頭這一步要轉幾度（x 水平、y 往上看）。</summary>
        public Vector2 Turn(Vector3 velocity, float viewYaw, float viewPitch, float restPitch, bool aiming, float dt)
        {
            if (dt <= 0f) return Vector2.zero;
            if (Recentring)
            {
                float yaw = Mathf.SmoothDampAngle(viewYaw, recentreYaw, ref turnVelocity, RecentreSmooth, RecentreSpeed, dt);
                float pitch = Mathf.SmoothDamp(viewPitch, restPitch, ref pitchVelocity, RecentreSmooth, RecentreSpeed, dt);
                Recentring = Mathf.Abs(Mathf.DeltaAngle(yaw, recentreYaw)) > RecentreDone || Mathf.Abs(pitch - restPitch) > RecentreDone;
                if (!Recentring) turnVelocity = 0f;
                return new Vector2(Mathf.DeltaAngle(viewYaw, yaw), viewPitch - pitch);
            }

            velocity.y = 0f;
            bool walking = keys != Vector2.zero && velocity.magnitude > LeastSpeed && !aiming && sinceLook >= ManualWait;
            float walkYaw = walking ? Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg : viewYaw;
            float turn = Mathf.DeltaAngle(viewYaw, walkYaw), off = Mathf.Abs(turn);
            bool turning = walking && off < BackAngle && off > (Following ? DoneAngle : StartAngle);
            // 左右快速換向要重新算；只是微調方向、鬆開一下再按就不用，不然邊走邊修正的人永遠等不到鏡頭
            if (turning && side * turn < 0f) steady = 0f;
            if (turning) side = turn;
            steady = turning ? Mathf.Min(steady + dt, SteadyTime) : Mathf.Max(0f, steady - dt * 3f);
            Following = turning && steady >= SteadyTime;
            if (Following)
                return new Vector2(Mathf.DeltaAngle(viewYaw, Mathf.SmoothDampAngle(viewYaw, walkYaw, ref turnVelocity, FollowSmooth, TurnSpeed, dt)), 0f);
            // 停下來時慢慢收住，不要突然卡住
            turnVelocity *= Mathf.Exp(-dt / StopSmooth);
            return sinceLook < ManualWait || aiming ? Vector2.zero : new Vector2(turnVelocity * dt, 0f);
        }
    }
}
