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
        Vector3 maskCenter;
        float[] swayWeight, panelSpeed;
        float nextPose;
        const float PoseInterval = 1f / 30f; // Subtle cloth motion is sampled independently of display refresh.
        const float AnkleLock = .52f;
        const float ShoulderHeight = 1.58f;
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

            // UV2.x is negative on the porcelain (-1) and narrow vanes (-2).
            // Measure the mask after FBX conversion so the pivot follows the imported axes.
            swayWeight = new float[rest.Length];
            panelSpeed = new float[rest.Length];
            int faceCount = 0;
            for (int i = 0; i < rest.Length; i++)
            {
                if (IsMask(i)) { maskCenter += rest[i]; faceCount++; }
                bool ribbon = wind[i].x < 0 || (i < loom.Length && loom[i].x < -1.5f);
                float height = Mathf.InverseLerp(AnkleLock, ShoulderHeight, rest[i].y);
                swayWeight[i] = ribbon ? 1 : Mathf.SmoothStep(0, 1, height);
                if (i >= loom.Length || loom[i].x <= 0) continue;
                int panel = Mathf.FloorToInt((loom[i].y + .001f) / 10);
                panelSpeed[i] = panel == 5 ? .60f : panel == 23 ? 1.04f :
                    panel == 26 ? .94f : panel == 7 ? .71f : .82f;
            }
            if (faceCount > 0) maskCenter /= faceCount;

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

        bool IsMask(int index) => index < loom.Length && Mathf.Abs(loom[index].x + 1) < .01f;

        void Update()
        {
            if (Time.time < nextPose) return;
            nextPose = Time.time + PoseInterval;
            PoseAt(Time.time);
        }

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
            // A low bow passes through the torso, while the face floats slightly late.
            float bow = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .56f)), 6);
            float inhale = Mathf.Sin(t * 1.63f);
            var sway = new Vector3(.048f * Mathf.Sin(.91f * t), .026f * inhale - .084f * bow, .058f * bow);
            var turn = Quaternion.Euler(10 * bow - 3 * inhale, 9 * Mathf.Sin(.79f * t), 5 * Mathf.Sin(.94f * t));
            var face = maskCenter + sway + new Vector3(.016f * Mathf.Cos(t), .025f * Mathf.Sin(1.63f * t - 1), .018f * bow);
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
                bell.offset = pivot + sway + Drift(uv, t) - bell.rotation * pivot;
            }
            for (int i = 0; i < wind.Length; i++)
            {
                var uv = wind[i];
                if (IsMask(i))
                {
                    pose[i] = face + turn * (rest[i] - maskCenter);
                    rotated[i] = turn * normals[i];
                    continue;
                }
                var basePosition = rest[i] + swayWeight[i] * sway;
                if (uv.x == 0) pose[i] = basePosition;
                else if (panelSpeed[i] > 0)
                {
                    float along = loom[i].x;
                    float phase = t * panelSpeed[i];
                    // Wind runs from the common root to the free edges, with the
                    // lighter panels lifting first and the hem rolling behind.
                    float curl = uv.x * along * Mathf.Sin(phase * 3.45f - uv.y * 1.38f);
                    float lift = uv.x * Mathf.Sin(phase * 2.14f - along * 5.3f);
                    pose[i] = basePosition + Drift(uv, phase) * .68f +
                        new Vector3(.042f * curl, .11f * lift + .072f * curl, -.048f * curl);
                    var n = normals[i];
                    rotated[i] = new Vector3(n.x - .32f * curl * n.y, n.y + .32f * curl * n.x, n.z).normalized;
                }
                else if (uv.x > 0)
                {
                    float ripple = Mathf.Sin(t * 4.2f - uv.y * 1.6f);
                    pose[i] = basePosition + Drift(uv, t);
                    // Keep the last section bound to its rigid bell.
                    if (i < loom.Length && loom[i].x < -1.5f)
                        pose[i].y += .095f * uv.x * (1 - loom[i].y) * ripple;
                }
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
