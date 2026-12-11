using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 自己在 Blender 做的模型（Resources/Cozy，原始檔 tools/blender/cozy_assets/cozy_demo.blend）。
    /// 顏色都畫在頂點色上，用 PetProto/CozyToon 卡通 shader。找不到時回傳 null，呼叫的地方會退回舊外觀。
    /// </summary>
    public static class PetCozy
    {
        private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        private static Material shared;

        public static GameObject Load(string name)
        {
            if (models.TryGetValue(name, out var g) && g != null) return g;
            g = Resources.Load<GameObject>("Cozy/" + name);
            models[name] = g;
            return g;
        }

        public static bool Available => Load("CozyTreeA") != null && Shader.Find("PetProto/CozyToon") != null;

        public static Material NewMaterial(string name = "CozyToon")
        {
            var sh = Shader.Find("PetProto/CozyToon");
            return sh != null ? new Material(sh) { name = name } : null;
        }

        /// <summary>場景物件共用一份材質；角色（會閃白）用 ownMaterial＝true。</summary>
        public static Transform Spawn(string name, Transform parent, Vector3 pos, float scale, float yaw = 0f, bool ownMaterial = false, bool castShadows = true)
        {
            var src = Load(name);
            if (src == null) return null;
            var mat = ownMaterial ? NewMaterial(name + "_mat") : (shared ??= NewMaterial());
            if (mat == null) return null;
            var go = Object.Instantiate(src, parent);
            go.name = src.name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                r.sharedMaterials = mats;
                r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go.transform;
        }
    }

    /// <summary>
    /// Q 版主角（沒有骨架）：用程式做走路彈跳、左右搖、閃避翻滾、撿東西蹲一下、被打縮一下、倒下。
    /// </summary>
    public sealed class PetCozyHero
    {
        /// <summary>遊戲裡的身高（Blender 原始 1.08 m 放大）。</summary>
        public const float Height = 1.55f;
        public Transform Root { get; private set; }
        private Transform model;
        private float scale, walkPhase, actionT, actionLen, hurtT;
        private int lastSwings, lastHits;
        private PetProp lastCarry;
        private string action;

        public static PetCozyHero Create(Transform body)
        {
            var src = PetCozy.Load("CozyHero");
            if (src == null) return null;
            var pivot = new GameObject("CozyHero").transform;
            pivot.SetParent(body, false);
            var m = PetCozy.Spawn("CozyHero", pivot, body.position, 1f, 0f, true);
            if (m == null) { Object.Destroy(pivot.gameObject); return null; }
            m.SetParent(pivot, false);
            m.localPosition = Vector3.zero; m.localRotation = Quaternion.identity;
            var h = new PetCozyHero { Root = pivot, model = m };
            var b = PetArt.RendererBounds(m.gameObject);
            h.scale = b.size.y > 0.1f ? Height / b.size.y : 1f;
            m.localScale = Vector3.one * h.scale;
            return h;
        }

        private void Act(string name, float len) { action = name; actionT = 0f; actionLen = len; }

        /// <summary>提燈放光球時，主角做一個小小的「指揮」動作。</summary>
        public void Cast() => Act("swing", 0.3f);

        public void UpdateFrom(PetPlayer p, float dt)
        {
            if (p.Swings != lastSwings) Act("swing", 0.3f);
            else if (p.Carrying != null && lastCarry == null) Act("pick", 0.3f);
            else if (p.Carrying == null && lastCarry != null) Act("throw", 0.3f);
            if (p.Hits != lastHits) hurtT = 0.3f;
            lastSwings = p.Swings; lastHits = p.Hits; lastCarry = p.Carrying;
            actionT += dt; hurtT = Mathf.Max(0f, hurtT - dt);
            float k = actionLen > 0f ? Mathf.Clamp01(actionT / actionLen) : 1f;
            if (k >= 1f) action = null;

            float sp = new Vector3(p.Velocity.x, 0f, p.Velocity.z).magnitude;
            float run = Mathf.Clamp01(sp / PetPlayer.WalkSpeed);
            walkPhase += dt * (4f + 9f * run);

            Vector3 pos = Vector3.zero; Vector3 rot = Vector3.zero; Vector3 sq = Vector3.one;
            if (p.Dead)
            {
                rot = new Vector3(-88f, 0f, 0f); pos = new Vector3(0f, 0.25f, 0f);
            }
            else if (p.Dodging)
            {
                // 往前翻一圈。
                float t = 1f - Mathf.Clamp01(PetDodgeLeft(p) / PetPlayer.DodgeTime);
                rot = new Vector3(360f * t, 0f, 0f); pos = new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.35f + 0.35f, 0f);
                sq = new Vector3(1.05f, 0.85f, 1.05f);
            }
            else
            {
                // 走路：上下彈、左右搖、身體往前傾；站著：慢慢呼吸。
                float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.09f * run;
                float sway = Mathf.Sin(walkPhase) * 7f * run;
                float breathe = Mathf.Sin(Time.time * 2.2f) * 0.02f * (1f - run);
                pos.y = bob;
                rot = new Vector3(8f * run, 0f, sway);
                sq = new Vector3(1f - breathe * 0.5f, 1f + breathe - bob * 0.4f, 1f - breathe * 0.5f);
                if (action == "swing") { float s = Mathf.Sin(k * Mathf.PI); rot.x += 14f * s; rot.y += -25f * s; }
                else if (action == "pick") { float s = Mathf.Sin(k * Mathf.PI); sq.y *= 1f - 0.22f * s; rot.x += 20f * s; }
                else if (action == "throw") { float s = Mathf.Sin(k * Mathf.PI); rot.x -= 12f * s; pos.y += 0.08f * s; }
                if (p.Interacting) { rot.x += 18f + Mathf.Sin(Time.time * 8f) * 4f; }
                if (hurtT > 0f) { float s = hurtT / 0.3f; rot.x -= 15f * s; sq = Vector3.Scale(sq, new Vector3(1f + 0.1f * s, 1f - 0.12f * s, 1f + 0.1f * s)); }
            }
            Root.localPosition = pos;
            Root.localRotation = Quaternion.Euler(rot);
            Root.localScale = sq;
        }

        private static float PetDodgeLeft(PetPlayer p) => p.DodgeLeft;
    }

    /// <summary>
    /// 漂浮在主角旁邊的提燈：跟著飄、上下浮動、微微搖晃。主角攻擊時往前衝一下、亮一下（之後改成射光球）。
    /// </summary>
    public sealed class PetLantern : MonoBehaviour
    {
        public const float Scale = 3.0f;
        public PetPlayer Player;
        private Transform model;
        private Light glow;
        private Material mat;
        private Vector3 vel;
        private float pulse, dash, t;
        private Vector3 dashDir;

        /// <summary>放光球：往目標方向頂一下、亮一下。</summary>
        public void OnFire(Vector3 dir)
        {
            dash = 0.22f; pulse = 1f;
            dir.y = 0f;
            dashDir = dir.sqrMagnitude > 1e-4f ? dir.normalized * 0.4f : Vector3.zero;
        }

        public static PetLantern Create(Transform parent, PetPlayer player)
        {
            var go = new GameObject("Lantern");
            go.transform.SetParent(parent, false);
            var m = PetCozy.Spawn("CozyLantern", go.transform, Vector3.zero, Scale, 0f, true, false);
            if (m == null) { Object.Destroy(go); return null; }
            m.localPosition = Vector3.zero;
            var l = go.AddComponent<PetLantern>();
            l.Player = player; l.model = m;
            l.mat = m.GetComponentInChildren<Renderer>().sharedMaterial;
            if (l.mat != null) l.mat.SetFloat("_EmitBoost", 2.2f);
            var lg = new GameObject("LanternLight").AddComponent<Light>();
            lg.transform.SetParent(go.transform, false);
            lg.type = LightType.Point; lg.color = new Color(1f, 0.78f, 0.45f); lg.range = 5f; lg.intensity = 1.6f; lg.shadows = LightShadows.None;
            l.glow = lg;
            go.transform.position = l.Home();
            return l;
        }

        private Vector3 Home()
        {
            var p = Player.transform;
            return p.position + p.right * -0.75f + p.forward * 0.15f + Vector3.up * (1.45f + Mathf.Sin(t * 2.1f) * 0.1f);
        }

        private void LateUpdate() => Step(Time.deltaTime);

        /// <summary>還沒點亮：放在這個位置（開場廢墟裡的舊提燈），不跟著主角、不發光。null＝正常飄在主角身邊。</summary>
        public Vector3? Rest;

        public void Step(float dt)
        {
            if (Player == null) return;
            t += dt;
            if (Rest.HasValue)
            {
                transform.position = Rest.Value;
                transform.rotation = Quaternion.Euler(0f, 30f, 0f);
                if (glow != null) glow.enabled = false;
                if (mat != null) mat.SetFloat("_EmitBoost", 0.35f);
                return;
            }
            if (glow != null) glow.enabled = true;
            dash = Mathf.Max(0f, dash - dt); pulse = Mathf.Max(0f, pulse - dt * 3f);
            var target = Home();
            if (dash > 0f) target += dashDir * Mathf.Sin((1f - dash / 0.22f) * Mathf.PI);
            transform.position = Vector3.SmoothDamp(transform.position, target, ref vel, dash > 0f ? 0.05f : 0.18f);
            var lean = new Vector3(vel.z, 0f, -vel.x) * 6f;
            transform.rotation = Quaternion.Euler(lean.x, Player.transform.eulerAngles.y + Mathf.Sin(t * 1.3f) * 8f, lean.z + Mathf.Sin(t * 1.7f) * 4f);
            if (glow != null) glow.intensity = 1.6f + pulse * 3f;
            if (mat != null) mat.SetFloat("_EmitBoost", 2.2f + pulse * 3f);
        }
    }
}
