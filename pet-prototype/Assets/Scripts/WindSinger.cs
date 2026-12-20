using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto
{
    public sealed class WindSinger : MonoBehaviour
    {
        // Each Blender object retains the same local origin, including the tied root.
        // Only the free ends get different delays. Feet never enter the deformation loop.
        sealed class Part
        {
            public Mesh mesh;
            public Vector3[] rest, pose, normals, rotated;
            public Vector2[] wind, loom;
            public float[] swayWeight;
            public bool mask, ribbon, mantle;
            public float speed, phase;
            public Vector2 pendant;
            public Vector3 pivot;
        }

        readonly List<Part> parts = new List<Part>();
        Material fabric, veil;
        float nextPose;
        const float PoseInterval = 1f / 30f;
        const float AnkleLock = .52f;
        const float ShoulderHeight = 1.58f;

        void Awake()
        {
            var filters = GetComponentsInChildren<MeshFilter>();
            var shader = Resources.Load<Shader>("Cozy/SingerLinen");
            if (shader) veil = new Material(shader);
            fabric = new Material(filters[0].GetComponent<MeshRenderer>().sharedMaterial);
            fabric.EnableKeyword("SINGER_WEAVE");
            fabric.SetFloat("_ShadeSoft", .4f);
            fabric.SetFloat("_RimStrength", .08f);
            foreach (var filter in filters)
            {
                string piece = filter.name;
                bool sheer = piece == "Mantle_Jade_crest" || piece == "Mantle_Moonlit_silk";
                filter.GetComponent<MeshRenderer>().sharedMaterial = sheer && veil ? veil : fabric;
                if (piece == "Feet") continue;

                var mesh = Instantiate(filter.sharedMesh);
                filter.sharedMesh = mesh;
                mesh.MarkDynamic();
                var part = new Part
                {
                    mesh = mesh, rest = mesh.vertices, pose = mesh.vertices,
                    normals = mesh.normals, rotated = mesh.normals, wind = mesh.uv, loom = mesh.uv2,
                    mask = piece == "Porcelain", ribbon = piece.StartsWith("Streamer_"),
                    mantle = piece.StartsWith("Mantle_"), pivot = mesh.bounds.center
                };
                parts.Add(part);
                var bounds = mesh.bounds;
                bounds.Expand(.94f);
                mesh.bounds = bounds;
                if (part.mask) continue;
                if (part.ribbon)
                {
                    // Rigid bell vertices carry the negated amplitude of the last ribbon row.
                    var tip = new Bounds();
                    bool found = false;
                    for (int i = 0; i < part.wind.Length; i++)
                    {
                        if (part.loom[i].x != -2 || part.loom[i].y < .999f) continue;
                        if (!found) tip = new Bounds(part.rest[i], Vector3.zero);
                        else tip.Encapsulate(part.rest[i]);
                        part.pendant = part.wind[i];
                        found = true;
                    }
                    part.pivot = tip.center;
                }
                if (part.mantle)
                {
                    // IDs match the phase in build.py. Amber is slower than the two gauzes.
                    int panel = Mathf.FloorToInt(part.loom[0].y / 10);
                    part.phase = panel * .1f;
                    part.speed = panel switch
                    {
                        5 => .58f, 7 => .76f, 9 => .83f, 12 => .79f, 14 => .86f,
                        17 => .74f, 19 => .65f, 20 => .69f, 23 => 1.03f, 26 => .96f, _ => .8f
                    };
                }
                part.swayWeight = new float[mesh.vertexCount];
                for (int i = 0; i < part.rest.Length; i++)
                {
                    float height = Mathf.InverseLerp(AnkleLock, ShoulderHeight, part.rest[i].y);
                    part.swayWeight[i] = part.ribbon ? 1 : Mathf.SmoothStep(0, 1, height);
                }
            }
        }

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

        static Quaternion BellRotation(Vector2 uv, float t)
        {
            float lag = t - .14f - .045f * Mathf.Sin(uv.y);
            const float dt = .06f;
            var acceleration = (Drift(uv, lag + dt) - 2 * Drift(uv, lag) + Drift(uv, lag - dt)) / (dt * dt);
            float drag = uv.x * (6f + 3.6f * Mathf.Sin(.84f * lag) + 1.6f * Mathf.Sin(2.65f * lag - uv.y));
            var pull = Vector3.down * 9.81f + Vector3.right * drag - acceleration;
            return Quaternion.FromToRotation(new Vector3(.5f, -.8660254f, 0), pull);
        }

        void PoseAt(float t)
        {
            float bow = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .56f)), 6);
            float inhale = Mathf.Sin(t * 1.63f);
            var sway = new Vector3(.048f * Mathf.Sin(.91f * t), .026f * inhale - .084f * bow, .058f * bow);
            var turn = Quaternion.Euler(10 * bow - 3 * inhale, 9 * Mathf.Sin(.79f * t), 5 * Mathf.Sin(.94f * t));
            var face = sway + new Vector3(.016f * Mathf.Cos(t), .025f * Mathf.Sin(1.63f * t - 1), .018f * bow);
            foreach (var part in parts)
            {
                var rotation = part.ribbon ? BellRotation(part.pendant, t) : turn;
                var offset = part.pivot - rotation * part.pivot + (part.ribbon ? sway + Drift(part.pendant, t) : face);
                float time = t * part.speed;
                for (int i = 0; i < part.rest.Length; i++)
                {
                    var uv = part.wind[i];
                    if (part.mask || uv.x < 0)
                    {
                        part.pose[i] = rotation * part.rest[i] + offset;
                        part.rotated[i] = rotation * part.normals[i];
                        continue;
                    }
                    var position = part.rest[i] + part.swayWeight[i] * sway;
                    if (part.mantle)
                    {
                        float along = part.loom[i].x;
                        float across = part.loom[i].y - Mathf.Floor(part.loom[i].y / 10) * 10 - 2.5f;
                        float curl = uv.x * along * Mathf.Sin(time * 3.45f - uv.y * 1.38f + across);
                        float lift = uv.x * Mathf.Sin(time * 2.14f - along * 5.3f - part.phase);
                        // Keep depth travel small where the shoulders overlap. The free edges
                        // roll across the wind instead of moving like rigid pendulums.
                        var drift = Drift(uv, time);
                        position += new Vector3(drift.x + .06f * curl, .68f * drift.y + .14f * lift + .12f * across * curl,
                            .26f * drift.z - .026f * curl);
                        var n = part.normals[i];
                        part.rotated[i] = new Vector3(n.x - .32f * curl * n.y, n.y + .32f * curl * n.x, n.z).normalized;
                    }
                    else if (part.ribbon)
                    {
                        position += Drift(uv, t);
                        position.y += .095f * uv.x * (1 - part.loom[i].y) * Mathf.Sin(t * 4.2f - uv.y * 1.6f);
                    }
                    else if (uv.x > 0) position += Drift(uv, t);
                    part.pose[i] = position;
                }
                part.mesh.SetVertices(part.pose, 0, part.pose.Length, MeshUpdateFlags.DontRecalculateBounds);
                part.mesh.SetNormals(part.rotated);
            }
        }

        void OnDestroy()
        {
            foreach (var part in parts) Destroy(part.mesh);
            if (fabric) Destroy(fabric);
            if (veil) Destroy(veil);
        }
    }
}
