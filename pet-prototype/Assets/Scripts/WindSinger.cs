using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    public sealed class WindSinger : MonoBehaviour
    {
        Mesh cloth;
        Vector3[] rest, pose, normals, rotated;
        Vector2[] wind, loom;
        Material fabric, veil;
        readonly Dictionary<Vector2, Pendant> bells = new Dictionary<Vector2, Pendant>();

        sealed class Pendant
        {
            public Bounds tip;
            public bool found;
            public Quaternion rotation;
            public Vector3 offset;
        }

        void Awake()
        {
            var filter = GetComponentInChildren<MeshFilter>();
            cloth = filter.mesh;
            var renderer = filter.GetComponent<MeshRenderer>();
            fabric = new Material(renderer.sharedMaterial);
            fabric.EnableKeyword("SINGER_WEAVE");
            fabric.SetFloat("_ShadeSoft", .4f);
            fabric.SetFloat("_RimStrength", .08f);
            renderer.sharedMaterial = fabric;
            loom = cloth.uv2;
            SeparateVeil(renderer);
            cloth.MarkDynamic();
            rest = cloth.vertices;
            pose = cloth.vertices;
            normals = cloth.normals;
            rotated = cloth.normals;
            wind = cloth.uv;
            var bounds = cloth.bounds;
            bounds.Expand(.9f);
            cloth.bounds = bounds;

            // Blender marks a bell with its ribbon tip UV, negating the amplitude.
            foreach (var uv in wind)
            {
                if (uv.x >= 0) continue;
                var key = new Vector2(-uv.x, uv.y);
                if (!bells.ContainsKey(key)) bells.Add(key, new Pendant());
            }
            for (int i = 0; i < wind.Length; i++)
            {
                if (!bells.TryGetValue(wind[i], out var bell)) continue;
                if (!bell.found) bell.tip = new Bounds(rest[i], Vector3.zero);
                else bell.tip.Encapsulate(rest[i]);
                bell.found = true;
            }
        }

        // UV2 panel IDs 23 and up identify the ivory and jade veils.
        void SeparateVeil(MeshRenderer target)
        {
            var shader = Resources.Load<Shader>("Cozy/SingerLinen");
            if (!shader || loom.Length != cloth.vertexCount) return;
            var triangles = cloth.triangles;
            var opaque = new List<int>(triangles.Length);
            var sheer = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                var indices = loom[triangles[i]].y >= 230f ? sheer : opaque;
                indices.Add(triangles[i]);
                indices.Add(triangles[i+1]);
                indices.Add(triangles[i+2]);
            }
            if (sheer.Count == 0) return;
            cloth.subMeshCount = 2;
            cloth.SetTriangles(opaque, 0, false);
            cloth.SetTriangles(sheer, 1, false);
            veil = new Material(shader);
            target.sharedMaterials = new[] { fabric, veil };
        }

        void Update() => PoseAt(Time.time);

        static Vector3 Drift(Vector2 uv, float t)
        {
            float gust = .15f + .06f * Mathf.Sin(t * .84f);
            float phase = t * 2.65f - uv.y;
            return uv.x * new Vector3(.055f * Mathf.Cos(phase),
                gust * Mathf.Sin(phase) + .043f * Mathf.Sin(phase * 1.8f),
                .11f * Mathf.Cos(phase * .72f));
        }

        void PoseAt(float t)
        {
            foreach (var pair in bells)
            {
                var uv = pair.Key;
                var bell = pair.Value;
                // Approximate a damped pendulum using delayed apparent gravity at the moving tip.
                float lag = t - .14f - .045f * Mathf.Sin(uv.y);
                const float dt = .06f;
                var acceleration = (Drift(uv, lag + dt) - 2 * Drift(uv, lag) + Drift(uv, lag - dt)) / (dt * dt);
                float drag = uv.x * (6f + 3.6f * Mathf.Sin(.84f * lag) + 1.6f * Mathf.Sin(2.65f * lag - uv.y));
                var pull = Vector3.down * 9.81f + Vector3.right * drag - acceleration;
                // FBX rest pose already leans 30 degrees downwind.
                bell.rotation = Quaternion.FromToRotation(new Vector3(.5f, -.8660254f, 0), pull);
                var pivot = bell.tip.center;
                bell.offset = pivot + Drift(uv, t) - bell.rotation * pivot;
            }
            for (int i = 0; i < wind.Length; i++)
            {
                var uv = wind[i];
                if (uv.x == 0) continue;
                if (i < loom.Length && loom[i].x > 0)
                {
                    // UV2 stores distance from the gathering and panel ID in tens.
                    float panel = Mathf.Floor((loom[i].y + .001f) / 10);
                    float across = loom[i].y - panel * 10;
                    float speed = panel == 5 ? .60f : panel == 23 ? 1.04f :
                        panel == 26 ? .94f : panel == 28 ? .87f : panel == 7 ? .71f : .82f;
                    float curl = uv.x * loom[i].x * Mathf.Sin(t * 3.7f * speed - uv.y * 1.5f + across * 1.8f);
                    pose[i] = rest[i] + Drift(uv, t * speed) + new Vector3(.047f, .063f, -.054f) * curl;
                }
                else if (uv.x > 0) pose[i] = rest[i] + Drift(uv, t);
                else
                {
                    var bell = bells[new Vector2(-uv.x, uv.y)];
                    pose[i] = bell.rotation * rest[i] + bell.offset;
                    rotated[i] = bell.rotation * normals[i];
                }
            }
            cloth.SetVertices(pose, 0, pose.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            cloth.SetNormals(rotated);
        }

        void OnDestroy()
        {
            if (cloth != null) Destroy(cloth);
            if (fabric != null) Destroy(fabric);
            if (veil != null) Destroy(veil);
        }
    }
}

