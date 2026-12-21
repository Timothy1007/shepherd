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
            public bool mask;
            public Scarf scarf;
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
                    mask = piece == "Porcelain", pivot = mesh.bounds.center
                };
                parts.Add(part);
                var bounds = mesh.bounds;
                bounds.Expand(.94f);
                mesh.bounds = bounds;
                if (part.mask) continue;
                if (piece.StartsWith("Streamer_") || piece.StartsWith("Mantle_"))
                {
                    part.scarf = new Scarf(part,piece);
                    mesh.bounds = new Bounds(Vector3.up*1.8f,Vector3.one*9);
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
            readonly float[] depth, pleat, slopeAcross;
            readonly Vector3 origin, tip;
            readonly float layer, length, step, drag, bearing, stiffness, phase;
            readonly bool ribbon;
            float previous = -1;
            Vector3 previousTip, bellAxis = new Vector3(.5f,-.8660254f,0);

            public Scarf(Part p, string name)
            {
                ribbon = name.StartsWith("Streamer_");
                // Direction around the tied neck, exposure to the prevailing wind,
                // and response rate. No control points or pre-bent hems.
                (float angle,float exposure,float response) = name switch
                {
                    "Mantle_Midnight_crest" => (-24f, 2.22f, 7f),
                    "Mantle_Jade_crest" => (-6f, 1.81f, 9f),
                    "Mantle_Indigo_flight" => (23f, 1.18f, 7f),
                    "Mantle_Kingfisher_mantle" => (50f, .73f, 6f),
                    "Mantle_Moonlit_silk" => (64f, 1.34f, 10f),
                    "Mantle_Sun_pinion" => (72f, 1.52f, 4.9f),
                    "Mantle_Sun_counterfold" => (123f, .19f, 4.7f),
                    "Mantle_Far_shoulder" => (159f, .35f, 6f),
                    "Mantle_Short_inner_lip" => (147f, .31f, 7f),
                    "Mantle_Twilight_lining" => (-41f, .66f, 5f),
                    "Streamer_1" => (-26f, 4.4f, 9f),
                    "Streamer_2" => (-17f, 8.5f, 9f),
                    "Streamer_3" => (-9f, 4.1f, 9f),
                    "Streamer_4" => (1f, 5.5f, 9f),
                    "Streamer_5" => (9f, 9f, 9f),
                    "Streamer_6" => (17f, 7f, 9f),
                    _ => (26f, 7.4f, 9f)
                };
                // Keep overlapping scarves in separate depth bands. Gather these
                // bands at the knot and leave the final few centimetres free to twist.
                layer = name switch
                {
                    "Mantle_Twilight_lining" => -.38f,
                    "Mantle_Midnight_crest" => -.19f,
                    "Mantle_Jade_crest" => .04f,
                    "Mantle_Indigo_flight" => .30f,
                    "Mantle_Kingfisher_mantle" => .59f,
                    "Mantle_Moonlit_silk" => .84f,
                    "Mantle_Sun_pinion" => 1.03f,
                    "Mantle_Sun_counterfold" => .92f,
                    "Mantle_Short_inner_lip" => .69f,
                    "Mantle_Far_shoulder" => .38f,
                    _ => angle*.014f
                };
                bearing = angle * Mathf.Deg2Rad;
                drag = exposure;
                stiffness = response;
                phase = bearing * (ribbon ? 8f : 3f);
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
                pleat = new float[row.Length];
                slopeAcross = new float[row.Length];
                for (int i=0;i<row.Length;i++)
                {
                    var uv = p.wind[i];
                    row[i] = Mathf.Clamp(Mathf.RoundToInt(uv.x/step),0,Links);
                    depth[i] = p.rest[i].z-origin.z;
                    if (!ribbon)
                    {
                        float u = p.loom[i].y % 10 - 2;
                        pleat[i] = Mathf.Sin(8.5f*u+phase)*.014f;
                        slopeAcross[i] = .47f*Mathf.Cos(8.5f*u+phase);
                    }
                }
            }

            public void Solve(Part p, float t, Vector3 sway)
            {
                float dt = Mathf.Clamp(t-previous,0,.05f);
                bool settle = previous < 0 || t < previous || t-previous > .25f;
                previous = t;
                path[0] = origin+sway;
                float breeze = 1+.11f*Mathf.Sin(t*.76f);
                for (int j=0;j<Links;j++)
                {
                    float s = (j+.5f)*step;
                    float gust = (t-s/WaveSpeed)*3.05f + phase;
                    float pulse = Mathf.Sin(gust)+.24f*Mathf.Sin(gust*.57f+phase);
                    // A short outward pull at the binding clears the shoulders.
                    // The wind takes over progressively as the cloth leaves the body.
                    float spread = Mathf.Exp(-s*(ribbon ? 2.3f : 1.32f));
                    float outward = spread*(ribbon ? drag : 1.65f);
                    float wind = drag*breeze*(1-spread*.8f);
                    float lift = (ribbon ? (length < 1 ? .15f : .34f)*drag : .46f)*pulse;
                    if (!ribbon) lift -= .42f*Mathf.Pow(s/length,5);
                    if (ribbon) lift += (length < 1 ? 2.66f : 1.63f) - 1.55f*Mathf.Pow(s/length,5);
                    var force = Gravity*new Vector3(wind+outward*Mathf.Cos(bearing),lift-1,
                        outward*Mathf.Sin(bearing)+.043f*Mathf.Cos(gust*.75f));
                    var target = force.normalized;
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
                    // Project the link into its layer without changing its length.
                    float spreadRate = ribbon ? 2.15f : 1.16f;
                    float targetDepth = layer*(1-Mathf.Exp(-spreadRate*(s+step*.5f)));
                    float freeDepth = path[j].z-path[0].z+direction[j].z*step;
                    float gap = ribbon ? .009f : .012f;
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
                    float roll = ribbon ? .72f*flutter : (.22f+.51f*Mathf.Pow(distance/length,3))*flutter;
                    // A free corner can turn edge-on; avoid rolling the entire seam at the knot.
                    var side = Vector3.Cross(Vector3.forward,tangent).normalized;
                    var up = Vector3.forward;
                    width[j] = (side*Mathf.Cos(roll)+up*Mathf.Sin(roll))*
                        Mathf.Lerp(.12f,1,Mathf.SmoothStep(0,1,distance/(ribbon ? .14f : .64f)));
                    normal[j] = up*Mathf.Cos(roll)-side*Mathf.Sin(roll);
                    lightingNormal[j] = normal[j]-tangent*Vector3.Dot(tangent,normal[j]);
                }
                var rotation = Quaternion.identity;
                if (ribbon)
                {
                    var speed = settle || dt <= 0 ? Vector3.zero : (path[Links]-previousTip)/dt;
                    previousTip = path[Links];
                    var pull = (new Vector3(5.8f*breeze,-Gravity,0)-speed*3).normalized;
                    bellAxis = settle ? pull : Vector3.Slerp(bellAxis,pull,1-Mathf.Exp(-7*dt));
                    rotation = Quaternion.FromToRotation(new Vector3(.5f,-.8660254f,0),bellAxis);
                }
                for (int i=0;i<p.pose.Length;i++)
                {
                    var uv = p.wind[i];
                    int j = row[i];
                    if (uv.x < 0)
                    {
                        p.pose[i] = path[Links]+rotation*(p.rest[i]-tip);
                        p.rotated[i] = rotation*p.normals[i];
                        continue;
                    }
                    p.pose[i] = path[j]+width[j]*uv.y+normal[j]*(depth[i]+pleat[i]);
                    float tilt = slopeAcross[i];
                    p.rotated[i] = (lightingNormal[j]-tilt*width[j]).normalized*Mathf.Sign(depth[i]);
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
            foreach (var part in parts)
            {
                if (part.scarf != null) part.scarf.Solve(part,t,sway);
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
            if (veil) Destroy(veil);
        }
    }
}
