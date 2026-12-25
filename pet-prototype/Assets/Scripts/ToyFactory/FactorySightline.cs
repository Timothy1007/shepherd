using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 鏡頭和主角的距離固定（使用者 2026-12-23），所以被擋住時不推近鏡頭，改讓擋住的色塊慢慢變半透明。
    /// 只換材質，碰撞不變。
    /// </summary>
    public sealed class FactorySightline
    {
        private const float Clear = 0.16f, FadeRate = 5f, Thick = 0.12f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private sealed class Faded { public Material Was; public float Alpha = 1f; public bool Blocking; }

        private readonly HashSet<Collider> floors;
        private readonly Dictionary<Renderer, Faded> faded = new Dictionary<Renderer, Faded>();
        private readonly Dictionary<Material, Material> ghosts = new Dictionary<Material, Material>();
        private readonly List<Renderer> done = new List<Renderer>();
        private readonly RaycastHit[] hits = new RaycastHit[24];
        private readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        public FactorySightline(HashSet<Collider> floors) { this.floors = floors; }

        /// <summary>這個色塊現在的顏色是不是歸這裡管。</summary>
        public bool Fades(Renderer look) => faded.ContainsKey(look);

        /// <summary>現在有幾個色塊擋在中間。</summary>
        public int Blocking { get; private set; }

        public void Refresh(Vector3 eye, Vector3 player, float dt)
        {
            foreach (var item in faded.Values) item.Blocking = false;
            Blocking = 0;
            var toPlayer = player - eye;
            int count = Physics.SphereCastNonAlloc(eye, Thick, toPlayer.normalized, hits, Mathf.Max(0f, toPlayer.magnitude - Thick * 2f),
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (floors.Contains(hits[i].collider) || !hits[i].collider.TryGetComponent<Renderer>(out var look)) continue;
                if (!faded.TryGetValue(look, out var item))
                {
                    faded[look] = item = new Faded { Was = look.sharedMaterial };
                    look.sharedMaterial = Ghost(item.Was);
                }
                item.Blocking = true;
                Blocking++;
            }
            done.Clear();
            foreach (var pair in faded)
            {
                var item = pair.Value;
                item.Alpha = Mathf.MoveTowards(item.Alpha, item.Blocking ? Clear : 1f, FadeRate * dt);
                if (!item.Blocking && item.Alpha >= 1f) { done.Add(pair.Key); continue; }
                var colour = item.Was.color;
                colour.a = item.Alpha;
                block.SetColor(BaseColor, colour);
                pair.Key.SetPropertyBlock(block);
            }
            foreach (var look in done)
            {
                look.sharedMaterial = faded[look].Was;
                look.SetPropertyBlock(null);
                faded.Remove(look);
            }
        }

        private Material Ghost(Material solid)
        {
            if (ghosts.TryGetValue(solid, out var made)) return made;
            made = new Material(solid) { name = solid.name + " (see-through)", renderQueue = (int)RenderQueue.Transparent };
            made.SetOverrideTag("RenderType", "Transparent");
            made.SetFloat("_Surface", 1f);
            made.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            made.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            made.SetFloat("_ZWrite", 0f);
            made.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            ghosts[solid] = made;
            return made;
        }

        public void Release()
        {
            foreach (var ghost in ghosts.Values)
                if (Application.isPlaying) Object.Destroy(ghost); else Object.DestroyImmediate(ghost);
            ghosts.Clear();
        }
    }
}
