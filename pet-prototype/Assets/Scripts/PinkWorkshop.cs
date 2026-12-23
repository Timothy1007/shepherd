using UnityEngine;

namespace PetProto
{
    // 工坊造型試玩。球的解謎、光源、碰撞與分合仍由 PetTrio 管理。
    public sealed class PinkWorkshop : MonoBehaviour
    {
        const float StandingHeight = 0.78f;
        PetGame game;
        Transform model;
        Renderer[] clay;
        Material plush;
        Vector3 previous;
        float phase, motion, clock, previousYaw, drag, spring, springSpeed, landing;
        bool alternate;
        const float Stride = 1.26f; // 同側兩次踏地的距離，避免放慢移動後原地踏步。
        const float FullSpeed = 2.475f;
        readonly Transform[] bones = new Transform[9];
        readonly Quaternion[] rest = new Quaternion[9];
        static readonly string[] Names = { "0L", "1L", "2L", "0R", "1R", "2R", "Head", "Ear.L", "Ear.R" };

        public static void Attach(PetGame owner)
        {
            var asset = Resources.Load<GameObject>("Cozy/PinkWorkshop");
            var shader = Resources.Load<Shader>("Cozy/PinkPlush");
            if (!asset || !shader || owner.Trio == null) return;
            var skin = owner.Player.Body.gameObject.AddComponent<PinkWorkshop>();
            skin.game = owner;
            skin.clay = owner.Trio.Root.GetComponentsInChildren<Renderer>(true);
            skin.plush = new Material(shader);
            skin.BindModel(asset);
            skin.previousYaw = skin.transform.eulerAngles.y;
            skin.previous = skin.transform.position;
            skin.LateUpdate();
        }

        void BindModel(GameObject asset)
        {
            System.Array.Clear(bones, 0, bones.Length);
            model = Instantiate(asset, transform, false).transform;
            var animator = model.GetComponent<Animator>();
            if (animator) animator.enabled = false;
            foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.gameObject.layer = PetTrio.SelfLayer;
                renderer.updateWhenOffscreen = true;
                renderer.sharedMaterial = plush;
            }
            foreach (var part in model.GetComponentsInChildren<Transform>())
            {
                int index = System.Array.IndexOf(Names, part.name);
                if (index < 0) continue;
                bones[index] = part;
                rest[index] = part.localRotation;
            }
        }

        // 僅切換外觀，讓兩個模型共用同一段動作及相機。
        [ContextMenu("切換粉寶造型")]
        public void SwapModel()
        {
            if (!model) return;
            var asset = Resources.Load<GameObject>(alternate ? "Cozy/PinkWorkshop" : "Cozy/PinkCushion");
            if (!asset) return;
            alternate = !alternate;
            model.gameObject.SetActive(false);
            Destroy(model.gameObject);
            BindModel(asset);
        }

        void LateUpdate()
        {
            if (!game || !model) return;
            bool show = game.IsRuins && !game.RollingOut && game.Stage != PetGame.RuinStage.Leaving && !game.Trio.Busy;
            model.gameObject.SetActive(show);
            foreach (var part in clay)
                if (part) part.forceRenderingOff = show && part.transform.IsChildOf(game.Trio.Root);
            float dt = Time.deltaTime;
            var delta = transform.position - previous;
            previous = transform.position;
            float yaw = transform.eulerAngles.y;
            float turn = Mathf.DeltaAngle(previousYaw, yaw);
            previousYaw = yaw;
            if (!show || dt <= 0) return;
            float verticalSpeed = delta.y / dt;
            delta.y = 0;
            float distance = delta.magnitude;
            if (distance > .6f) distance = 0; // 傳送不計步。
            float speed = Mathf.Clamp01(distance / (dt * FullSpeed));
            clock += dt;
            phase = Mathf.Repeat(phase + distance * (2 * Mathf.PI / Stride), 2 * Mathf.PI);
            float last = motion;
            motion = Mathf.MoveTowards(motion, speed, dt * (speed > motion ? 5 : 7));
            drag = Mathf.Lerp(drag, Mathf.Clamp(turn / dt, -360, 360) / 360, 1 - Mathf.Exp(-9 * dt));
            // 急停後兩袖向前甩，再回到垂直位置。
            springSpeed += (last - motion) * 9;
            for (float remaining = Mathf.Min(dt, .1f); remaining > 0; remaining -= .01f)
            {
                float step = Mathf.Min(remaining, .01f);
                springSpeed -= (spring * 135 + springSpeed * 11) * step;
                spring += springSpeed * step;
            }
            float fall = Mathf.Clamp01(-verticalSpeed / 3);
            float lift = Mathf.Clamp(verticalSpeed / 4, -1, 1);
            float impact = Mathf.Max(0, landing - fall);
            landing = Mathf.MoveTowards(landing, fall, dt * 6);
            float sway = Mathf.Sin(phase) * motion;
            float bounce = Mathf.Abs(sway);
            float stretch = .016f * Mathf.Sin(clock * 2.8f) + .052f * motion * Mathf.Cos(2 * phase)
                + .07f * Mathf.Abs(lift) - .14f * impact - .06f * spring;
            model.localScale = new Vector3(1 - stretch * .55f, 1 + stretch, 1 - stretch * .45f) * StandingHeight;
            model.localPosition = new Vector3(-.028f * sway, .017f * bounce, 0);
            model.localRotation = Quaternion.Euler(4 * motion + 6 * spring, -8 * drag, 4 * sway - 3 * drag);
            plush.SetFloat("_Step", sway);
            float blink = Mathf.Repeat(clock + 1, 3.9f);
            plush.SetFloat("_Blink", 1 - Mathf.SmoothStep(0, 1, Mathf.Abs(blink - 2) / .095f));
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                Quaternion swing;
                if (i < 6)
                {
                    float side = i < 3 ? 1 : -1;
                    int joint = i % 3;
                    float pendulum = Mathf.Cos(phase - .61f * joint) * side;
                    float pitch = motion * (pendulum * (joint == 0 ? 20 : 9) + (joint == 0 ? 10 : 3))
                        - spring * (16 + 9 * joint) + drag * side * (8 + 3 * joint) + lift * 9;
                    swing = Rotate(i, transform.right, pitch) * Rotate(i, transform.forward, side * (-3 * bounce + lift * 7));
                }
                else if (i == 6)
                {
                    swing = Rotate(i, transform.right, (game.ThirdPerson ? 0 : -13) - 5 * motion + 5 * spring)
                        * Rotate(i, transform.forward, -2 * sway + 1.7f * Mathf.Sin(clock * 2))
                        * Rotate(i, transform.up, 12 * drag);
                }
                else
                {
                    float flap = motion * Mathf.Sin(2 * phase - .5f * (i - 7)) + spring;
                    swing = Rotate(i, transform.right, flap * 14 + 3 * Mathf.Sin(clock * 3 + i))
                        * Rotate(i, transform.forward, 5 * sway);
                }
                bones[i].localRotation = swing * rest[i];
            }
        }

        Quaternion Rotate(int index, Vector3 axis, float degrees) =>
            Quaternion.AngleAxis(degrees, bones[index].parent.InverseTransformDirection(axis));

        void OnDestroy()
        {
            if (plush) Destroy(plush);
        }
    }
}
