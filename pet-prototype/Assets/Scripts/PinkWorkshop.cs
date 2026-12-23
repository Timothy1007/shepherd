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
        float phase, motion, clock;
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
            skin.model = Instantiate(asset, skin.transform, false).transform;
            skin.model.name = "PinkWorkshop";
            var animator = skin.model.GetComponent<Animator>();
            if (animator) animator.enabled = false;
            skin.plush = new Material(shader);
            foreach (var renderer in skin.model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                renderer.gameObject.layer = PetTrio.SelfLayer;
                renderer.updateWhenOffscreen = true;
                renderer.sharedMaterial = skin.plush;
            }
            foreach (var part in skin.model.GetComponentsInChildren<Transform>())
            {
                int i = System.Array.IndexOf(Names, part.name);
                if (i < 0) continue;
                skin.bones[i] = part;
                skin.rest[i] = part.localRotation;
            }
            skin.previous = skin.transform.position;
            skin.LateUpdate();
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
            if (!show) return;
            delta.y = 0;
            clock += dt;
            motion = Mathf.MoveTowards(motion, Mathf.Clamp01(delta.magnitude / Mathf.Max(.001f, dt * 2)), dt * 8);
            phase += dt * motion * 10;
            float wave = Mathf.Sin(phase);
            float breath = .018f * Mathf.Sin(clock * 3) + .04f * motion * Mathf.Cos(phase * 2);
            model.localScale = new Vector3(1 - breath * .45f, 1 + breath, 1 - breath * .45f) * StandingHeight;
            model.localPosition = Vector3.up * (.038f * motion * Mathf.Abs(wave));
            model.localRotation = Quaternion.Euler(0, 0, 4 * motion * wave);
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                float angle = i < 6
                    ? (i < 3 ? 1 : -1) * motion * Mathf.Sin(phase - .55f * (i % 3)) * (i % 3 == 0 ? 18 : 9)
                    : Mathf.Sin(clock * 2 + i) * 2 + motion * wave * (i == 6 ? 4 : 9);
                Vector3 axis = bones[i].parent.InverseTransformDirection(i < 6 ? transform.right : transform.forward);
                Quaternion swing = Quaternion.AngleAxis(angle, axis);
                // 斜俯視下讓眼睛離開下巴邊緣，第三人稱則維持原本姿勢。
                if (i == 6 && !game.ThirdPerson)
                    swing = Quaternion.AngleAxis(-13f, bones[i].parent.InverseTransformDirection(transform.right)) * swing;
                bones[i].localRotation = swing * rest[i];
            }
        }

        void OnDestroy()
        {
            if (plush) Destroy(plush);
        }
    }
}
