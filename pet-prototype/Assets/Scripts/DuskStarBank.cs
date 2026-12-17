using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace PetProto
{
    // Share three painted meshes. Each tuft pivots about its own root, without a physics obstacle.
    public sealed class DuskStarBank
    {
        const float ContactRadius = .56f; // Ball radius plus the outer foliage.
        const float MaximumTilt = 34f;
        const float SpringFrequency = 18f; // Radians/sec, lightly underdamped for one visible rebound.
        const float Damping = 19f;
        const float RootHeight = PetRiver.BankHeight + .012f; // Straddle the thin sandbar cap.

        sealed class Clump
        {
            public Transform Root;
            public Quaternion Rest;
            public float Phase;
            public Vector3 Bend, Velocity;
        }

        readonly List<Clump> plants = new List<Clump>();

        public bool Plant(Transform ford, Material material, List<Mesh> generated)
        {
            var source = PetCozy.Load("DuskStar");
            if (!source) return false;
            var parts = source.GetComponentsInChildren<MeshFilter>();
            if (parts.Length == 0) return false;
            var meshes = new List<Mesh>();
            foreach (var part in parts)
            {
                var mesh = Object.Instantiate(part.sharedMesh);
                generated.Add(mesh);
                var paint = mesh.colors;
                for (int i = 0; i < paint.Length; i++) paint[i] = paint[i].linear;
                mesh.colors = paint;
                meshes.Add(mesh);
            }

            var random = new System.Random(314);
            float Range(float low, float high) => Lerp(low, high, (float)random.NextDouble());
            void Drift(float center, int bank, float inland, float length, float depth, int count)
            {
                // Spiral out along the bank with a loose fringe and a curved spine.
                for (int i = 0; i < count; i++)
                {
                    float radius = Sqrt((float)i / count);
                    float angle = i * 2.4f + Range(-.22f, .22f);
                    float offset = radius * Cos(angle) * length;
                    float x = center + offset;
                    float margin = inland + radius * Sin(angle) * depth + .18f * Sin(offset * 2);
                    if (margin < .66f) continue;
                    if (bank < 0 && (Abs(x - PetRiver.Launch) < 1.55f ||
                        Abs(x + 10) < .95f || Abs(x + 6.4f) < .95f || Abs(x + 3.5f) < .95f)) continue;
                    var root = new GameObject("DuskStar").transform;
                    root.SetParent(ford, false);
                    root.localPosition = new Vector3(x, RootHeight, bank * (PetRiver.Width(x) + margin));
                    root.localScale = Vector3.one * Range(.82f, 1.14f) * (1 - .22f * radius * radius);
                    root.localRotation = Quaternion.Euler(0, Range(0, 360), 0);
                    root.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[random.Next(meshes.Count)];
                    root.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
                    plants.Add(new Clump { Root = root, Rest = root.rotation, Phase = Range(0, 6.28f) });
                }
            }

            // Small islands only. Preserve red earth between the crossing, driftwood and boarding lane.
            Drift(-16.1f, 1, 1.2f, .85f, .44f, 9);
            Drift(-8.2f, 1, 1.35f, 1.68f, .66f, 26);
            Drift(-5.78f, 1, 1.06f, .58f, .35f, 7);
            Drift(-12.4f, -1, 1.34f, 1.29f, .61f, 19);
            Drift(-8.18f, -1, 1.16f, .76f, .47f, 11);
            Drift(-4.95f, -1, 1.38f, .62f, .59f, 10);
            Drift(.85f, -1, 1.32f, 1.24f, .61f, 21);
            return true;
        }

        public void Sway(Vector3 feet, float time, float deltaTime)
        {
            // Limit integration steps on slow frames so the spring cannot explode after a pause.
            float elapsed = Clamp(deltaTime, 0, .1f);
            int steps = Max(1, CeilToInt(elapsed * 90));
            float dt = elapsed / steps;
            foreach (var plant in plants)
            {
                var point = plant.Root.position;
                var away = point - feet;
                if (away.sqrMagnitude > 24 * 24 && plant.Bend.sqrMagnitude < .0001f) continue;
                float vertical = 1 - SmoothStep(0, 1, InverseLerp(.12f, .4f, Abs(away.y)));
                away.y = 0;
                float distance = away.magnitude;
                var target = away / Max(.09f, distance) * (vertical * SmoothStep(1, 0, distance / ContactRadius));
                for (int i = 0; i < steps; i++)
                {
                    plant.Velocity += ((target - plant.Bend) * (SpringFrequency * SpringFrequency) - Damping * plant.Velocity) * dt;
                    plant.Bend += plant.Velocity * dt;
                }
                float breeze = 3 * Sin(time * 2 + point.x + point.z * 1.6f) + Sin(time * 3 + plant.Phase);
                var tilt = plant.Bend * MaximumTilt + Vector3.right * breeze;
                plant.Root.rotation = Quaternion.Euler(tilt.z, 0, -tilt.x) * plant.Rest;
            }
        }
    }
}
