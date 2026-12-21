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
            public bool mask, ruff, flight;
            public Scarf scarf;
            public Vector3 pivot;
        }

        readonly List<Part> parts = new List<Part>();
        Material fabric, glass;
        float nextPose;
        const float PoseInterval = 1f / 30f;
        const float AnkleLock = .52f;
        const float ShoulderHeight = 1.58f;

        void Awake()
        {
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
                    flight = piece.StartsWith("Flight_"), pivot = mesh.bounds.center
                };
                parts.Add(part);
                var bounds = mesh.bounds;
                bounds.Expand(.94f);
                mesh.bounds = bounds;
                // Fine locks should read as a single soft volume, without stippled self-shadows.
                if (part.ruff) renderer.shadowCastingMode = ShadowCastingMode.Off;
                if (part.mask || part.ruff) continue;
                if (piece.StartsWith("Streamer_"))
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
                    part.scarf = new Scarf(part,piece);
                    mesh.bounds = new Bounds(Vector3.up*1.8f,Vector3.one*9);
                    continue;
                }
                part.swayWeight = new float[mesh.vertexCount];
                for (int i = 0; i < part.rest.Length; i++)
                {
                    float height = Mathf.InverseLerp(AnkleLock, ShoulderHeight, part.rest[i].y);
                    part.swayWeight[i] = part.flight ? 1 : Mathf.SmoothStep(0, 1, height);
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

        // A strip of hinged, inextensible links. Wind pressure and gravity turn
        // each link with damped inertia. Width and thickness come from the flat cut.
        sealed class Scarf
        {
            const int Links = 36;
            const float Gravity = 9.81f;
            const float WaveSpeed = 1.22f;
            readonly Vector3[] path = new Vector3[Links+1];
            readonly Vector3[] direction = new Vector3[Links];
            readonly Vector3[] velocity = new Vector3[Links];
            readonly Vector3[] width = new Vector3[Links+1];
            readonly Vector3[] lightingNormal = new Vector3[Links+1];
            readonly Vector3[] normal = new Vector3[Links+1];
            readonly int[] row;
            readonly float[] depth;
            readonly Vector3 origin, tip;
            const float ShortRibbonLimit = 1.2f; // The shortest red ribbon carries fewer ripples.
            readonly float layer, length, step, drag, bearing, stiffness, phase;

            float previous = -1;
            Vector3 previousTip, tipSpeed;
            float angle, angularSpeed;
            const float PendulumLength = .143f; // Pivot to glass centre in local units.
            const float GlassLoad = .73f; // Weight equivalent in metres of ribbon.

            public Scarf(Part p, string name)
            {
                (float angle,float exposure) = name switch
                {
                    "Streamer_1" => (-26f, 4.4f),
                    "Streamer_2" => (-16f, 8f),
                    "Streamer_3" => (0f, 4.7f),
                    "Streamer_4" => (13f, 6.7f),
                    _ => (24f, 7.4f)
                };
                stiffness = 9;
                layer = angle*.009f;
                bearing = angle * Mathf.Deg2Rad;
                drag = exposure;

                phase = bearing * 8f;
                var root = new Bounds();
                bool found = false;
                for (int i=0;i<p.wind.Length;i++)
                {
                    length = Mathf.Max(length,p.wind[i].x);
                    if (p.wind[i].x != 0) continue;
                    if (!found) root = new Bounds(p.rest[i],Vector3.zero);
                    else root.Encapsulate(p.rest[i]);
                    found = true;
                }
                origin = root.center;
                step = length/Links;
                tip = origin + Vector3.right * length;
                row = new int[p.rest.Length];
                depth = new float[row.Length];
                for (int i=0;i<row.Length;i++)
                {
                    var uv = p.wind[i];
                    row[i] = Mathf.Clamp(Mathf.RoundToInt(uv.x/step),0,Links);
                    depth[i] = p.rest[i].z-origin.z;
                }
            }

            public void Solve(Part p, float t, Vector3 sway)
            {
                float dt = Mathf.Clamp(t-previous,0,.05f);
                bool settle = previous < 0 || t < previous || t-previous > .25f;
                previous = t;
                path[0] = origin+sway;
                float breeze = 1+.11f*Mathf.Sin(t*.76f);
                // Integrate tension from the weighted end. The last few links droop
                // even in an updraft, and a longer strip catches more wind.
                var tension = new Vector3(.21f*breeze,-GlassLoad,0);
                for (int j=Links-1;j>=0;j--)
                {
                    float s = (j+.5f)*step;
                    float gust = (t-s/WaveSpeed)*2.58f;
                    float pulse = .62f*Mathf.Sin(gust)+.38f*Mathf.Sin(gust*1.21f+phase);
                    float spread = Mathf.Exp(-s*2.3f);
                    float wind = drag*.49f*breeze;
                    float lift = length < ShortRibbonLimit ? 4.02f : 2.16f+.12f*bearing;
                    tension += step*new Vector3(wind,lift-1+.69f*pulse,0);
                    var target = (tension.normalized + new Vector3(0,.21f*Mathf.Sin(gust+phase)*spread+
                        .28f*Mathf.Sin(gust+phase)*(1-s/length),spread*Mathf.Sin(bearing))).normalized;
                    if (settle)
                    {
                        direction[j] = target;
                        velocity[j] = Vector3.zero;
                    }
                    else
                    {
                        velocity[j] += (target-direction[j])*(stiffness*stiffness*dt);
                        velocity[j] *= Mathf.Exp(-1.35f*stiffness*dt);
                        direction[j] = (direction[j]+velocity[j]*dt).normalized;
                    }
                }
                for (int j=0;j<Links;j++)
                {
                    float s = (j+.5f)*step;
                    // Project the link into its layer without changing its length.
                    float spreadRate = 2.15f;
                    float targetDepth = layer*(1-Mathf.Exp(-spreadRate*(s+step*.5f)));
                    float freeDepth = path[j].z-path[0].z+direction[j].z*step;
                    float gap = .009f;
                    float z = Mathf.Clamp(freeDepth,targetDepth-gap,targetDepth+gap);
                    float slope = Mathf.Clamp((z-(path[j].z-path[0].z))/step,-.87f,.87f);
                    var planar = new Vector3(direction[j].x,direction[j].y,0).normalized;
                    path[j+1] = path[j]+step*(planar*Mathf.Sqrt(1-slope*slope)+Vector3.forward*slope);
                }
                for (int j=0;j<=Links;j++)
                {
                    var tangent = (path[Mathf.Min(Links,j+1)]-path[Mathf.Max(0,j-1)]).normalized;
                    float distance = j*step;
                    float flutter = Mathf.Sin(2.2f*t-3*distance+phase);
                    float roll = .92f*flutter;
                    // A free corner can turn edge-on; avoid rolling the entire seam at the knot.
                    var side = Vector3.Cross(Vector3.forward,tangent).normalized;
                    var up = Vector3.forward;
                    width[j] = (side*Mathf.Cos(roll)+up*Mathf.Sin(roll))*
                        Mathf.Lerp(.12f,1,Mathf.SmoothStep(0,1,distance/.14f));
                    normal[j] = up*Mathf.Cos(roll)-side*Mathf.Sin(roll);
                    lightingNormal[j] = normal[j]-tangent*Vector3.Dot(tangent,normal[j]);
                }
                // Damped pendulum in the plane of the prevailing wind, driven
                // by acceleration at the moving knot. Reset after a pause.
                if (settle)
                {
                    tipSpeed = Vector3.zero;
                    angle = Mathf.Atan2(2.4f*breeze,Gravity);
                    angularSpeed = 0;
                }
                else if (dt > 0)
                {
                    var speed = Vector3.Lerp(tipSpeed,(path[Links]-previousTip)/dt,1-Mathf.Exp(-12*dt));
                    var acceleration = Vector3.ClampMagnitude((speed-tipSpeed)/dt,6);
                    tipSpeed = speed;
                    float load = 2.4f*breeze-acceleration.x-1.5f*speed.x;
                    float torque = load*Mathf.Cos(angle)-(Gravity+acceleration.y)*Mathf.Sin(angle);
                    angularSpeed += dt*(torque/PendulumLength-3.8f*angularSpeed);
                    angle += dt*angularSpeed;
                }
                previousTip = path[Links];
                var rotation = Quaternion.AngleAxis(angle*Mathf.Rad2Deg-30,Vector3.forward);
                var paperPivot = new Vector3(.12f,-.2078461f,0);
                var paperTurn = Quaternion.AngleAxis(27+13*Mathf.Sin(t*3.3f+phase)-angle*18,Vector3.forward);
                for (int i=0;i<p.pose.Length;i++)
                {
                    var uv = p.wind[i];
                    int j = row[i];
                    if (uv.x < 0)
                    {
                        var local = p.rest[i]-tip;
                        if (p.loom[i].x == -4)
                        {
                            float free = p.loom[i].y;
                            local = paperPivot+paperTurn*(local-paperPivot);
                            local.z += .046f*free*free*Mathf.Sin(4.4f*t+phase-free);
                        }
                        p.pose[i] = path[Links]+rotation*local;
                        p.rotated[i] = rotation*(p.loom[i].x == -4 ? paperTurn*p.normals[i] : p.normals[i]);
                        continue;
                    }
                    p.pose[i] = path[j]+width[j]*uv.y+normal[j]*depth[i];
                    p.rotated[i] = lightingNormal[j].normalized*Mathf.Sign(depth[i]);
                }
            }
        }

        void PoseAt(float t)
        {
            float bow = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * .56f)), 6);
            float inhale = Mathf.Sin(t * 1.63f);
            var sway = new Vector3(.048f * Mathf.Sin(.91f * t), .026f * inhale - .084f * bow, .058f * bow);
            var turn = Quaternion.Euler(10 * bow - 3 * inhale, 9 * Mathf.Sin(.79f * t), 5 * Mathf.Sin(.94f * t));
            var face = sway + new Vector3(.016f * Mathf.Cos(t), .025f * Mathf.Sin(1.63f * t - 1), .018f * bow);
            var floatOffset = sway + new Vector3(.018f*Mathf.Cos(t), .045f*Mathf.Sin(1.5f*t+.8f), .018f*Mathf.Cos(1.5f*t));
            foreach (var part in parts)
            {
                if (part.scarf != null) part.scarf.Solve(part,t,floatOffset);
                else if (part.ruff)
                {
                    for (int i=0;i<part.rest.Length;i++) part.pose[i] = part.rest[i]+floatOffset;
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
                        part.pose[i] = part.rest[i]+part.swayWeight[i]*sway+Drift(part.wind[i],part.flight ? t*.71f : t);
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
