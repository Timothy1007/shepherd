using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 灰盒的佔位主角。根節點在腳底、+Z 朝前，碰撞和移動都在根節點。
    /// 外觀只放在 Visual 底下，粉寶做好後整個換掉；HandLeft／HandRight 是靈手的定位點，抓取判定之後掛這裡。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FactoryPlayer : MonoBehaviour
    {
        public const float Height = 0.78f, Radius = 0.2f;
        public const float RunSpeed = 3.6f, JumpHeight = 0.95f, Gravity = 20f;
        private const float GroundGrip = 14f, AirGrip = 6f;      // 每秒追上目標速度的比例；空中比較難轉向
        private const float TurnRate = 720f;
        private const float LateJump = 0.1f, EarlyJump = 0.12f;  // 離開邊緣後、落地前還算數的時間（秒）
        private const float FallLimit = 18f;
        private const float Never = 1000f;   // 秒。從 0 開始算的話，一出生就會自己跳一下

        private CharacterController body;
        private Vector3 slide;
        private float fall, sinceGround = Never, sinceJumpKey = Never;

        public Transform Visual { get; private set; }
        public Transform HandLeft { get; private set; }
        public Transform HandRight { get; private set; }
        public bool Grounded { get; private set; }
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
            Part(PrimitiveType.Capsule, new Vector3(0f, 0.34f, 0f), new Vector3(0.36f, 0.34f, 0.34f), pink);
            Part(PrimitiveType.Sphere, new Vector3(0f, 0.52f, 0.12f), new Vector3(0.30f, 0.26f, 0.14f), white);   // 面具＝正面
            Part(PrimitiveType.Cube, new Vector3(-0.11f, 0.70f, 0f), new Vector3(0.08f, 0.15f, 0.07f), pink);
            Part(PrimitiveType.Cube, new Vector3(0.11f, 0.70f, 0f), new Vector3(0.08f, 0.15f, 0.07f), pink);
            Part(PrimitiveType.Sphere, HandLeft.localPosition, Vector3.one * 0.2f, blue);
            Part(PrimitiveType.Sphere, HandRight.localPosition, Vector3.one * 0.2f, blue);
        }

        private static Transform Child(string name, Transform parent, Vector3 at)
        {
            var made = new GameObject(name).transform;
            made.SetParent(parent, false);
            made.localPosition = at;
            return made;
        }

        private void Part(PrimitiveType shape, Vector3 at, Vector3 size, Material paint)
        {
            var made = GameObject.CreatePrimitive(shape);
            DestroyImmediate(made.GetComponent<Collider>());
            made.transform.SetParent(Visual, false);
            made.transform.localPosition = at;
            made.transform.localScale = size;
            made.GetComponent<Renderer>().sharedMaterial = paint;
        }

        /// <param name="heading">世界座標的移動方向，長度 0–1。</param>
        public void Step(float dt, Vector3 heading, bool jump)
        {
            sinceJumpKey = jump ? 0f : sinceJumpKey + dt;
            sinceGround = Grounded ? 0f : sinceGround + dt;
            slide = Vector3.Lerp(slide, heading * RunSpeed, 1f - Mathf.Exp(-(Grounded ? GroundGrip : AirGrip) * dt));
            if (Grounded && fall < 0f) fall = -2f;   // 貼著地面，下坡才不會一直騰空
            if (sinceJumpKey <= EarlyJump && sinceGround <= LateJump)
            {
                fall = Mathf.Sqrt(2f * Gravity * JumpHeight);
                sinceJumpKey = sinceGround = Never;
            }
            fall = Mathf.Max(fall - Gravity * dt, -FallLimit);
            var hit = body.Move((slide + Vector3.up * fall) * dt);
            Grounded = (hit & CollisionFlags.Below) != 0 && fall <= 0f;
            if ((hit & CollisionFlags.Above) != 0 && fall > 0f) fall = 0f;
            if (Grounded) GroundLevel = transform.position.y;
            if (heading.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(heading), TurnRate * dt);
        }

        public void Teleport(Vector3 at, float yaw)
        {
            body.enabled = false;
            transform.SetPositionAndRotation(at, Quaternion.Euler(0f, yaw, 0f));
            body.enabled = true;
            slide = Vector3.zero;
            fall = 0f;
            sinceGround = sinceJumpKey = Never;
            Grounded = false;
            GroundLevel = at.y;
        }
    }
}
