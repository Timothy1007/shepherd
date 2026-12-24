using UnityEngine;

namespace PetProto.ToyFactory
{
    // 灰盒 Awake 已建立定位點。僅接上外觀，讓原有移動與靈手互動保持獨立。
    public sealed partial class ToyFactoryGame
    {
        void Start()
        {
            if (Player && Player.Visual) PinkGhost.Attach(Player, Hands);
        }
    }

    public sealed class PinkGhost : MonoBehaviour
    {
        const float Stride = 1.48f; // 同側兩次踏地的距離，單位公尺。
        const float DragDistance = .13f;
        const float FloorOffset = .017f; // 控制器的 skinWidth 會讓腳底略高於地面。
        static readonly string[] Joints = { "0L", "1L", "2L", "0R", "1R", "2R", "Head", "Ear.L", "Ear.R" };
        readonly Transform[] bones = new Transform[Joints.Length];
        readonly Quaternion[] rest = new Quaternion[Joints.Length];
        FactoryPlayer player;
        FactoryHands hands;
        Transform leftLook, rightLook;
        Material fabric;
        Vector3 previous, trail, trailVelocity;
        float time, phase, speed, yaw, lean, airborne, squash;
        static readonly int Blink = Shader.PropertyToID("_Blink");
        static readonly int FloorY = Shader.PropertyToID("_FloorY");
        static readonly int Contact = Shader.PropertyToID("_Contact");
        static readonly int Trail = Shader.PropertyToID("_Trail");

        public static void Attach(FactoryPlayer owner, FactoryHands hands = null)
        {
            var prefab = Resources.Load<GameObject>("Cozy/PinkGhost");
            var shader = Resources.Load<Shader>("Cozy/PinkPlush");
            if (!prefab || !shader || owner.Visual.GetComponentInChildren<PinkGhost>()) return;
            foreach (var part in owner.Visual.GetComponentsInChildren<Renderer>()) part.enabled = false;
            var model = Instantiate(prefab, owner.Visual, false);
            var animator = model.GetComponent<Animator>();
            if (animator) animator.enabled = false;
            var motion = model.AddComponent<PinkGhost>();
            motion.player = owner;
            motion.hands = hands;
            if (hands != null)
            {
                motion.leftLook = hands.Left.Anchor.Find("Look");
                motion.rightLook = hands.Right.Anchor.Find("Look");
            }
            motion.previous = owner.transform.position;
            motion.yaw = owner.transform.eulerAngles.y;
            motion.fabric = new Material(shader);
            motion.fabric.SetFloat("_Ghost", 1);
            foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skin.sharedMaterial = motion.fabric;
                skin.updateWhenOffscreen = true;
            }
            foreach (var joint in model.GetComponentsInChildren<Transform>())
            {
                int i = System.Array.IndexOf(Joints, joint.name);
                if (i < 0) continue;
                motion.bones[i] = joint;
                motion.rest[i] = joint.localRotation;
            }
            motion.LateUpdate();
        }

        void LateUpdate()
        {
            // 空手時藏在袖中，只切換灰盒外觀，不動互動定位點。
            if (hands != null)
            {
                ShowHand(leftLook, hands.Left);
                ShowHand(rightLook, hands.Right);
            }
            if (!player || !fabric) return;
            float dt = Mathf.Max(Time.deltaTime, .0001f);
            var root = player.transform;
            Vector3 delta = root.position - previous;
            previous = root.position;
            float turn = Mathf.DeltaAngle(yaw, root.eulerAngles.y);
            yaw = root.eulerAngles.y;
            if (delta.sqrMagnitude > .36f)
            {
                delta = trail = trailVelocity = Vector3.zero;
                speed = lean = squash = airborne = turn = 0;
            }
            time += dt;
            float vertical = delta.y / dt;
            delta.y = 0;
            float pace = Mathf.Clamp01(delta.magnitude / (dt * FactoryPlayer.RunSpeed));
            speed = Mathf.MoveTowards(speed, pace, dt * 6);
            lean = Mathf.Lerp(lean, Mathf.Clamp(turn / dt / 540, -1, 1), 1 - Mathf.Exp(-9 * dt));
            if (player.Grounded)
            {
                phase = Mathf.Repeat(phase + delta.magnitude * 2 * Mathf.PI / Stride, 2 * Mathf.PI);
                if (airborne > .1f) squash = Mathf.Min(.17f, airborne * .45f);
                airborne = 0;
            }
            else airborne += dt;
            float flight = Mathf.SmoothStep(0, 1, airborne / .11f);
            float stride = Mathf.Sin(phase) * speed * (1 - flight);
            float hop = Mathf.Abs(stride);
            float breath = .024f * Mathf.Sin(time * 2.7f);
            float stretch = breath + speed * (.095f * Mathf.Abs(Mathf.Sin(phase)) - .059f) * (1-flight)
                + .075f * flight - squash;
            squash *= Mathf.Exp(-12 * dt);
            transform.localScale = new Vector3(1 - stretch*.62f, 1 + stretch, 1 - stretch*.5f) * FactoryPlayer.Height;
            transform.localPosition = new Vector3(-.027f * stride, .044f * hop - FloorOffset, 0);
            transform.localRotation = Quaternion.Euler(5 * speed + 3 * flight, -5 * lean, 4.3f * stride - 3 * lean);

            // 袖口留在世界座標，轉彎時等身體轉過去才跟上。
            Vector3 target = -delta.normalized * (DragDistance * pace);
            trail = Vector3.SmoothDamp(trail, target, ref trailVelocity, .145f, 2, dt);
            fabric.SetVector(Trail, trail);
            fabric.SetFloat(FloorY, root.position.y - FloorOffset);
            fabric.SetFloat(Contact, 1 - flight);
            float blink = Mathf.Repeat(time + .5f, 3.33f);
            fabric.SetFloat(Blink, 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(blink - 1.9f) / .093f));

            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                Quaternion swing;
                if (i < 6)
                {
                    float side = i < 3 ? 1 : -1;
                    float lag = (i % 3) * .48f;
                    float wave = side * speed * Mathf.Cos(phase - lag);
                    swing = Rotate(i, root.right, 3 * wave + side * 3 * lean + flight * vertical * .8f)
                          * Rotate(i, root.forward, side * (2 * hop + flight * 6));
                }
                else if (i == 6)
                {
                    // 頭部抵消大部分踏步側傾，讓耳尖在跑動時仍接近水平。
                    float tilt = .55f * Mathf.Sin(time * 1.9f) - 3.8f * stride;
                    swing = Rotate(i, root.right, -6 - 5 * speed + 2 * Mathf.Cos(time * 2.7f))
                          * Rotate(i, root.forward, tilt) * Rotate(i, root.up, 10 * lean);
                }
                else
                {
                    float bounce = speed * Mathf.Sin(2 * phase - .65f * (i - 6));
                    swing = Rotate(i, root.right, 12 * bounce + 4 * Mathf.Sin(time * 3 + i) - 52 * squash)
                          * Rotate(i, root.forward, 4 * stride);
                }
                bones[i].localRotation = swing * rest[i];
            }
        }

        void ShowHand(Transform look, SpiritHand hand)
        {
            bool visible = hands.Load != null || hand.Held != null || hand.Stretch > 0;
            if (look && look.gameObject.activeSelf != visible) look.gameObject.SetActive(visible);
        }

        Quaternion Rotate(int i, Vector3 axis, float degrees) =>
            Quaternion.AngleAxis(degrees, bones[i].parent.InverseTransformDirection(axis));

        void OnDestroy()
        {
            if (fabric) Destroy(fabric);
        }
    }
}
