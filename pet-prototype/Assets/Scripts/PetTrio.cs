using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 主角（使用者 2026-12-10，依 GPT 概念圖）：三顆活的陶土球，大、中、小。
    /// 每顆是中空的陶土（內外兩層壁）：火住進身體後，背後的小孔透光，陶繪的花紋也從裡面亮起來，身邊一圈暖光暈（不投影、不照自己）。
    /// 控制規則（使用者 2026-12-10 同意）：
    /// 疊在一起＝一個角色（大的永遠在下面）。拆開＝最上面那顆跳下來、改操控它，下面的留在原地。
    /// 切換＝改操控另一疊；合體＝走過去疊上去；呼喚＝其他疊自己走回來疊上。
    /// 留在原地的球不會自己解謎：站在哪就是那裡的燈、壓著那裡的東西；有待機小動作。
    /// 每顆自己有一盞小光：拆開時帶在身上的光就變少了。
    /// </summary>
    public sealed class PetTrio
    {
        public PetPlayer Player;
        /// <summary>操控中那一疊的模型根（在主角身體底下）。</summary>
        public Transform Root { get; private set; }
        /// <summary>留在原地的疊、正在跳的球放在這裡。</summary>
        public Transform World { get; private set; }
        /// <summary>主角自己的圖層（自己的光暈不照自己）。</summary>
        public const int SelfLayer = 30;
        /// <summary>身上的火要不要照亮周圍（工坊裡關掉，地下室打開）。</summary>
        public bool CastLight = true;
        /// <summary>照亮範圍的倍率（地窖裡縮小，光才有「一盞一盞」的感覺）。</summary>
        public float LightRangeScale = 1f;
        public const float FootDrop = 0.03f, Sink = 0.015f;

        public enum Pose { Normal, Shelf, Buried }

        public sealed class Group
        {
            public readonly List<int> M = new List<int>();
            public Transform Root;
            public CharacterController CC;
            public bool Lost, Called;
            public Vector3 SteerWp; public float SteerT;
            public Pose Pose;
            public Vector3 Vel;
            internal float Motion, IdleSeconds;
            public float WalkPhase, Stuck, HopT = 9f;
            public bool Active;
        }

        sealed class Ball
        {
            public int Index;
            public Transform T;
            public float R, H, Rate, Phase, Heat, HeatTarget;
            public Vector3 Lag, LagVel;
            public Quaternion WorldYaw;
            public bool YawInit;
            public float LookYaw, LookTarget, LookT;
            public Transform[] Feet = new Transform[2];
            public Vector3[] FootRest = new Vector3[2];
            public Material Mat;
            public Light Glow;
            public Group G;
            // 沒火的時候：本體微微發光（邊緣一圈淡淡的白霧），不照亮周圍。
            public Transform Halo;
            public Mesh HaloMesh;
            public Renderer HaloRenderer;
            public Color RimBase;
            // 跳到別的位置（世界座標的路徑，最後一點跟著目標的位置走）
            public readonly List<Vector3> Path = new List<Vector3>();
            public float FlyT, FlyDur;
            public bool Flying;
        }
        readonly List<Ball> balls = new List<Ball>();
        public readonly List<Group> Groups = new List<Group>();
        public Group Active { get; private set; }
        float t, hurtT, stompT;
        int lastHits;

        static readonly Color Base = new Color(0.95f, 0.74f, 0.56f, 0.9f);
        static readonly Color Slip = new Color(0.85f, 0.5f, 0.32f, 0.6f);   // alpha 0.6＝火在裡面時花紋會亮
        static readonly Color EyeCol = new Color(0.2f, 0.11f, 0.07f, 1f);
        static readonly Color FootCol = new Color(0.93f, 0.71f, 0.53f, 1f);

        // 三顆球：半徑、漩渦（角度、高度比例、大小、圈數）、頭頂有沒有花紋帶。
        static readonly (float r, Vector4[] swirls, bool band)[] Spec =
        {
            (0.2f, new[] { new Vector4(-1.2f, -0.05f, 0.12f, 2.3f), new Vector4(0.95f, 0.35f, 0.065f, 1.7f), new Vector4(2.6f, 0.05f, 0.09f, 2f) }, true),
            (0.165f, new[] { new Vector4(0.55f, 0.55f, 0.07f, 1.8f), new Vector4(-2.3f, 0f, 0.07f, 1.8f) }, true),
            (0.14f, new Vector4[0], false),
        };
        public static float Radius(int i) => Spec[i].r;

        /// <summary>操控中那一疊的高度。</summary>
        public float Height => StackHeight(Active.M);
        public bool Busy { get { foreach (var b in balls) if (b.Flying) return true; return false; } }
        public bool AllTogether => Active.M.Count == 3;
        public int ActiveCount => Active.M.Count;
        /// <summary>只剩最小那顆在操控（窄縫只有它鑽得過去）。</summary>
        public bool SmallOnly => Active.M.Count == 1 && Active.M[0] == 2;
        public bool Has(int ball) => Active.M.Contains(ball);
        public float HeatOf(int ball) => balls[ball].Heat;
        public Transform BallTransform(int i) => balls[i].T;
        public float BallHalf(int i) => balls[i].H;

        static readonly string[] VesselAssets = { "ClayLarge", "ClayMedium", "ClaySmall" };

        // The FBX parts share the ball's original material. Keep the two animated foot pivots outside the model.
        static Transform AttachVessel(Ball ball)
        {
            var source = PetCozy.Load(VesselAssets[ball.Index]);
            if (!source || !ball.Mat) return null;
            var shell = source.transform.Find("Shell");
            var left = source.transform.Find("EyeLeft");
            var right = source.transform.Find("EyeRight");
            var foot = source.transform.Find("Foot");
            if (!shell || !left || !right || !foot) return null;
            AttachPart(shell, ball.T, ball.Mat);
            AttachPart(left, ball.T, ball.Mat);
            AttachPart(right, ball.T, ball.Mat);
            return foot;
        }

        static void AttachPart(Transform source, Transform parent, Material material)
        {
            var part = Object.Instantiate(source, parent, false);
            part.name = source.name;
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        public static PetTrio Create(Transform body, PetPlayer player, Transform world)
        {
            var tr = new PetTrio { Player = player };
            tr.Root = new GameObject("ClayTrio").transform;
            tr.Root.SetParent(body, false);
            tr.World = new GameObject("TrioWorld").transform;
            tr.World.SetParent(world, false);
            tr.Active = new Group { Active = true, Root = tr.Root };
            tr.Groups.Add(tr.Active);

            for (int i = 0; i < Spec.Length; i++)
            {
                var sp = Spec[i];
                float r = sp.r, h = r * 0.97f;
                var b = new Ball { Index = i, R = r, H = h, Rate = 22f - i * 7f, Phase = i * 1.7f, G = tr.Active };
                b.Mat = PetCozy.NewMaterial("ClayBall" + i);
                if (b.Mat != null) b.Mat.SetFloat("_SelfLight", 1f);   // 球是自己發光：自己的光不照在身上
                if (b.Mat != null) { b.Mat.SetFloat("_RimStrength", 0.28f); b.Mat.SetColor("_ShadowColor", new Color(0.72f, 0.6f, 0.68f)); }
                b.T = new GameObject("Ball" + i).transform;
                b.T.SetParent(tr.Root, false);

                var footModel = AttachVessel(b);
                if (!footModel)
                {
                    // 背後兩個小孔（火光從這裡漏出來）。
                    var holes = new[] { new Vector3(Mathf.PI - 0.35f, -0.1f * h, 0.02f), new Vector3(Mathf.PI + 0.35f, -0.1f * h, 0.02f) };
                    var shape = new PetClay.Shape(r, h, holes, 0f);
                    var swirls = sp.swirls; bool band = sp.band;
                    PetClay.Build(b.T, "Shell", shape, b.Mat, (a, yy) => Paint(shape, swirls, band, a, yy));

                    // 眼睛：直立的橢圓，貼著球面、朝外。
                    float ey = 0.1f * h, ea = 0.4f;
                    var eyeSize = new Vector3(0.27f * r, 0.46f * r, 0.1f * r);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float a = ea * side; var n = shape.Outer(a, ey).normalized;
                        PetClay.Blob(b.T, "Eye", shape.Outer(a, ey) + n * 0.002f, eyeSize, EyeCol, b.Mat, Quaternion.LookRotation(n));
                    }
                }
                // 兩隻小圓腳（一半藏在球底下，前面一點）。
                for (int k = 0; k < 2; k++)
                {
                    float side = k == 0 ? -1f : 1f;
                    var foot = new GameObject("Foot" + k).transform;
                    foot.SetParent(b.T, false);
                    b.FootRest[k] = new Vector3(0.42f * r * side, -h + 0.04f * r * 3f - FootDrop * 0.5f, 0.22f * r);
                    foot.localPosition = b.FootRest[k];
                    if (footModel) AttachPart(footModel, foot, b.Mat);
                    else PetClay.Blob(foot, "FootMesh", Vector3.zero, new Vector3(0.5f * r, 0.32f * r, 0.6f * r), FootCol, b.Mat);
                    b.Feet[k] = foot;
                }
                // 每顆自己一盞小光（拆開時光就被分掉了）。
                var lg = new GameObject("Glow").AddComponent<Light>();
                lg.transform.SetParent(b.T, false);
                lg.type = LightType.Point; lg.color = new Color(1f, 0.66f, 0.34f); lg.intensity = 0f; lg.shadows = LightShadows.None;
                lg.cullingMask = ~(1 << SelfLayer);
                NoSelfLights.Add(lg); HookNoSelf();
                lg.enabled = false;
                b.Glow = lg;
                if (b.Mat != null && b.Mat.HasProperty("_RimColor")) b.RimBase = b.Mat.GetColor("_RimColor");
                tr.MakeHalo(b);
                tr.balls.Add(b);
                tr.Active.M.Add(i);
            }
            foreach (var rr in tr.Root.GetComponentsInChildren<Transform>(true)) rr.gameObject.layer = SelfLayer;
            tr.World.gameObject.layer = SelfLayer;
            tr.FitPlayer();
            foreach (var b in tr.balls) b.T.localPosition = new Vector3(0f, tr.SlotY(tr.Active.M, tr.Active.M.IndexOf(b.Index)), 0f);
            tr.Apply();
            return tr;
        }

        /// <summary>陶繪：漩渦（阿基米德螺線的帶子）＋頭頂一圈波浪帶。</summary>
        static Color Paint(PetClay.Shape s, Vector4[] swirls, bool band, float a, float y)
        {
            foreach (var w in swirls)
            {
                float cy = w.y * s.Half;
                float du = Wrap(a - w.x) * Mathf.Max(0.02f, s.R(cy)), dv = y - cy;
                float rr = Mathf.Sqrt(du * du + dv * dv);
                if (rr > w.z) continue;
                float ph = Mathf.Atan2(dv, du) / (2f * Mathf.PI);
                float k = rr / w.z * w.w + ph;
                if (k - Mathf.Floor(k) < 0.42f || rr < w.z * 0.08f) return Slip;
            }
            if (band)
            {
                float edge = 0.62f * s.Half + 0.035f * s.Half * Mathf.Sin(a * 3f + 1f);
                if (y > edge && y < edge + 0.16f * s.Half) return Slip;
            }
            return Base;
        }

        static float Wrap(float a) { while (a > Mathf.PI) a -= 2 * Mathf.PI; while (a < -Mathf.PI) a += 2 * Mathf.PI; return a; }

        // ───────── 疊的高度、每顆的位置 ─────────
        float SlotY(List<int> m, int k)
        {
            float y = 0f, rest = 0f;
            for (int j = 0; j <= k; j++)
            {
                float h = balls[m[j]].H;
                rest = (j == 0 ? FootDrop : y + FootDrop - Sink) + h;
                y = rest + h;
            }
            return rest;
        }
        float StackHeight(List<int> m) => m.Count == 0 ? 0f : SlotY(m, m.Count - 1) + balls[m[m.Count - 1]].H;
        float StackRadius(List<int> m) => m.Count == 0 ? 0.15f : balls[m[0]].R + 0.02f;
        /// <summary>某一疊最上面（放東西的地方）。</summary>
        public Vector3 TopOf(Group g) => g.Root.TransformPoint(new Vector3(0f, StackHeight(g.M) + 0.02f, 0f));
        public Group GroupOf(int ball) => balls[ball].G;

        static void SetupCC(CharacterController cc, float h, float r)
        {
            cc.height = Mathf.Max(h + 0.04f, 2f * r); cc.radius = r; cc.center = new Vector3(0f, cc.height * 0.5f, 0f);
            cc.stepOffset = Mathf.Min(0.22f, cc.height - 0.06f); cc.skinWidth = 0.02f; cc.slopeLimit = 50f;
        }

        void FitPlayer()
        {
            var cc = Player != null ? Player.Controller : null;
            if (cc == null) return;
            SetupCC(cc, StackHeight(Active.M), StackRadius(Active.M));
        }

        Group NewParked(List<int> m, Vector3 pos, Quaternion rot, Pose pose = Pose.Normal, bool lost = false)
        {
            var g = new Group { Lost = lost, Pose = pose };
            g.M.AddRange(m);
            g.M.Sort();
            g.Root = new GameObject(lost ? "LostBall" : "Stack").transform;
            g.Root.SetParent(World, false);
            g.Root.SetPositionAndRotation(pos, rot);
            g.Root.gameObject.layer = SelfLayer;
            if (!lost)
            {
                g.CC = g.Root.gameObject.AddComponent<CharacterController>();
                SetupCC(g.CC, StackHeight(g.M), StackRadius(g.M));
                foreach (var gate in Gates) if (gate != null) Physics.IgnoreCollision(g.CC, gate, g.M.Count == 1 && g.M[0] == 2);
            }
            Groups.Add(g);
            return g;
        }

        /// <summary>只有最小那顆鑽得過去的窄縫（擋住其他人；留在原地的小球不被擋）。</summary>
        public readonly List<Collider> Gates = new List<Collider>();

        void Kill(Group g)
        {
            Groups.Remove(g);
            if (g.CC != null) g.CC.enabled = false;
            if (Application.isPlaying) Object.Destroy(g.Root.gameObject); else Object.DestroyImmediate(g.Root.gameObject);
        }

        void Attach(Ball b, Group g)
        {
            b.G = g;
            if (!b.Flying) b.T.SetParent(g.Root, true);
        }

        /// <summary>讓一顆球跳到它在自己那一疊的位置（中途經過 via）。</summary>
        void Fly(Ball b, float dur, params Vector3[] via)
        {
            b.T.SetParent(World, true);
            b.Path.Clear();
            b.Path.Add(b.T.position);
            b.Path.AddRange(via);
            b.FlyT = 0f; b.FlyDur = Mathf.Max(0.15f, dur);
            b.Flying = true;
        }

        Vector3 SlotWorld(Ball b) => b.G.Root.TransformPoint(new Vector3(0f, SlotY(b.G.M, b.G.M.IndexOf(b.Index)), 0f));

        // ───────── 拆開／切換／合體／呼喚 ─────────

        /// <summary>把一顆球放到別處（序章開場：散落在工坊各處）。</summary>
        public Group Strand(int ball, Vector3 pos, float yaw, Pose pose)
        {
            Active.M.Remove(ball);
            var g = NewParked(new List<int> { ball }, pos, Quaternion.Euler(0f, yaw, 0f), pose, true);
            var b = balls[ball];
            Attach(b, g);
            b.T.localPosition = new Vector3(0f, SlotY(g.M, 0), 0f);
            b.YawInit = false;
            FitPlayer();
            foreach (var o in Active.M) balls[o].T.localPosition = new Vector3(0f, SlotY(Active.M, Active.M.IndexOf(o)), 0f);
            return g;
        }

        // F follows the active ball after the first split. A second press separates the parked pair.
        public bool SplitNext(out string why) =>
            ActiveCount >= 2 || Groups.Exists(g => g.Lost) ? Split(out why) : SplitParked(out why);

        /// <summary>拆開：最上面那顆跳下來，改操控它；下面的留在原地。</summary>
        public bool Split(out string why)
        {
            why = null;
            if (Busy || Active.M.Count < 2) { why = Active.M.Count < 2 ? "只剩一顆了" : null; return false; }
            int top = Active.M[Active.M.Count - 1];
            var rest = new List<int>(Active.M); rest.Remove(top);
            var pp = Player.transform.position;
            var fwd = Player.transform.forward; fwd.y = 0f; fwd.Normalize();
            float dist = StackRadius(rest) + balls[top].R + 0.16f;
            var cc = Player.Controller;
            Vector3? spot = null;
            cc.enabled = false;
            // 跳下來的是最小那顆：窄縫擋不住它，檢查空間時不算進去。
            bool small = top == 2;
            if (small) foreach (var gate in Gates) if (gate != null) gate.enabled = false;
            foreach (var d in new[] { fwd, Quaternion.Euler(0f, 60f, 0f) * fwd, Quaternion.Euler(0f, -60f, 0f) * fwd, Quaternion.Euler(0f, 120f, 0f) * fwd, Quaternion.Euler(0f, -120f, 0f) * fwd, -fwd })
            {
                var p = pp + d * dist;
                float r = balls[top].R;
                if (!Physics.CheckSphere(p + Vector3.up * (r + 0.06f), r * 0.8f, ~(1 << SelfLayer), QueryTriggerInteraction.Ignore)) { spot = p; break; }   // 稍微擠一點沒關係（控制器會自己推開）
            }
            cc.enabled = true;
            if (small) foreach (var gate in Gates) if (gate != null) gate.enabled = true;
            if (!spot.HasValue) { why = "這裡太擠了，跳不下去"; return false; }

            var parked = NewParked(rest, pp, Quaternion.Euler(0f, Player.transform.eulerAngles.y, 0f));
            foreach (var i in rest) Attach(balls[i], parked);
            Active.M.Clear(); Active.M.Add(top);
            var tb = balls[top];
            tb.G = Active;
            Fly(tb, 0.38f);   // 先離開主角身上，主角才移過去
            Player.Teleport(spot.Value, Player.transform.eulerAngles.y);
            FitPlayer();
            return true;
        }

        /// <summary>
        /// 再拆一次（使用者 2026-12-12：F 要能拆兩次）：自己已經只剩一顆時，F 把旁邊那一疊（兩顆的）最上面那顆跳下來，
        /// 操控的還是自己。拆完就是三顆各自一顆。
        /// </summary>
        public bool SplitParked(out string why)
        {
            why = null;
            if (Busy) return false;
            Group g = null; float bd = float.MaxValue; var pp = Player.transform.position;
            foreach (var x in Groups)
            {
                if (x.Active || x.Lost || x.M.Count < 2 || x.Root == null) continue;
                float d = PetPhys.FlatDist(x.Root.position, pp);
                if (d < bd) { bd = d; g = x; }
            }
            if (g == null) { why = "三顆都已經分開了（Q 呼喚、E 疊回來）"; return false; }
            int top = g.M[g.M.Count - 1];
            var rest = new List<int>(g.M); rest.Remove(top);
            var gp = g.Root.position; var rot = g.Root.rotation;
            var fwd = pp - gp; fwd.y = 0f; fwd = fwd.sqrMagnitude > 0.01f ? fwd.normalized : g.Root.forward;   // 往主角這邊跳
            float dist = StackRadius(rest) + balls[top].R + 0.16f;
            Vector3? spot = null;
            if (g.CC != null) g.CC.enabled = false;
            foreach (var d in new[] { fwd, Quaternion.Euler(0f, 60f, 0f) * fwd, Quaternion.Euler(0f, -60f, 0f) * fwd, Quaternion.Euler(0f, 120f, 0f) * fwd, Quaternion.Euler(0f, -120f, 0f) * fwd, -fwd })
            {
                var p = gp + d * dist; float r = balls[top].R;
                if (!Physics.CheckSphere(p + Vector3.up * (r + 0.06f), r * 0.8f, ~(1 << SelfLayer), QueryTriggerInteraction.Ignore)) { spot = p; break; }
            }
            if (g.CC != null) g.CC.enabled = true;
            if (!spot.HasValue) { why = "那裡太擠了，跳不下去"; return false; }
            foreach (var i in g.M) balls[i].T.SetParent(World, true);
            Kill(g);
            var a = NewParked(rest, gp, rot);
            foreach (var i in rest) { Attach(balls[i], a); balls[i].T.localPosition = new Vector3(0f, SlotY(a.M, a.M.IndexOf(i)), 0f); }
            var nb = NewParked(new List<int> { top }, spot.Value, rot);
            var tb = balls[top];
            tb.G = nb;
            Fly(tb, 0.38f);
            return true;
        }

        /// <summary>切換到下一疊（不是操控中、也不是還沒找回來的）。</summary>
        public bool SwitchNext()
        {
            if (Busy) return false;
            Group next = null;
            foreach (var g in Groups) if (!g.Active && !g.Lost) { next = g; break; }
            return SwitchTo(next);
        }

        /// <summary>改操控某一顆所在的那一疊（1/2/3 或點它；使用者 2026-12-12）。</summary>
        public bool Select(int ball)
        {
            if (ball < 0 || ball > 2 || Busy) return false;
            var g = balls[ball].G;
            if (g == null || g.Active || g.Lost) return false;
            return SwitchTo(g);
        }

        public bool SwitchTo(Group next)
        {
            if (Busy || next == null || next.Active || next.Lost) return false;
            var pp = Player.transform.position; float yaw = Player.transform.eulerAngles.y;
            var old = NewParked(Active.M, pp, Quaternion.Euler(0f, yaw, 0f));
            foreach (var i in Active.M) Attach(balls[i], old);
            Active.M.Clear(); Active.M.AddRange(next.M);
            var np = next.Root.position; float ny = next.Root.eulerAngles.y;
            foreach (var i in next.M) balls[i].T.SetParent(World, true);
            Kill(next);
            Player.Teleport(np, ny);
            foreach (var i in Active.M) Attach(balls[i], Active);
            // old 排在最後面：下一次 Tab 會先換到別疊。
            FitPlayer();
            return true;
        }

        /// <summary>離主角最近、可以疊上去的那一疊。</summary>
        public Group Nearest(float within)
        {
            Group best = null; float bd = within;
            var pp = Player.transform.position;
            foreach (var g in Groups)
            {
                if (g.Active || g.Lost) continue;
                float d = PetPhys.FlatDist(g.Root.position, pp);
                if (d < bd && Mathf.Abs(g.Root.position.y - pp.y) < 0.8f) { bd = d; best = g; }
            }
            return best;
        }

        /// <summary>合體：那一疊跳過來疊在一起（大的在下面），操控的位置不變。via＝跳過來的路上經過的點。</summary>
        public void Merge(Group g, params Vector3[] via)
        {
            if (g == null || g.Active) return;
            var before = new Dictionary<int, int>();
            for (int k = 0; k < Active.M.Count; k++) before[Active.M[k]] = k;
            var incoming = new List<int>(g.M);
            foreach (var i in incoming) balls[i].T.SetParent(World, true);
            Kill(g);
            Active.M.AddRange(incoming);
            Active.M.Sort();
            FitPlayer();
            for (int k = 0; k < Active.M.Count; k++)
            {
                var b = balls[Active.M[k]];
                b.G = Active;
                bool moved = !before.TryGetValue(b.Index, out int was) || was != k;
                if (incoming.Contains(b.Index)) Fly(b, 0.45f + 0.18f * via.Length, via);
                else if (moved) Fly(b, 0.3f);
                else b.T.SetParent(Active.Root, true);
            }
        }

        /// <summary>呼喚：其他疊自己走回來，走到身邊就疊上來。</summary>
        /// <summary>繞路用（地窖裡有翻倒的櫃子擋路）：給起點、終點，回下一個要走去的點；null 就直直走。</summary>
        public System.Func<Vector3, Vector3, Vector3> Steer;
        /// <summary>
        /// 呼喚時自動拆開鑽縫（使用者 2026-12-11）：遊戲說「這段路要鑽窄縫」，被呼喚的那一疊就拆成一顆一顆，各自鑽過去再找主角合體。
        /// SqueezeAt＝窄縫的位置；被呼喚的單顆走到附近時，暫時不跟 SqueezeCols（縫兩邊的牆、縫本身）碰撞。只有「自己走回來」的時候有效，操控中還是只有小寶鑽得過。
        /// </summary>
        public System.Func<Vector3, Vector3, bool> NeedSqueeze;
        public Vector3? SqueezeAt;
        public readonly List<Collider> SqueezeCols = new List<Collider>();

        /// <summary>
        /// 合體順序（使用者 2026-12-11）：大的墊在下面，所以大的要先到。還有「比我最小那顆更大」的球在路上（被呼喚、還沒合體），我就先等。
        /// </summary>
        bool MayMerge(Group g, out Group bigger)
        {
            bigger = null;
            int mine = int.MaxValue; foreach (var i in g.M) mine = Mathf.Min(mine, i);
            foreach (var o in Groups)
            {
                if (o == g || o.Active || o.Lost || !o.Called) continue;
                foreach (var i in o.M) if (i < mine) { bigger = o; return false; }
            }
            return true;
        }

        /// <summary>把一疊拆成一顆一顆（排在原地附近），保留呼喚狀態。</summary>
        public void Scatter(Group g)
        {
            if (g == null || g.Active || g.Lost || g.M.Count < 2) return;
            var c = g.Root.position; var rot = g.Root.rotation; bool called = g.Called;
            var ms = new List<int>(g.M);
            foreach (var i in ms) balls[i].T.SetParent(World, true);
            Kill(g);
            var made = new List<Group>();
            for (int k = 0; k < ms.Count; k++)
            {
                // 一顆一顆分開放：彼此間隔＝兩顆半徑加一點，找沒有東西擋的位置
                var pos = c;
                if (k > 0)
                {
                    float dist = balls[ms[0]].R + balls[ms[k]].R + 0.08f;
                    foreach (float ang in new[] { 120f * k, 120f * k + 60f, 120f * k - 60f, 180f, 0f, 90f, -90f })
                    {
                        var cand = c + rot * Quaternion.Euler(0f, ang, 0f) * Vector3.forward * dist;
                        float r = balls[ms[k]].R;
                        if (!Physics.CheckSphere(cand + Vector3.up * (r + 0.06f), r * 0.9f, ~(1 << SelfLayer), QueryTriggerInteraction.Ignore)) { pos = cand; break; }
                    }
                    if (pos == c) pos = c + rot * Quaternion.Euler(0f, 120f * k, 0f) * Vector3.forward * dist;
                }
                var ng = NewParked(new List<int> { ms[k] }, pos, rot);
                ng.Called = called;
                var b = balls[ms[k]];
                Attach(b, ng);
                Fly(b, 0.3f + k * 0.08f);
                made.Add(ng);
            }
            // 拆開的幾顆是各自獨立的身體，彼此照樣會碰撞（使用者 2026-12-11：不要黏在一起／穿模）；鑽洞時靠排隊，不靠穿過彼此
        }

        public int CallAll()
        {
            int n = 0;
            foreach (var g in Groups) if (!g.Active && !g.Lost) { g.Called = true; g.Stuck = 0f; n++; }
            return n;
        }

        public void Found(Group g) { if (g != null) { g.Lost = false; g.Pose = Pose.Normal; } }

        // ── 染色（赤土高原的顏色玩法，使用者 2026-12-12）：陶土本來就能上色。每顆球各自沾一種顏料，碰水洗掉 ──
        public enum Pigment { None, Red, Yellow, Blue }
        private readonly Pigment[] paint = new Pigment[3];
        public Pigment PaintOf(int ball) => paint[ball];
        public static Color PigmentColor(Pigment p) => p switch
        {
            Pigment.Red => new Color(0.84f, 0.24f, 0.18f),
            Pigment.Yellow => new Color(0.98f, 0.8f, 0.22f),
            Pigment.Blue => new Color(0.24f, 0.46f, 0.9f),
            _ => new Color(0.95f, 0.74f, 0.56f),
        };
        public void SetPaint(int ball, Pigment p)
        {
            paint[ball] = p;
            var b = balls[ball];
            if (b.Mat == null) return;
            // 球的顏色畫在頂點色上（陶土色），Tint 是乘上去的：用「想要的顏色 ÷ 陶土色」算出 Tint
            var want = PigmentColor(p); var clay = PigmentColor(Pigment.None);
            var tint = p == Pigment.None ? Color.white : new Color(Mathf.Min(2.2f, want.r / clay.r), Mathf.Min(2.2f, want.g / clay.g), Mathf.Min(2.2f, want.b / clay.b), 1f);
            b.Mat.SetColor("_Tint", tint);
        }
        /// <summary>疊起來的時候只有最下面那顆（最大的）碰得到地。</summary>
        public static int Bottom(Group g) => g.M.Count > 0 ? g.M[0] : -1;

        public void SetHeat(int ball, float h) => balls[ball].HeatTarget = Mathf.Max(balls[ball].HeatTarget, h);
        public void Ignite() { foreach (var b in balls) b.HeatTarget = 1f; }
        /// <summary>火已經在身體裡（換場景接著走）：馬上全亮。</summary>
        public void IgniteNow() { foreach (var b in balls) { b.HeatTarget = 1f; b.Heat = 1f; } }
        // ───────── 傳火（使用者 2026-12-12）─────────
        // 火是有限的量：每顆最多 FireMax 份。疊在一起時共用，拆開後各自帶走自己的那份。
        // 火的份數決定亮度：0 份＝只剩一點火星，3 份＝全亮（照亮周圍）。
        public const int FireMax = 3;
        private readonly int[] fire = new int[3];
        private bool fireOn;
        public bool FireMode => fireOn;
        public int FireOf(int ball) => fire[ball];
        public int FireTotal => fire[0] + fire[1] + fire[2];
        public int GroupFire(Group g) { int s = 0; foreach (int m in g.M) s += fire[m]; return s; }
        public int GroupFireRoom(Group g) { int s = 0; foreach (int m in g.M) s += FireMax - fire[m]; return s; }
        private static float FireHeat(int n) => n <= 0 ? 0.14f : 0.5f + 0.15f * n;
        /// <summary>開始用「火的份數」控制亮度（now＝馬上變過去，不慢慢亮）。</summary>
        public void InitFire(int each, bool now)
        {
            fireOn = true;
            for (int i = 0; i < 3; i++) { fire[i] = Mathf.Clamp(each, 0, FireMax); balls[i].HeatTarget = FireHeat(fire[i]); if (now) balls[i].Heat = balls[i].HeatTarget; }
        }
        public void SetFire(int ball, int n)
        {
            fire[ball] = Mathf.Clamp(n, 0, FireMax);
            if (fireOn) balls[ball].HeatTarget = FireHeat(fire[ball]);
        }
        /// <summary>吸一份火：給這一疊裡火最少的那顆（同樣少就從最下面的開始）。回傳 false＝都滿了。</summary>
        public bool AddOneFire(Group g)
        {
            int best = -1;
            foreach (int m in g.M) if (fire[m] < FireMax && (best < 0 || fire[m] < fire[best])) best = m;
            if (best < 0) return false;
            SetFire(best, fire[best] + 1); return true;
        }
        /// <summary>吸火：這一疊每顆都裝滿，回傳吸了幾份。</summary>
        public int FillFire(Group g) { int got = 0; foreach (int m in g.M) { got += FireMax - fire[m]; SetFire(m, FireMax); } return got; }
        /// <summary>給出 n 份火（從火最多的那顆先拿）；不夠就什麼都不做、回傳 false。</summary>
        public bool TakeFire(Group g, int n)
        {
            if (GroupFire(g) < n) return false;
            for (int k = 0; k < n; k++)
            {
                int best = -1;
                foreach (int m in g.M) if (best < 0 || fire[m] > fire[best]) best = m;
                SetFire(best, fire[best] - 1);
            }
            return true;
        }
        /// <summary>吸火（使用者 2026-12-11）：0..1 往前湊的程度，由遊戲每幀設定。</summary>
        public float InhaleLean;
        /// <summary>吸氣的節奏時鐘（按住時才走），決定「一口一口」鼓起來。</summary>
        public float InhaleClock;
        /// <summary>用身體頂東西（餵柴）：&gt;0 往前頂、&lt;0 往後縮蓄力。由遊戲每幀設定。</summary>
        public float Shove;
        /// <summary>吸完的收尾：憋氣 → 呼地吐一口 → 跳一下互看。總長 PuffDur 秒，倒數。</summary>
        public float PuffT;
        public const float PuffDur = 1.6f;
        public void Stomp() => stompT = 0.55f;
        public float StompT => stompT;

        // ───────── 自己跳下來再走回來（使用者 2026-12-11：重逢要跟 Q 呼喚一樣，走到身邊才疊上去）─────────
        class GroupHop { public Group G; public Vector3[] Pts; public Vector3 From; public int Leg; public float T; }
        readonly List<GroupHop> hops = new List<GroupHop>();
        public bool Hopping => hops.Count > 0;
        /// <summary>這一疊沿著 pts（腳底的位置）一跳一跳過去，跳完就像被呼喚一樣自己走回主角身邊。pts 可以是空的＝直接走。</summary>
        public void HopThenCall(Group g, params Vector3[] pts)
        {
            if (g == null || g.Active) return;
            g.Lost = false; g.Pose = Pose.Normal;
            if (pts.Length == 0) { EnsureCC(g); g.Called = true; g.Stuck = 0f; return; }
            if (g.CC != null) g.CC.enabled = false;
            hops.Add(new GroupHop { G = g, Pts = pts, From = g.Root.position });
        }
        /// <summary>被困住的球（Strand）沒有碰撞體；要自己走路時補上。</summary>
        void EnsureCC(Group g)
        {
            if (g.CC != null) { g.CC.enabled = true; return; }
            g.Root.name = "Stack";
            g.CC = g.Root.gameObject.AddComponent<CharacterController>();
            SetupCC(g.CC, StackHeight(g.M), StackRadius(g.M));
            foreach (var gate in Gates) if (gate != null) Physics.IgnoreCollision(g.CC, gate, g.M.Count == 1 && g.M[0] == 2);
        }
        void StepHops(float dt)
        {
            for (int i = hops.Count - 1; i >= 0; i--)
            {
                var h = hops[i];
                var a = h.From; var b = h.Pts[h.Leg];
                float dur = 0.42f + 0.12f * Vector3.Distance(a, b);
                h.T += dt / dur;
                float k = Mathf.Clamp01(h.T);
                var p = Vector3.Lerp(a, b, k);
                p.y = Mathf.Lerp(a.y, b.y, k) + Mathf.Sin(k * Mathf.PI) * (0.22f + Mathf.Max(0f, b.y - a.y));
                h.G.Root.position = p;
                var d = PetPhys.Flat(b - a);
                if (d.sqrMagnitude > 1e-4f) h.G.Root.rotation = Quaternion.Slerp(h.G.Root.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-10f * dt));
                if (h.T < 1f) continue;
                h.From = b; h.T = 0f; h.Leg++;
                if (h.Leg < h.Pts.Length) { stompT = Mathf.Max(stompT, 0.2f); continue; }
                EnsureCC(h.G);
                h.G.Called = true; h.G.Stuck = 0f; h.G.Vel = Vector3.zero;
                hops.RemoveAt(i);
            }
        }

        // ───────── 每幀 ─────────
        public void Step(float dt)
        {
            t += dt;
            stompT = Mathf.Max(0f, stompT - dt);
            foreach (var b in balls) b.Heat = Mathf.MoveTowards(b.Heat, b.HeatTarget, dt / 1.4f);
            if (PuffT > 0f) PuffT = Mathf.Max(0f, PuffT - dt);
            Apply();
            if (Player == null) return;
            if (Player.Hits != lastHits) hurtT = 0.35f;
            lastHits = Player.Hits; hurtT = Mathf.Max(0f, hurtT - dt);

            StepHops(dt);
            // 被呼喚的疊走回來。
            var pp = Player.transform.position;
            for (int gi = Groups.Count - 1; gi >= 0; gi--)
            {
                var g = Groups[gi];
                if (g.Active || g.Lost || g.CC == null || !g.CC.enabled) continue;   // 正在跳（HopThenCall）的先不管
                var want = Vector3.zero;
                if (g.Called && !Busy && g.M.Count > 1 && NeedSqueeze != null && NeedSqueeze(g.Root.position, pp)) { Scatter(g); continue; }
                if (SqueezeAt.HasValue && g.M.Count == 1)
                {
                    bool near = g.Called && PetPhys.FlatDist(g.Root.position, SqueezeAt.Value) < 0.8f;
                    foreach (var sc in SqueezeCols) if (sc != null) Physics.IgnoreCollision(g.CC, sc, near || (g.M[0] == 2 && Gates.Contains(sc)));
                }
                if (g.Called && !Busy)
                {
                    var to = PetPhys.Flat(pp - g.Root.position);
                    float reach = StackRadius(g.M) + StackRadius(Active.M) + 0.3f;
                    bool wait = false;
                    if (to.magnitude < reach + 0.6f && !MayMerge(g, out var bigger))
                    {
                        // 比我大的還在路上：退到主角側邊等（讓出它過來的路），等它先疊上去
                        var inDir = PetPhys.Flat(pp - bigger.Root.position); inDir = inDir.sqrMagnitude > 1e-4f ? inDir.normalized : Vector3.forward;
                        var side = Vector3.Cross(Vector3.up, inDir);
                        if (Vector3.Dot(side, g.Root.position - pp) < 0f) side = -side;
                        var spot = pp + side * (reach + 0.15f) - inDir * 0.1f;
                        to = PetPhys.Flat(spot - g.Root.position);
                        if (to.magnitude < 0.08f) to = Vector3.zero;
                        wait = true;
                    }
                    else if (to.magnitude < reach) { g.Called = false; Merge(g); continue; }
                    if (Steer != null && !wait)
                    {
                        g.SteerT -= dt;
                        if (g.SteerT <= 0f) { g.SteerT = 0.25f; g.SteerWp = Steer(g.Root.position, pp); }
                        var ws = PetPhys.Flat(g.SteerWp - g.Root.position);
                        if (ws.sqrMagnitude > 0.0025f) to = ws.normalized * to.magnitude;
                    }
                    want = to.normalized * PetPlayer.WalkSpeed * Mathf.Max(0.3f, Player.SpeedScale) * 0.8f;
                    // 鑽洞排隊：離洞口比我近、也在洞口附近的另一顆先過，我在後面等
                    if (SqueezeAt.HasValue && g.M.Count == 1)
                    {
                        float myD = PetPhys.FlatDist(g.Root.position, SqueezeAt.Value);
                        if (myD < 1.1f)
                            foreach (var o in Groups)
                            {
                                if (o == g || o.Active || o.Lost || !o.Called || o.CC == null) continue;
                                float od = PetPhys.FlatDist(o.Root.position, SqueezeAt.Value);
                                if (od < myD && od < 0.9f && PetPhys.FlatDist(o.Root.position, g.Root.position) < StackRadius(o.M) + StackRadius(g.M) + 0.35f) { want = Vector3.zero; break; }
                            }
                    }
                    // 互相讓開：太靠近別疊（或主角）就往旁邊推一點，不要貼在一起
                    foreach (var o in Groups)
                    {
                        if (o == g || o.Lost || o.CC == null || o.Active) continue;
                        var away = PetPhys.Flat(g.Root.position - o.Root.position);
                        float minD = StackRadius(o.M) + StackRadius(g.M) + 0.06f;
                        if (away.magnitude < minD && away.magnitude > 1e-4f) want += away.normalized * (minD - away.magnitude) * 6f;
                    }
                }
                g.Vel = Vector3.MoveTowards(g.Vel, want, 20f * dt);
                var before = g.Root.position;
                g.CC.Move((g.Vel + Vector3.down * 2f) * dt);
                if (g.Vel.sqrMagnitude > 0.01f)
                {
                    g.Root.rotation = Quaternion.Slerp(g.Root.rotation, Quaternion.LookRotation(g.Vel), 1f - Mathf.Exp(-10f * dt));
                    float moved = PetPhys.FlatDist(before, g.Root.position);
                    g.Stuck = moved < g.Vel.magnitude * dt * 0.2f ? g.Stuck + dt : 0f;
                    if (Steer != null && g.Called && g.Stuck > 0.5f && g.Stuck < 4f) g.SteerT = Mathf.Min(g.SteerT, 0f);   // 有繞路的地方：卡住就重新找路，多試幾次再放棄
                    if (g.Stuck > (Steer != null ? 4f : 1.2f)) { g.Called = false; g.Vel = Vector3.zero; }
                }
            }

            foreach (var g in Groups) Animate(g, dt);
            foreach (var b in balls) if (b.Flying) StepFly(b, dt);
        }

        void StepFly(Ball b, float dt)
        {
            b.FlyT += dt / b.FlyDur;
            var end = SlotWorld(b);
            int segs = b.Path.Count;   // 路徑上的點＋最後的目標
            float k = Mathf.Clamp01(b.FlyT) * segs;
            int s = Mathf.Min(segs - 1, Mathf.FloorToInt(k));
            float f = k - s;
            var a = b.Path[s];
            var c = s + 1 < b.Path.Count ? b.Path[s + 1] : end;
            float arc = 0.12f + 0.25f * Mathf.Clamp01(PetPhys.FlatDist(a, c) / 0.8f);
            var p = Vector3.Lerp(a, c, Mathf.SmoothStep(0f, 1f, f)) + Vector3.up * Mathf.Sin(f * Mathf.PI) * arc;
            b.T.position = p;
            b.T.localScale = new Vector3(1f - 0.06f * Mathf.Sin(f * Mathf.PI), 1f + 0.1f * Mathf.Sin(f * Mathf.PI), 1f - 0.06f * Mathf.Sin(f * Mathf.PI));
            var dir = PetPhys.Flat(c - a);
            if (dir.sqrMagnitude > 0.001f) b.T.rotation = Quaternion.Slerp(b.T.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-12f * dt));
            if (b.FlyT >= 1f)
            {
                b.Flying = false;
                b.T.SetParent(b.G.Root, true);
                b.YawInit = false;
                b.G.HopT = 0f;   // 落地壓扁一下
            }
        }

        readonly ClayRest rest = new ClayRest();
        internal bool CanRest;
        internal Transform Playmate;
        internal float PlayLift => rest.PlayLift;

        void Animate(Group g, float dt)
        {
            var body = g.Root;
            bool active = g.Active;
            var vel = active ? new Vector3(Player.Velocity.x, 0f, Player.Velocity.z) : g.Vel;
            float run = Mathf.Clamp01(vel.magnitude / (PetPlayer.WalkSpeed * Mathf.Max(0.1f, Player.SpeedScale)));
            var localVel = Quaternion.Inverse(body.rotation) * vel;
            if (g.M.Count == 0) return;
            int baseBall = g.M[0];
            bool performing = g.Lost || g.Pose != Pose.Normal || Busy || (active &&
                (Player.Interacting || Player.Dodging || InhaleLean > .001f || Mathf.Abs(Shove) > .001f ||
                 PuffT > 0 || stompT > 0 || hurtT > 0));
            g.IdleSeconds = performing || run > .05f ? 0 : g.IdleSeconds + dt;
            if (active) rest.Step(dt, AllTogether && !Busy, CanRest && g.IdleSeconds > 0, body, Playmate, balls[1].T, balls[2].T);
            g.Motion = Mathf.MoveTowards(g.Motion, performing ? 0 : run, dt * 8);
            if (g.Motion > 0) g.WalkPhase += dt * ClayGait.Rate(baseBall, g.M.Count, run);
            else g.WalkPhase = 0;
            g.HopT += dt;
            float land = g.HopT < 0.25f ? Mathf.Sin(g.HopT / 0.25f * Mathf.PI) : 0f;

            float below = 0f;
            for (int k = 0; k < g.M.Count; k++)
            {
                var b = balls[g.M[k]];
                if (b.Flying) continue;
                float restY = SlotY(g.M, k);
                var lagWant = Vector3.ClampMagnitude(-localVel * (0.012f + 0.016f * k), 0.04f + 0.03f * k);
                b.Lag = Vector3.SmoothDamp(b.Lag, lagWant, ref b.LagVel, 0.08f + 0.05f * k);

                var gait = ClayGait.Evaluate(baseBall, b.Index, k, g.WalkPhase, g.Motion, g.IdleSeconds);
                float squash = Mathf.Max(gait.Press, land * .18f);
                float breathe = gait.Breath;
                var sq = new Vector3(1 + squash * .6f - breathe, 1 - squash + breathe * 1.5f, 1 + squash * .6f - breathe);
                // Carry changes in the supporting ball height up through the stack.
                float stretch = b.H * (sq.y - 1);
                var pos = new Vector3(gait.Side + b.Lag.x, restY + below + gait.Lift + stretch, b.Lag.z);
                below += gait.Lift + 2 * stretch;
                float tiltX = gait.Pitch - b.Lag.z * 120, tiltZ = gait.Roll + b.Lag.x * 120;

                for (int f = 0; f < 2; f++)
                {
                    bool pair = baseBall == 2;
                    float fp = g.WalkPhase + (pair || f == 0 ? 0 : Mathf.PI);
                    float swing = pair ? Mathf.Sin(fp * 2) : Mathf.Cos(fp);
                    float lift = pair ? gait.Lift * .23f : Mathf.Max(0, Mathf.Sin(fp)) * .032f * g.Motion;
                    float stride = (pair ? .022f : .045f) * swing * g.Motion;
                    float kick = Mathf.Clamp01(gait.Lift / .12f);
                    b.Feet[f].localPosition = b.FootRest[f] + (k == 0 ? new Vector3(0, lift, stride)
                        : new Vector3(0, .012f, swing * .034f) * kick);
                    b.Feet[f].localRotation = Quaternion.Euler(-swing * (k == 0 ? 20 * g.Motion : 32 * kick), 0, 0);
                }

                var want = body.rotation;
                if (!b.YawInit) { b.WorldYaw = want; b.YawInit = true; }
                b.WorldYaw = Quaternion.Slerp(b.WorldYaw, want, 1f - Mathf.Exp(-b.Rate * dt));
                // 站著時偶爾東張西望；留在原地的會看著你。
                b.LookT -= dt;
                if (b.LookT <= 0f)
                {
                    b.LookT = Random.Range(1.8f, 4.5f);
                    b.LookTarget = Random.Range(-35f, 35f) * (k == 0 ? 0.3f : 1f);
                    if (!active && !g.Lost && Player != null && Random.value < 0.6f)
                    {
                        var to = PetPhys.Flat(Player.transform.position - body.position);
                        if (to.sqrMagnitude > 0.01f) b.LookTarget = Mathf.Clamp(Mathf.DeltaAngle(body.eulerAngles.y, Quaternion.LookRotation(to).eulerAngles.y), -80f, 80f);
                    }
                }
                float look = run > 0.2f ? 0f : b.LookTarget;
                b.LookYaw = Mathf.Lerp(b.LookYaw, look, 1f - Mathf.Exp(-4f * dt));

                if (active)
                {
                    if (Player.Interacting && k == g.M.Count - 1) { tiltX += 25f + Mathf.Sin(t * 8f) * 5f; pos.z += 0.04f; }
                    if (Mathf.Abs(Shove) > 0.001f)
                    {
                        // 一起用力頂：越下面越出力（往前傾、往前擠），往後縮的時候微微壓扁蓄力
                        float s = Shove;
                        tiltX += (16f - 4f * k) * s;
                        pos.z += (0.07f - 0.015f * k) * s;
                        if (s < 0f) sq = Vector3.Scale(sq, new Vector3(1f - 0.12f * s, 1f + 0.1f * s, 1f - 0.12f * s));
                        else sq = Vector3.Scale(sq, new Vector3(1f - 0.04f * s, 1f + 0.03f * s, 1f + 0.08f * s));
                    }
                    if (InhaleLean > 0.001f)
                    {
                        // 往窯口湊過去（越上面湊越多），一口一口吸：身體鼓起來再收回去，三顆節奏錯開
                        float L = InhaleLean;
                        tiltX += (10f + 8f * k) * L;
                        pos.z += (0.03f + 0.03f * k) * L;
                        float gp = InhaleClock * 1.15f - k * 0.12f;
                        float cyc = Mathf.Repeat(gp, 1f);
                        float swell = (cyc < 0.7f ? Mathf.SmoothStep(0f, 1f, cyc / 0.7f) : 1f - Mathf.SmoothStep(0f, 1f, (cyc - 0.7f) / 0.3f)) * 0.11f * L;
                        sq = Vector3.Scale(sq, new Vector3(1f + swell, 1f + swell * 0.6f, 1f + swell));
                        tiltX -= swell * 40f;   // 吸氣時微微仰起
                    }
                    if (PuffT > 0f)
                    {
                        float e = 1f - PuffT / PuffDur;   // 0→1
                        if (e < 0.3f)
                        {
                            // 憋住：鼓鼓的，微微發抖
                            float s = Mathf.SmoothStep(0f, 1f, e / 0.12f);
                            sq = Vector3.Scale(sq, new Vector3(1f + 0.13f * s, 1f + 0.09f * s, 1f + 0.13f * s));
                            pos.x += Mathf.Sin(t * 45f + k * 2f) * 0.006f * s;
                            tiltX -= 6f * s;
                        }
                        else if (e < 0.48f)
                        {
                            // 呼——：一下子扁下去，往前一點頭
                            float s = Mathf.Sin((e - 0.3f) / 0.18f * Mathf.PI);
                            sq = Vector3.Scale(sq, new Vector3(1f + 0.1f * s, 1f - 0.14f * s, 1f + 0.1f * s));
                            tiltX += 18f * s;
                        }
                        else
                        {
                            // 輕輕一跳，互相看一眼
                            float j = (e - 0.48f) / 0.52f;
                            float hopS = j < 0.4f ? Mathf.Sin(j / 0.4f * Mathf.PI) : 0f;
                            pos.y += hopS * (0.06f + 0.03f * k);
                            if (j < 0.4f) sq = Vector3.Scale(sq, new Vector3(1f - 0.05f * hopS, 1f + 0.08f * hopS, 1f - 0.05f * hopS));
                            float lookS = Mathf.Sin(Mathf.Clamp01((j - 0.25f) / 0.75f) * Mathf.PI);
                            b.LookYaw = Mathf.Lerp(b.LookYaw, (k % 2 == 0 ? 55f : -55f) * (k == 0 ? 0.5f : 1f), lookS);
                        }
                    }
                    if (stompT > 0f)
                    {
                        float s = Mathf.Sin((1f - stompT / 0.55f) * Mathf.PI);
                        pos.y += (k == 0 ? -0.02f : 0.06f * k) * s - 0.05f * s * k;
                        sq = Vector3.Scale(sq, new Vector3(1f + 0.12f * s, 1f - 0.16f * s, 1f + 0.12f * s));
                    }
                    if (hurtT > 0f) { float s = hurtT / 0.35f; sq = Vector3.Scale(sq, new Vector3(1f + 0.12f * s, 1f - 0.15f * s, 1f + 0.12f * s)); pos.x += Mathf.Sin(t * 50f + k) * 0.03f * s; }
                    if (Player.Dodging)
                    {
                        float dk = 1f - Mathf.Clamp01(Player.DodgeLeft / PetPlayer.DodgeTime);
                        pos.y += Mathf.Sin(dk * Mathf.PI) * (0.12f + 0.06f * k);
                        tiltX += (k == 0 ? 360f : 180f) * dk;
                    }
                }
                if (g.Pose == Pose.Shelf)
                {
                    // 卡在高處下不來：探頭往下看、偶爾急得跳一下。
                    float j = Mathf.Repeat(t * 0.45f + 0.3f, 1f);
                    if (j < 0.08f) pos.y += Mathf.Sin(j / 0.08f * Mathf.PI) * 0.06f;
                    tiltX += 18f + Mathf.Sin(t * 1.3f) * 6f;
                }
                else if (g.Pose == Pose.Buried)
                {
                    // 半埋在碎磚裡：歪著，努力扭動。
                    pos.y -= b.H * 0.75f;
                    tiltZ += 28f + Mathf.Sin(t * 7f) * (Mathf.Repeat(t * 0.4f, 1f) < 0.3f ? 6f : 1f);
                    tiltX += 12f;
                }

                float yaw = b.LookYaw;
                if (active) rest.Pose(k, FootDrop + b.H, ref pos, ref tiltX, ref tiltZ, ref yaw);
                b.T.localPosition = pos;
                b.T.localScale = sq;
                b.T.localRotation = Quaternion.Inverse(body.rotation) * b.WorldYaw * Quaternion.Euler(tiltX, yaw, tiltZ);
            }
        }

        Camera cam;
        readonly Color[] haloCols = new Color[4];
        static Material haloMat;
        static MaterialPropertyBlock haloFloor;
        static readonly int FloorYId = Shader.PropertyToID("_FloorY");

        /// <summary>球後面一片朝向鏡頭的柔光圓片：被球本體擋住中間，只露出邊緣一圈白霧。</summary>
        void MakeHalo(Ball b)
        {
            if (haloMat == null) { var sh = Shader.Find("PetProto/CozyMote"); if (sh == null) return; haloMat = new Material(sh) { name = "TrioHalo" }; }
            float s = b.R * 1.75f;
            var m = new Mesh { name = "Halo" };
            m.vertices = new[] { new Vector3(-s, -s, 0f), new Vector3(s, -s, 0f), new Vector3(s, s, 0f), new Vector3(-s, s, 0f) };
            m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) };
            m.colors = new[] { Color.clear, Color.clear, Color.clear, Color.clear };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.bounds = new Bounds(Vector3.zero, Vector3.one * s * 2f);
            var go = new GameObject("Halo");
            go.transform.SetParent(b.T, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = haloMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; mr.receiveShadows = false;
            b.Halo = go.transform; b.HaloMesh = m; b.HaloRenderer = mr;
        }
        /// <summary>不照在陶土球身上的燈（球自己的光、工坊的餘燼）。Forward+ 不吃 Light.cullingMask，所以把位置交給 shader 比對。</summary>
        public static readonly List<Light> NoSelfLights = new List<Light>();
        static readonly Vector4[] noSelf = new Vector4[6];
        static readonly int NoSelfId = Shader.PropertyToID("_PetNoSelf");
        static bool noSelfHooked;
        /// <summary>每次要畫畫面之前才把燈的位置交出去（球動完以後，位置才準）。</summary>
        static void HookNoSelf()
        {
            if (noSelfHooked) return;
            noSelfHooked = true;
            UnityEngine.Rendering.RenderPipelineManager.beginContextRendering += (ctx, cams) => PushNoSelf();
        }
        public static void PushNoSelf()
        {
            NoSelfLights.RemoveAll(l => l == null);
            int k = 0;
            foreach (var l in NoSelfLights)
                if (k < noSelf.Length && l.isActiveAndEnabled) { var p = l.transform.position; noSelf[k++] = new Vector4(p.x, p.y, p.z, 1f); }
            for (; k < noSelf.Length; k++) noSelf[k] = Vector4.zero;
            Shader.SetGlobalVectorArray(NoSelfId, noSelf);
        }
        void Apply()
        {
            foreach (var b in balls)
            {
                float h = Mathf.SmoothStep(0f, 1f, b.Heat);
                float flick = 1f + 0.05f * Mathf.Sin(t * 6f + b.Index) + 0.04f * Mathf.Sin(t * 2.7f + 1f + b.Index * 2f);   // 身體的火光輕輕呼吸（不要快閃）
                float hot = Mathf.Clamp01(b.Heat / 0.35f);   // 吸一口餘燼就差不多全亮（使用者 2026-12-11：小寶自己也要夠亮，只比三顆合起來少一點）
                if (b.Mat != null) b.Mat.SetFloat("_EmitBoost", Mathf.Lerp(0f, 1.3f, Mathf.Max(h, 0.8f * hot)) * flick);   // 沒火的時候身體不透暖光   // 太亮會變成一團白光，看不出陶土色
                // 不再用點光源照周圍（使用者 2026-12-11：有火的光也要是本體發出來的，不是打光）
                // 吸了窯裡的大火之後才照亮周圍（地下室要靠它）；只吸一口餘燼不打光
                float big = Mathf.Clamp01((b.Heat - 0.45f) / 0.4f);
                if (b.Glow != null)
                {
                    b.Glow.enabled = CastLight && big > 0.01f;
                    b.Glow.color = new Color(1f, 0.66f, 0.34f);
                    b.Glow.intensity = 0.62f * Mathf.Pow(big, 0.6f) * (1f + 0.03f * Mathf.Sin(t * 2.1f + b.Index)) * Mathf.Lerp(0.55f, 1f, (LightRangeScale - 0.6f) / 0.4f);   // 地窖裡範圍小，亮度也收一點，不然貼近的東西會曝白
                    b.Glow.range = (1.0f + 1.8f * big) * LightRangeScale;
                }
                // 白霧：只有這一疊完全沒有火的時候才有（有一顆有火，大家就靠那顆的火光，不再發白光）
                bool mine = b.G != null && b.G.Active && !b.Flying;
                bool groupHot = false;
                if (b.G != null) foreach (int m in b.G.M) if (balls[m].Heat > 0.05f) { groupHot = true; break; }
                float faint = mine && !groupHot ? 1f : 0f;
                if (b.Mat != null && b.Mat.HasProperty("_RimColor"))
                {
                    var rim = Color.Lerp(b.RimBase, new Color(0.9f, 0.94f, 1f), faint);
                    rim = Color.Lerp(rim, new Color(1f, 0.62f, 0.3f), hot);
                    b.Mat.SetColor("_RimColor", rim);
                    b.Mat.SetFloat("_RimStrength", Mathf.Lerp(0.28f, 0.55f, faint) + 0.5f * hot);
                }
                if (b.Halo != null)
                {
                    bool on = faint > 0.01f || hot > 0.01f;
                    b.Halo.gameObject.SetActive(on);
                    if (on)
                    {
                        if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main != null ? Camera.main : (Camera.allCamerasCount > 0 ? Camera.allCameras[0] : null);
                        if (cam != null) b.Halo.rotation = cam.transform.rotation;
                        float breathe = 0.92f + 0.08f * Mathf.Sin(t * 1.7f + b.Index);
                        Color hc;
                        if (hot > 0.01f) hc = new Color(1f, 0.58f, 0.25f, (0.3f * hot + 0.06f * h) * flick);   // 橘色的霧光，比白霧亮一些、大一些
                        else hc = new Color(0.85f, 0.9f, 1f, 0.13f * faint * breathe);
                        b.Halo.localScale = Vector3.one * (1f + 0.4f * hot + 0.1f * h);
                        var cols = haloCols; for (int k = 0; k < 4; k++) cols[k] = hc;
                        b.HaloMesh.colors = cols;
                        // 光暈碰到地板的地方漸淡，不要被切成一條直線
                        haloFloor ??= new MaterialPropertyBlock();
                        haloFloor.SetFloat(FloorYId, b.G.Root.position.y);
                        b.HaloRenderer.SetPropertyBlock(haloFloor);
                    }
                }
            }
        }
    }    /// <summary>中空陶土的網格：內外兩層壁、有壁厚，可以開圓孔；內壁自己發光（頂點 alpha 0），外壁陶色並透出一點點暖光。</summary>
    public static class PetClay
    {
        const int NS = 112, NR = 64;
        const float Wall = 0.025f;

        public sealed class Shape
        {
            public readonly float Rad, Half, Y0, YTop, Open;
            public readonly Vector3[] Holes;
            public Shape(float r, float h, Vector3[] holes, float open)
            {
                Rad = r; Half = h; Holes = holes; Open = open;
                Y0 = -0.96f * h;
                YTop = open > 0f ? h * Mathf.Sqrt(1f - (open / r) * (open / r)) : 0.96f * h;
            }
            public float R(float y) { float k = y / Half; return Rad * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k)); }
            public Vector3 Outer(float a, float y) { float r = R(y); return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r); }
            public Vector3 Inner(float a, float y)
            {
                float dr = (R(y + 0.004f) - R(y - 0.004f)) / 0.008f;
                var n = new Vector2(1f, -dr).normalized;
                float r = Mathf.Max(0.002f, R(y) - Wall * n.x), yy = y - Wall * n.y;
                return new Vector3(Mathf.Sin(a) * r, yy, Mathf.Cos(a) * r);
            }
        }

        static float Wrap(float a) { while (a > Mathf.PI) a -= 2 * Mathf.PI; while (a < -Mathf.PI) a += 2 * Mathf.PI; return a; }

        /// <param name="paint">外壁的顏色（角度、高度）→ 顏色；alpha 越低越會透出裡面的火光。null＝素陶。</param>
        public static GameObject Build(Transform root, string name, Shape S, Material mat, System.Func<float, float, Color> paint = null)
        {
            var H = S.Holes;
            var A = new float[NR + 1, NS + 1]; var Y = new float[NR + 1, NS + 1];
            for (int i = 0; i <= NR; i++)
                for (int j = 0; j <= NS; j++) { A[i, j] = j / (float)NS * 2 * Mathf.PI; Y[i, j] = Mathf.Lerp(S.Y0, S.YTop, i / (float)NR); }
            bool Hole(float a, float y)
            {
                foreach (var h in H) { float du = Wrap(a - h.x) * S.R(h.y), dv = y - h.y; if (du * du + dv * dv < h.z * h.z) return true; }
                return false;
            }
            var cut = new bool[NR, NS];
            for (int i = 0; i < NR; i++)
                for (int j = 0; j < NS; j++)
                    cut[i, j] = Hole((j + 0.5f) / NS * 2 * Mathf.PI, Mathf.Lerp(S.Y0, S.YTop, (i + 0.5f) / NR));
            // 孔邊推到圓上。
            for (int i = 1; i < NR; i++)
                for (int j = 0; j <= NS; j++)
                {
                    int jl = (j - 1 + NS) % NS, jr = j % NS;
                    bool anyCut = cut[i - 1, jl] || cut[i - 1, jr] || cut[i, jl] || cut[i, jr];
                    bool anyKeep = !cut[i - 1, jl] || !cut[i - 1, jr] || !cut[i, jl] || !cut[i, jr];
                    if (!anyCut || !anyKeep || H.Length == 0) continue;
                    float a = A[i, j], y = Y[i, j]; int best = 0; float bd = 9f;
                    for (int h = 0; h < H.Length; h++)
                    {
                        float du = Wrap(a - H[h].x) * S.R(H[h].y), dv = y - H[h].y, d = Mathf.Abs(Mathf.Sqrt(du * du + dv * dv) - H[h].z);
                        if (d < bd) { bd = d; best = h; }
                    }
                    var c = H[best];
                    float u = Wrap(a - c.x) * S.R(c.y), v = y - c.y, len = Mathf.Max(1e-5f, Mathf.Sqrt(u * u + v * v));
                    A[i, j] = c.x + u / len * c.z / Mathf.Max(0.01f, S.R(c.y)); Y[i, j] = c.y + v / len * c.z;
                }

            var vs = new List<Vector3>(); var cs = new List<Color>(); var tr = new List<int>();
            var clay = new Color(0.92f, 0.56f, 0.38f, 1f);
            var glow = new Color(1f, 0.56f, 0.2f, 0f);
            int W = NS + 1;
            float seed = name.GetHashCode() % 100 * 0.37f + root.GetSiblingIndex() * 3.1f;
            int o0 = vs.Count;
            for (int i = 0; i <= NR; i++)
                for (int j = 0; j <= NS; j++)
                {
                    vs.Add(S.Outer(A[i, j], Y[i, j]));
                    var op = S.Outer(A[i, j], Y[i, j]);
                    float n = Mathf.PerlinNoise(op.x * 9f + op.y * 4f + seed, op.z * 9f - op.y * 3f) * 0.12f - 0.06f;   // 燒製的色差（用位置取樣，球頂才不會有放射紋）
                    var pc = paint != null ? paint(A[i, j], Y[i, j]) : new Color(clay.r, clay.g, clay.b, 0.88f);
                    cs.Add(new Color(pc.r + n, pc.g + n * 0.7f, pc.b + n * 0.5f, pc.a));
                }
            int i0 = vs.Count;
            for (int i = 0; i <= NR; i++)
                for (int j = 0; j <= NS; j++) { vs.Add(S.Inner(A[i, j], Y[i, j])); cs.Add(glow); }
            for (int i = 0; i < NR; i++)
                for (int j = 0; j < NS; j++)
                {
                    if (cut[i, j]) continue;
                    int a = i * W + j, b = a + 1, c = a + W, d = c + 1;
                    tr.AddRange(new[] { o0 + a, o0 + b, o0 + c, o0 + b, o0 + d, o0 + c });
                    tr.AddRange(new[] { i0 + a, i0 + c, i0 + b, i0 + b, i0 + c, i0 + d });
                }
            void Rim(int ia, int ja, int ib, int jb)
            {
                for (int side = 0; side < 2; side++)
                {
                    int s = vs.Count;
                    vs.Add(S.Outer(A[ia, ja], Y[ia, ja])); vs.Add(S.Outer(A[ib, jb], Y[ib, jb]));
                    vs.Add(S.Inner(A[ia, ja], Y[ia, ja])); vs.Add(S.Inner(A[ib, jb], Y[ib, jb]));
                    cs.Add(clay); cs.Add(clay); cs.Add(glow); cs.Add(glow);
                    if (side == 0) tr.AddRange(new[] { s, s + 1, s + 2, s + 1, s + 3, s + 2 });
                    else tr.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 });
                }
            }
            for (int i = 0; i < NR; i++)
                for (int j = 0; j < NS; j++)
                {
                    if (!cut[i, j]) continue;
                    int jn = (j + 1) % NS, jp = (j - 1 + NS) % NS;
                    if (i > 0 && !cut[i - 1, j]) Rim(i, j, i, j + 1);
                    if (i < NR - 1 && !cut[i + 1, j]) Rim(i + 1, j, i + 1, j + 1);
                    if (!cut[i, jp]) Rim(i, j, i + 1, j);
                    if (!cut[i, jn]) Rim(i, j + 1, i + 1, j + 1);
                }
            // 底：外一片、內一片。
            int cOut = vs.Count; vs.Add(new Vector3(0f, -S.Half, 0f)); cs.Add(new Color(clay.r, clay.g, clay.b, 0.88f));
            int cIn = vs.Count; vs.Add(new Vector3(0f, S.Inner(0f, S.Y0).y + 0.005f, 0f)); cs.Add(glow);
            for (int j = 0; j < NS; j++)
            {
                tr.AddRange(new[] { cOut, o0 + j + 1, o0 + j });
                tr.AddRange(new[] { cIn, i0 + j, i0 + j + 1 });
            }
            // 頂：有開口＝一圈口緣；沒有＝封起來。
            int top = NR * W;
            if (S.Open > 0f) for (int j = 0; j < NS; j++) Rim(NR, j, NR, j + 1);
            else
            {
                int tOut = vs.Count; vs.Add(new Vector3(0f, S.Half, 0f)); cs.Add(new Color(clay.r, clay.g, clay.b, 0.88f));
                int tIn = vs.Count; vs.Add(new Vector3(0f, S.Inner(0f, S.YTop).y - 0.005f, 0f)); cs.Add(glow);
                for (int j = 0; j < NS; j++)
                {
                    tr.AddRange(new[] { tOut, o0 + top + j, o0 + top + j + 1 });
                    tr.AddRange(new[] { tIn, i0 + top + j + 1, i0 + top + j });
                }
            }
            var go = PetGlade.MeshObject(root, name, vs, cs, tr, mat);
            return go;
        }

        public static void Blob(Transform root, string name, Vector3 pos, Vector3 size, Color col, Material mat, Quaternion? rot = null)
        {
            var vs = new List<Vector3>(); var cs = new List<Color>(); var tr = new List<int>();
            const int S = 12, Rg = 8;
            for (int i = 0; i <= Rg; i++)
                for (int j = 0; j <= S; j++)
                {
                    float th = i / (float)Rg * Mathf.PI, ph = j / (float)S * 2 * Mathf.PI;
                    vs.Add(new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * 0.5f, Mathf.Cos(th) * 0.5f, Mathf.Sin(th) * Mathf.Sin(ph) * 0.5f));
                    cs.Add(col);
                }
            for (int i = 0; i < Rg; i++)
                for (int j = 0; j < S; j++)
                {
                    int a = i * (S + 1) + j, b = a + 1, c = a + S + 1, d = c + 1;
                    tr.AddRange(new[] { a, b, c, b, d, c });
                }
            var go = PetGlade.MeshObject(root, name, vs, cs, tr, mat);
            go.transform.localPosition = pos; go.transform.localScale = size; go.transform.localRotation = rot ?? Quaternion.identity;
        }

        public static void FlameCone(Transform parent, Color col, Material mat, float s)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>();
            for (int k = 0; k < 6; k++)
            {
                float a0 = k / 6f * Mathf.PI * 2f, a1 = (k + 1) / 6f * Mathf.PI * 2f;
                var p0 = new Vector3(Mathf.Cos(a0) * 0.5f * s, 0.3f * s, Mathf.Sin(a0) * 0.5f * s);
                var p1 = new Vector3(Mathf.Cos(a1) * 0.5f * s, 0.3f * s, Mathf.Sin(a1) * 0.5f * s);
                int i0 = v.Count;
                v.Add(Vector3.zero); v.Add(p1); v.Add(p0);
                v.Add(p0); v.Add(p1); v.Add(Vector3.up * s);
                for (int q = 0; q < 6; q++) c.Add(col);
                t.AddRange(new[] { i0, i0 + 1, i0 + 2, i0 + 3, i0 + 4, i0 + 5 });
            }
            var go = PetGlade.MeshObject(parent, "Flame", v, c, t, mat);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
