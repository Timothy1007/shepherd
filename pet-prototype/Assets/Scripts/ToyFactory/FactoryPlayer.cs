using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 灰盒的佔位主角。根節點在腳底、+Z 朝前，碰撞和移動都在根節點。
    /// 外觀只放在 Visual 底下，粉寶做好後整個換掉；HandLeft／HandRight 是靈手的定位點，由 FactoryHands 移動，
    /// 靈手模型換掉它們底下的 Look 就好。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FactoryPlayer : MonoBehaviour
    {
        public const float Height = 0.78f, Radius = 0.2f;
        public const float RunSpeed = 3.6f, SprintSpeed = 5.4f, JumpHeight = 0.95f, Gravity = 20f;
        private const float GroundGrip = 14f, AirGrip = 6f;      // 每秒追上目標速度的比例；空中比較難轉向
        private const float AirBrake = 40f;       // 空中把加速收回一般跑速（m/s²），衝刺跳才不會跳過牽引用的缺口
        private static readonly float AirTime = 2f * Mathf.Sqrt(2f * JumpHeight / Gravity);   // 平地跳一次在空中的時間
        private const float TurnRate = 720f;
        private const float LateJump = 0.1f, EarlyJump = 0.12f;  // 離開邊緣後、落地前還算數的時間（秒）
        private const float FallLimit = 18f;
        private const float Never = 1000f;   // 秒。從 0 開始算的話，一出生就會自己跳一下

        private CharacterController body;
        private Vector3 slide;
        private float airSpeed = RunSpeed;
        private float fall, sinceGround = Never, sinceJumpKey = Never;

        public Transform Visual { get; private set; }
        public Transform HandLeft { get; private set; }
        public Transform HandRight { get; private set; }
        public bool Grounded { get; private set; }
        /// <summary>這一步實際走的速度（m/s），撞到牆就會變慢。</summary>
        public Vector3 Velocity { get; private set; }
        public CharacterController Shape => body;
        /// <summary>雙手搬的大件。搬著的時候不能跳，也不能讓箱子穿牆。</summary>
        public FactoryItem Load { get; set; }
        public float LoadAhead { get; set; }
        /// <summary>最後一次站著的高度，鏡頭用它，跳躍時畫面才不會跟著上下跳。</summary>
        public float GroundLevel { get; private set; }

        public static FactoryPlayer Create(Transform parent, Vector3 at, FactoryBlocks blocks)
        {
            var root = new GameObject("Player");
            root.transform.SetParent(parent, false);
            root.transform.position = at;
            var player = root.AddComponent<FactoryPlayer>();
            player.body = root.GetComponent<CharacterController>();
            player.body.height = Height;
            player.body.radius = Radius;
            player.body.center = Vector3.up * Height * 0.5f;
            player.body.stepOffset = 0.25f;
            player.body.slopeLimit = 45f;
            player.body.skinWidth = 0.02f;
            player.body.minMoveDistance = 0f;
            player.BuildPlaceholder(blocks);
            player.GroundLevel = at.y;
            return player;
        }

        private void BuildPlaceholder(FactoryBlocks blocks)
        {
            Visual = Child("Visual", transform, Vector3.zero);
            HandLeft = Child("HandLeft", transform, new Vector3(-0.42f, 0.5f, -0.12f));
            HandRight = Child("HandRight", transform, new Vector3(0.42f, 0.5f, -0.12f));
            var pink = new Material(blocks.Of(BlockTone.Enemy)) { color = new Color(0.98f, 0.62f, 0.72f) };
            var white = new Material(pink) { color = new Color(0.97f, 0.96f, 0.93f) };
            var blue = new Material(pink) { color = new Color(0.45f, 0.72f, 1f) };
            foreach (var paint in new[] { pink, white, blue }) paint.SetTexture("_BaseMap", null);
            Part(Visual, PrimitiveType.Capsule, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.34f, 0.34f), pink);
            Part(Visual, PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0.12f), new Vector3(0.30f, 0.26f, 0.14f), white);   // 面具＝正面
            Part(Visual, PrimitiveType.Cube, new Vector3(-0.11f, 0.70f, 0f), new Vector3(0.08f, 0.15f, 0.07f), pink);
            Part(Visual, PrimitiveType.Cube, new Vector3(0.11f, 0.70f, 0f), new Vector3(0.08f, 0.15f, 0.07f), pink);
            foreach (var hand in new[] { HandLeft, HandRight })
                Part(Child("Look", hand, Vector3.zero), PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.2f, blue);
        }

        private static Transform Child(string name, Transform parent, Vector3 at)
        {
            var made = new GameObject(name).transform;
            made.SetParent(parent, false);
            made.localPosition = at;
            return made;
        }

        private static void Part(Transform parent, PrimitiveType shape, Vector3 at, Vector3 size, Material paint)
        {
            var made = GameObject.CreatePrimitive(shape);
            DestroyImmediate(made.GetComponent<Collider>());
            made.transform.SetParent(parent, false);
            made.transform.localPosition = at;
            made.transform.localScale = size;
            made.GetComponent<Renderer>().sharedMaterial = paint;
        }

        /// <param name="heading">世界座標的移動方向，長度 0–1。</param>
        /// <param name="speed">這一步的最高速度（m/s）：加速、搬箱子、瞄準各不相同。</param>
        /// <param name="faceYaw">瞄準時固定面向鏡頭方向；沒有就面向移動方向。</param>
        public void Step(float dt, Vector3 heading, bool jump, float speed = RunSpeed, float? faceYaw = null)
        {
            jump &= Load == null;
            sinceJumpKey = jump ? 0f : sinceJumpKey + dt;
            sinceGround = Grounded ? 0f : sinceGround + dt;
            if (Grounded) airSpeed = RunSpeed;
            else speed = Mathf.Min(speed, airSpeed);
            slide = Vector3.Lerp(slide, heading * speed, 1f - Mathf.Exp(-(Grounded ? GroundGrip : AirGrip) * dt));
            float over = Mathf.Max(0f, slide.magnitude - airSpeed);
            if (!Grounded && over > 0f) slide = Vector3.ClampMagnitude(slide, airSpeed + Mathf.Max(0f, over - AirBrake * dt));
            if (Grounded && fall < 0f) fall = -2f - over;   // 貼著地面，下坡才不會一直騰空；跑得快要壓得多一點
            if (sinceJumpKey <= EarlyJump && sinceGround <= LateJump)
            {
                fall = Mathf.Sqrt(2f * Gravity * JumpHeight);
                // 離開邊緣後才按跳還是算數，但已經滑出去的距離要扣回來，不然會比站在邊緣跳得更遠
                airSpeed = RunSpeed * (1f - sinceGround / AirTime);
                sinceJumpKey = sinceGround = Never;
            }
            fall = Mathf.Max(fall - Gravity * dt, -FallLimit);
            var from = transform.position;
            var hit = body.Move(Clear(slide * dt) + Vector3.up * fall * dt);
            if (dt > 0f) Velocity = (transform.position - from) / dt;
            Grounded = (hit & CollisionFlags.Below) != 0 && fall <= 0f && !OnSteep();
            if ((hit & CollisionFlags.Above) != 0 && fall > 0f) fall = 0f;
            if (Grounded) GroundLevel = transform.position.y;
            if (faceYaw == null && heading.sqrMagnitude <= 0.01f) return;
            var want = faceYaw != null ? Quaternion.Euler(0f, faceYaw.Value, 0f) : Quaternion.LookRotation(heading);
            var turned = Quaternion.RotateTowards(transform.rotation, want, TurnRate * Mathf.Min(1f, speed / RunSpeed) * dt);
            // 箱子轉過去會撞牆就先不轉；已經卡住的話讓它轉，才出得來
            if (Load == null || !LoadHits(turned) || LoadHits(transform.rotation)) transform.rotation = turned;
        }

        // 太陡的坡不算站穩：不然可以在上面一直連跳爬上去（例如還沒打開的盒蓋）
        private bool OnSteep()
        {
            var from = transform.position + Vector3.up * (Radius + 0.1f);
            int count = Physics.SphereCastNonAlloc(from, Radius * 0.95f, Vector3.down, hits, 0.25f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool steep = false;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].distance <= 0f || !Blocks(hits[i].collider)) continue;
                // 踩在邊角時球掃到的法線是斜的，往外側再往下照一次，拿到真正那一面的方向
                var outward = hits[i].point - transform.position;
                outward.y = 0f;
                var above = hits[i].point + outward.normalized * 0.02f + Vector3.up * 0.1f;
                var face = hits[i].collider.Raycast(new Ray(above, Vector3.down), out var straight, 0.2f) ? straight.normal : hits[i].normal;
                if (Vector3.Angle(face, Vector3.up) <= body.slopeLimit) return false;
                steep = true;
            }
            return steep;
        }

        // ── 搬著的箱子 ─────────────────────────────
        // 只檢查離地 0.45–0.95 m：矮欄杆和斜坡讓箱子抬過去，牆和其他箱子才擋
        private const float SweepLow = 0.45f, SweepHigh = 0.95f, SweepSkin = 0.03f;
        private readonly RaycastHit[] hits = new RaycastHit[12];
        private readonly Collider[] around = new Collider[12];

        /// <summary>會不會擋住身體或箱子。小東西會被撞開，不算。</summary>
        public bool Blocks(Collider other)
        {
            if (other == body || other.isTrigger) return false;
            var item = FactoryItem.Of(other);
            return item == null || (item != Load && item.Weight == ItemWeight.Large);
        }

        private Vector3 SweepCenter(Quaternion facing) =>
            transform.position + facing * Vector3.forward * LoadAhead + Vector3.up * (SweepLow + SweepHigh) * 0.5f;

        private Vector3 SweepHalf => new Vector3(Load.Size.x * 0.5f - SweepSkin, (SweepHigh - SweepLow) * 0.5f, Load.Size.z * 0.5f - SweepSkin);

        private bool LoadHits(Quaternion facing)
        {
            int count = Physics.OverlapBoxNonAlloc(SweepCenter(facing), SweepHalf, around, facing, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Blocks(around[i])) return true;
            return false;
        }

        // 箱子前面有牆就沿著牆滑
        private Vector3 Clear(Vector3 motion)
        {
            for (int pass = 0; pass < 2 && Load != null && motion.sqrMagnitude > 1e-8f; pass++)
            {
                int count = Physics.BoxCastNonAlloc(SweepCenter(transform.rotation), SweepHalf, motion.normalized, hits, transform.rotation,
                    motion.magnitude + SweepSkin * 2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int i = 0; i < count; i++)
                {
                    if (hits[i].distance <= 0f || !Blocks(hits[i].collider)) continue;
                    var face = new Vector3(hits[i].normal.x, 0f, hits[i].normal.z).normalized;
                    float into = Vector3.Dot(motion, face);
                    if (into >= 0f) continue;
                    motion -= face * into;
                    blocked = true;
                }
                if (!blocked) break;
                if (pass == 1) motion = Vector3.zero;   // 兩面牆夾住的角落
            }
            return motion;
        }

        /// <summary>箱子該在的水平位置；lift 是那裡的地面比腳底高多少。</summary>
        public Vector3 LoadPlace(Quaternion facing, out float lift)
        {
            var at = transform.position + facing * Vector3.forward * LoadAhead;
            var half = new Vector3(Load.Size.x * 0.5f - SweepSkin, 0.05f, Load.Size.z * 0.5f - SweepSkin);
            const float above = 0.8f, below = 0.6f;
            lift = -below;
            int count = Physics.BoxCastNonAlloc(at + Vector3.up * above, half, Vector3.down, hits, facing, above + below, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].distance > 0f && Blocks(hits[i].collider)) lift = Mathf.Max(lift, above - 0.05f - hits[i].distance);
            return at;
        }

        // Spring pads supply only vertical speed. Step still handles steering, gravity and contacts.
        public void SpringLaunch(float rise)
        {
            slide=Vector3.zero;
            fall=Mathf.Sqrt(2f*Gravity*rise);
            Grounded=false;
            airSpeed=RunSpeed;
            sinceGround=sinceJumpKey=Never;
        }

        // Eases the vertical speed towards rise while something carries the player. Call right before Step,
        // which takes one step of gravity off again.
        public void Lift(float rise, float grip, float dt)
        {
            fall = Mathf.MoveTowards(fall, rise, grip * dt) + Gravity * dt;
        }

        public void Teleport(Vector3 at, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            slide = Velocity = Vector3.zero;
            airSpeed = RunSpeed;
            fall = 0f;
            sinceGround = sinceJumpKey = Never;
            Grounded = false;
            GroundLevel = at.y;
        }
    }
}
