using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 美術素材（KayKit，CC0，Kay Lousberg；放在 Resources/KayKit）：載入模型、共用材質、程式產生的地面／草／石頭材質。
    /// 找不到素材時回傳 null，呼叫的地方會退回灰盒。
    /// </summary>
    public static class PetArt
    {
        private static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
        private static readonly Dictionary<Material, Material> softMats = new Dictionary<Material, Material>();

        public static GameObject Load(string path)
        {
            if (models.TryGetValue(path, out var g) && g != null) return g;
            g = Resources.Load<GameObject>("KayKit/" + path);
            models[path] = g;
            return g;
        }

        public static bool Available => Load("Env/tree_single_A") != null;

        /// <summary>放一個模型（模型的原點在底部中央）。scale＝等比放大倍數。</summary>
        public static Transform Spawn(string path, Transform parent, Vector3 pos, float scale, float yaw = 0f, bool castShadows = true)
        {
            var src = Load(path);
            if (src == null) return null;
            var go = Object.Instantiate(src, parent);
            go.name = src.name;
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Soft(mats[i]);
                r.sharedMaterials = mats;
                r.shadowCastingMode = castShadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            return go.transform;
        }

        /// <summary>原始材質的複本（霧面、不反光）；同一個原始材質共用一份。</summary>
        public static Material Soft(Material m)
        {
            if (m == null) return null;
            if (softMats.TryGetValue(m, out var s) && s != null) return s;
            s = new Material(m) { name = m.name + "_soft" };
            if (s.HasProperty("_Smoothness")) s.SetFloat("_Smoothness", 0.08f);
            if (s.HasProperty("_Metallic")) s.SetFloat("_Metallic", 0f);
            softMats[m] = s;
            return s;
        }

        /// <summary>這個物件自己的材質（被打閃白時不會影響到別人）。</summary>
        public static void MakeMaterialsUnique(GameObject root, Color? tint = null)
        {
            var map = new Dictionary<Material, Material>();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    if (!map.TryGetValue(mats[i], out var u))
                    {
                        u = new Material(mats[i]) { name = mats[i].name + "_own" };
                        if (tint.HasValue) PetRoom.SetColor(u, PetRoom.GetColor(u) * tint.Value);
                        map[mats[i]] = u;
                    }
                    mats[i] = u;
                }
                r.sharedMaterials = mats;
            }
        }

        public static Bounds RendererBounds(GameObject root, System.Func<Renderer, bool> filter = null)
        {
            var b = new Bounds(root.transform.position, Vector3.zero); bool first = true;
            foreach (var r in root.GetComponentsInChildren<Renderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || (filter != null && !filter(r))) continue;
                if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>看不見的碰撞箱（模型本身沒有碰撞）。</summary>
        public static GameObject Solid(Transform parent, string name, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            go.AddComponent<BoxCollider>().size = size;
            return go;
        }

        public static GameObject SolidCylinder(Transform parent, string name, Vector3 basePos, float radius, float height)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = basePos + Vector3.up * height / 2f;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius; c.height = height;
            return go;
        }

        // ───────── 程式產生的材質 ─────────

        /// <summary>有雜訊紋理的石頭材質（遺跡柱子、岩壁）。</summary>
        public static Material NoiseMat(string name, Color a, Color b, float scale = 6f, int size = 128)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGB24, true) { name = name + "_tex", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color[size * size];
            float ox = Random.value * 100f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float n = Tile(u, v, scale, ox) * 0.65f + Tile(u, v, scale * 4f, ox + 33f) * 0.35f;
                    px[y * size + x] = Color.Lerp(a, b, n);
                }
            tex.SetPixels(px); tex.Apply(true);
            var m = PetRoom.Mat(name, Color.white);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            return m;
        }

        /// <summary>可以無縫重複的雜訊（四個角的柏林雜訊混合）。</summary>
        private static float Tile(float u, float v, float s, float o)
        {
            float a = Mathf.PerlinNoise(o + u * s, o + v * s);
            float b = Mathf.PerlinNoise(o + (u - 1f) * s, o + v * s);
            float c = Mathf.PerlinNoise(o + u * s, o + (v - 1f) * s);
            float d = Mathf.PerlinNoise(o + (u - 1f) * s, o + (v - 1f) * s);
            return Mathf.Lerp(Mathf.Lerp(a, b, u), Mathf.Lerp(c, d, u), v);
        }

        /// <summary>雙面、上淺下深的草葉材質。</summary>
        public static Material GrassMat(Color bottom, Color top)
        {
            var tex = new Texture2D(2, 16, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 16; y++) { var c = Color.Lerp(bottom, top, y / 15f); tex.SetPixel(0, y, c); tex.SetPixel(1, y, c); }
            tex.Apply();
            var m = PetRoom.Mat("Grass", Color.white);
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            m.doubleSidedGI = true;
            return m;
        }

        /// <summary>半透明、不受光（劍光、特效用）；顏色用頂點色。</summary>
        public static Material TrailMat()
        {
            var sh = Shader.Find("Sprites/Default");
            var m = new Material(sh) { name = "Trail" };
            m.renderQueue = 3100;
            return m;
        }

        /// <summary>會發光的材質（撤離點、特效；配合 Bloom 後製）。</summary>
        public static Material Glow(string name, Color c, float intensity)
        {
            var m = PetRoom.Mat(name, c);
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensity);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            return m;
        }
    }
}
