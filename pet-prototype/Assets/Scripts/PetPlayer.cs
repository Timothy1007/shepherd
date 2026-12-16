using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 玩家：移動、閃避（短衝刺＋無敵）、被打、搬東西。自己的攻擊很弱：靠丟東西製造破綻，讓寵物去打。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PetPlayer : MonoBehaviour
    {
        public const float WalkSpeed = 5.5f, Accel = 45f, Decel = 60f;
        /// <summary>小空間走慢一點（使用者 2026-12-10：廢墟很小，不能太快）。1＝正常。</summary>
        public float SpeedScale = 1f;
        public const float DodgeSpeed = 13f, DodgeTime = 0.22f, DodgeCooldown = 0.55f;
        public const float Gravity = 25f, TurnRate = 14f;
        public const float MaxHealth = 100f, HurtGraceTime = 0.6f, KnockSpeed = 8f;

        public CharacterController Controller { get; private set; }
        public Vector3 Velocity => velocity;
        public bool Dodging => dodgeLeft > 0f;
        /// <summary>閃避中無敵。</summary>
        public bool Invulnerable => Dodging;
        public bool CanDodge => cooldown <= 0f && !Dodging;
        public int DodgeCount { get; private set; }

        public PetHealth Health { get; private set; } = new PetHealth(MaxHealth);
        public bool Dead => Health.Dead;
        /// <summary>剛被打後的短暫保護（秒），也拿來判斷「剛剛被打」。</summary>
        public float HurtGrace { get; private set; }
        public int Hits { get; private set; }
        /// <summary>頭上舉著的石頭／桶子。</summary>
        public PetProp Carrying;
        /// <summary>外觀（倒下時躺平、被打閃白）。</summary>
        public Transform Body;
        /// <summary>騎士模型＋動畫（沒有美術素材時是 null，用膠囊）。</summary>
        public PetKnight Visual;
        /// <summary>自己做的 Q 版主角（有的話優先用這個）。</summary>
        public PetCozyHero Cozy;
        public float DodgeLeft => dodgeLeft;
        /// <summary>正在開箱／救毛球（播互動動畫）。由 PetGame 每幀設定。</summary>
        public bool Interacting;
        private PetFlash flash;

        private Vector3 velocity, dodgeDir, knock;
        private float dodgeLeft, cooldown;

        public void Init()
        {
            Controller = GetComponent<CharacterController>();
            Controller.radius = 0.4f;
            Controller.height = 1.8f;
            Controller.center = new Vector3(0f, 0.9f, 0f);
            Controller.stepOffset = 0.35f;
            Controller.slopeLimit = 50f;
            Controller.skinWidth = 0.04f;
        }

        public bool TryHurt(float damage, Vector3 from)
        {
            if (Dead || Invulnerable || HurtGrace > 0f) return false;
            Health.Damage(damage);
            HurtGrace = HurtGraceTime;
            Hits++;
            var k = transform.position - from; k.y = 0f;
            knock = (k.sqrMagnitude > 1e-4f ? k.normalized : -transform.forward) * KnockSpeed;
            if (Dead && Carrying != null) { Carrying.Drop(transform.position); Carrying = null; }
            return true;
        }

        public void Heal(float amount) => Health.Heal(amount);

        // ───────── 普通攻擊（暫定形式，之後看主角設定再改）─────────
        public const float AttackDamage = 4f, AttackRange = 1.9f, AttackArc = 100f, AttackCooldown = 0.45f;
        public float AttackCd { get; private set; }
        public float SwingT { get; private set; }
        public int Swings { get; private set; }
        /// <summary>面向滑鼠指的地方（null＝面向移動方向）。</summary>
        public Vector3? FacePoint;
        /// <summary>轉身速度倍率（抓著重物時調慢）。</summary>
        public float TurnScale = 1f;

        /// <summary>開始一次揮擊（冷卻中回傳 false）；打到誰由 PetGame 判斷。</summary>
        public bool TrySwing()
        {
            if (Dead || Dodging || AttackCd > 0f || Carrying != null) return false;
            AttackCd = AttackCooldown;
            SwingT = 0.15f;
            Swings++;
            return true;
        }

        /// <param name="moveWorld">世界座標的移動方向（長度 0～1）。</param>
        public void Step(float dt, Vector3 moveWorld, bool dodgePressed)
        {
            AttackCd = Mathf.Max(0f, AttackCd - dt);
            SwingT = Mathf.Max(0f, SwingT - dt);
            if (Controller == null) Init();
            Health.Tick(dt);
            HurtGrace = Mathf.Max(0f, HurtGrace - dt);
            if (Dead) { moveWorld = Vector3.zero; dodgePressed = false; }
            moveWorld.y = 0f;
            if (moveWorld.sqrMagnitude > 1f) moveWorld.Normalize();
            cooldown = Mathf.Max(0f, cooldown - dt);

            if (dodgePressed && CanDodge)
            {
                dodgeDir = moveWorld.sqrMagnitude > 0.01f ? moveWorld.normalized : Flat(transform.forward);
                dodgeLeft = DodgeTime;
                cooldown = DodgeCooldown;
                DodgeCount++;
            }

            var flat = new Vector3(velocity.x, 0f, velocity.z);
            if (Dodging)
            {
                flat = dodgeDir * DodgeSpeed;
                dodgeLeft -= dt;
                // 閃避結束：保留一點走路速度，不會突然停住。
                if (!Dodging) flat = dodgeDir * Mathf.Min(WalkSpeed * SpeedScale, moveWorld.magnitude * WalkSpeed * SpeedScale);
            }
            else
            {
                var target = moveWorld * WalkSpeed * SpeedScale;
                float rate = target.sqrMagnitude > flat.sqrMagnitude ? Accel : Decel;
                flat = Vector3.MoveTowards(flat, target, rate * dt);
            }

            float vy = velocity.y;
            vy = Controller.isGrounded ? -2f : vy - Gravity * dt;
            velocity = new Vector3(flat.x, vy, flat.z);
            Controller.Move((velocity + knock) * dt);
            knock = Vector3.MoveTowards(knock, Vector3.zero, 30f * dt);

            // 面向：有滑鼠＝面向滑鼠；否則面向移動方向。閃避時面向閃避方向。
            var face = Dodging ? dodgeDir : flat;
            if (!Dodging && FacePoint.HasValue)
            {
                var toAim = FacePoint.Value - transform.position; toAim.y = 0f;
                if (toAim.sqrMagnitude > 0.04f) face = toAim;
            }
            if (!Dead && face.sqrMagnitude > 0.04f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Flat(face)), 1f - Mathf.Exp(-(FacePoint.HasValue ? 25f : TurnRate) * TurnScale * dt));

            if (Body != null)
            {
                if (flash == null) flash = new PetFlash(Body.gameObject);
                if (Cozy != null) Cozy.UpdateFrom(this, dt);
                else if (Visual != null) Visual.UpdateFrom(this, dt);
                else
                {
                    Body.localRotation = Dead ? Quaternion.Euler(-85f, 0f, 0f) : Quaternion.identity;
                    Body.localPosition = Dead ? new Vector3(0f, 0.4f, 0f) : Vector3.zero;
                }
                // 被打閃白；保護時間內半透明感（閃爍）。
                float blink = HurtGrace > 0f && Mathf.Repeat(HurtGrace * 12f, 1f) > 0.5f ? 0.35f : 0f;
                flash.Apply(Color.white, Mathf.Max(Health.Flash / 0.18f, blink) * (Dead ? 0f : 1f));
            }
        }

        public void Teleport(Vector3 pos, float yaw, Vector3 initialVelocity = default)
        {
            if (Controller == null) Init();
            Controller.enabled = false;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            Controller.enabled = true;
            velocity = initialVelocity;
            knock = Vector3.zero;
            dodgeLeft = 0f;
        }

        private static Vector3 Flat(Vector3 v) { v.y = 0f; return v.sqrMagnitude > 1e-6f ? v.normalized : Vector3.forward; }
    }
}
