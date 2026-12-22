using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto
{
    public sealed class WindSinger : MonoBehaviour
    {
        sealed class Part
        {
            public Mesh mesh;
            public Vector3[] rest, pose, normals, rotated;
            public Vector2[] wind, loom;
            public float[] swayWeight;
            public bool mask, ruff;
            public Feather feather;
            public int chimeIndex = -1;
            public Vector3 pivot;
        }

        readonly List<Part> parts = new List<Part>();
        Material fabric, glass;
        float nextPose;
        const float PoseInterval = 1f / 30f;
        const float AnkleLock = .52f;
        const int TrainCount = 8;
        const float ShoulderHeight = 1.58f;

        void Awake()
        {
            compactMantle = transform.Find("Flight_9") == null && PetRedEarth.WestV44;
            var filters = GetComponentsInChildren<MeshFilter>();
            var shader = Resources.Load<Shader>("Cozy/SingerGlass");
            if (shader) glass = new Material(shader);
            fabric = new Material(filters[0].GetComponent<MeshRenderer>().sharedMaterial);
            fabric.EnableKeyword("SINGER_WEAVE");
            fabric.SetFloat("_ShadeSoft", .4f);
            fabric.SetFloat("_RimStrength", .08f);
            foreach (var filter in filters)
            {
                string piece = filter.name;
                var renderer = filter.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = fabric;
                if (piece == "Feet") continue;

                var mesh = Instantiate(filter.sharedMesh);
                filter.sharedMesh = mesh;
                mesh.MarkDynamic();
                var part = new Part
                {
                    mesh = mesh, rest = mesh.vertices, pose = mesh.vertices,
                    normals = mesh.normals, rotated = mesh.normals, wind = mesh.uv, loom = mesh.uv2,
                    mask = piece == "Porcelain", ruff = piece == "Ruff",
                    pivot = mesh.bounds.center
                };
                parts.Add(part);
                var bounds = mesh.bounds;
                bounds.Expand(.94f);
                mesh.bounds = bounds;
                // Fine locks should read as a single soft volume, without stippled self-shadows.
                if (part.ruff) renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (part.mask || part.ruff) continue;
                if (piece.StartsWith("Chime_"))
                {
                    if (glass)
                    {
                        var triangles = mesh.triangles;
                        var opaque = new List<int>();
                        var clear = new List<int>();
                        for (int i = 0; i < triangles.Length; i += 3)
                        {
                            var indices = part.loom[triangles[i]].x == -3 ? clear : opaque;
                            indices.Add(triangles[i]);
                            indices.Add(triangles[i+1]);
                            indices.Add(triangles[i+2]);
                        }
                        mesh.subMeshCount = 2;
                        mesh.SetTriangles(opaque, 0, false);
                        mesh.SetTriangles(clear, 1, false);
                        renderer.sharedMaterials = new[] { fabric, glass };
                    }
                    part.chimeIndex = int.Parse(piece.Substring("Chime_".Length))-1;
                    var eyelet = new Bounds(part.rest[System.Array.FindIndex(part.loom, uv => uv.x == -5)],Vector3.zero);
                    for (int i=0;i<part.rest.Length;i++)
                        if (part.loom[i].x == -5) eyelet.Encapsulate(part.rest[i]);
                    part.pivot = eyelet.center;
                    mesh.bounds = new Bounds(Vector3.up*1.8f,Vector3.one*9);
                    continue;
                }
                if (piece.StartsWith("Flight_"))
                {
                    part.feather = new Feather(part,int.Parse(piece.Substring("Flight_".Length)) > TrainCount);
                    continue;
                }
                part.swayWeight = new float[mesh.vertexCount];
                for (int i = 0; i < part.rest.Length; i++)
                {
                    float height = Mathf.InverseLerp(AnkleLock, ShoulderHeight, part.rest[i].y);
                    part.swayWeight[i] = Mathf.SmoothStep(0, 1, height);
                }
            }
            PoseAt(Time.time);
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

        // Rotate shaft segments from root to tip so a gust bends the vane
        // without stretching the shaft. The second UV set follows the barbs.
        sealed class Feather
        {
            const int Sections = 58; // Matches the flight mesh in build.py.
            readonly Vector3[] shaft = new Vector3[Sections+1];
            readonly Vector3[] offsets = new Vector3[Sections+1];
            readonly Quaternion[] turns = new Quaternion[Sections+1];
            readonly int[] section;
            readonly float delay;
            readonly bool lapel;

            public Feather(Part part, bool lapel)
            {
                this.lapel = lapel;
                section = new int[part.rest.Length];
                var counts = new int[shaft.Length];
                for (int i=0;i<section.Length;i++)
                {
                    int j = Mathf.Clamp(Mathf.RoundToInt((-part.loom[i].x-6)*Sections),0,Sections);
                    section[i] = j;
                    if (Mathf.Abs(part.loom[i].y) > .01f) continue;
                    shaft[j] += part.rest[i];
                    counts[j]++;
                    if (j == 0) delay = part.wind[i].y*.52f;
                }
                for (int j=0;j<=Sections;j++) shaft[j] /= counts[j];
            }

            public void Bend(Part part, float t, Vector3 sway)
            {
                var center = shaft[0]+sway;
                float gust = 1+.16f*Mathf.Sin(.94f*t);
                for (int j=0;j<=Sections;j++)
                {
                    float u = j/(float)Sections;
                    float wave = t*2.14f-4.3f*u-delay*.75f;
                    float lift = 12*gust*Mathf.Sin(wave)+4*u*Mathf.Sin(wave*1.74f+delay);
                    float twist = 4*Mathf.Sin(wave-.8f);
                    float flex = lapel ? .68f*u*u : u;
                    var turn = Quaternion.Euler(flex*twist,0,flex*lift);
                    if (j>0) center += turn*(shaft[j]-shaft[j-1]);
                    offsets[j] = center-turn*shaft[j];
                    turns[j] = turn;
                }
                for (int i=0;i<section.Length;i++)
                {
                    int j = section[i];
                    part.pose[i] = offsets[j]+turns[j]*part.rest[i];
                    part.rotated[i] = turns[j]*part.normals[i];
                }
            }
        }

        // Follow the torso horizontally except for a dip under the train.
        // Shared angular speed keeps the five spirits from overtaking each other.
        const float OrbitPeriod = 14f;
        const float TailClearanceDrop = .80f;
        const float LongRadius = 1.53f;
        const float ShortRadius = 1.27f;
        static readonly Vector3 OrbitCenter = new Vector3(-.29f,1.36f,.19f);
        static readonly Vector3 PaperHinge = Vector3.down*.24f;

        bool compactMantle;
        void Orbit(Part part, float t, Vector3 sway)
        {
            float phase = part.chimeIndex*(2*Mathf.PI/5);
            float a = phase+t*(2*Mathf.PI/OrbitPeriod)+.09f*Mathf.Sin(t*1.27f+phase);
            float x = Mathf.Cos(a), z = Mathf.Sin(a);
            float bob = .048f*Mathf.Sin(t*1.92f+phase*2);
            float radius = 1+.018f*Mathf.Sin(t*1.33f+phase);
            var pivot = OrbitCenter+sway+new Vector3(LongRadius*radius*x,bob,ShortRadius*radius*z);
            // Pass beneath the trailing vanes at the back of the orbit.
            if (compactMantle)
                pivot = sway + new Vector3(1.54f*radius*x, 1.36f + bob + .17f*Mathf.Sin(phase*2+t*.65f), 1.16f*radius*z);
            else pivot.y -= TailClearanceDrop*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.82f,pivot.x));
            // Glass stays nearly upright. Lighter paper trails the tangent and catches the breeze.
            var tilt = Quaternion.Euler(-4*x,0,5*z+3*Mathf.Sin(t*2+phase));
            var flutter = Quaternion.Euler(-18*x,0,15+24*z+10*Mathf.Sin(t*4+phase));
            for (int i=0;i<part.rest.Length;i++)
            {
                var delta = part.rest[i]-part.pivot;
                var normal = part.normals[i];
                if (part.loom[i].x == -4)
                {
                    delta = PaperHinge+flutter*(delta-PaperHinge);
                    normal = flutter*normal;
                }
                part.pose[i] = pivot+tilt*delta;
                part.rotated[i] = tilt*normal;
            }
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
                if (part.chimeIndex >= 0) Orbit(part,t,sway);
                else if (part.feather != null) part.feather.Bend(part,t,sway);
                else if (part.ruff)
                {
                    for (int i=0;i<part.rest.Length;i++) part.pose[i] = part.rest[i]+sway;
                }
                else if (part.mask)
                {
                    var offset = part.pivot - turn*part.pivot+face;
                    for (int i=0;i<part.rest.Length;i++)
                    {
                        part.pose[i] = turn*part.rest[i]+offset;
                        part.rotated[i] = turn*part.normals[i];
                    }
                }
                else
                {
                    for (int i=0;i<part.rest.Length;i++)
                        part.pose[i] = part.rest[i]+part.swayWeight[i]*sway+Drift(part.wind[i],t);
                }
                part.mesh.SetVertices(part.pose, 0, part.pose.Length, MeshUpdateFlags.DontRecalculateBounds);
                part.mesh.SetNormals(part.rotated);
            }
        }

        void OnDestroy()
        {
            foreach (var part in parts) Destroy(part.mesh);
            if (fabric) Destroy(fabric);
            if (glass) Destroy(glass);
        }
    }
}
