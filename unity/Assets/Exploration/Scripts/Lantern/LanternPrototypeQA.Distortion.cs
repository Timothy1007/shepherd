using System.Collections.Generic;
using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 錯位（使用者 2026-12-09：「褪色只有顏色差異；要有怪異感——漂浮的家具、倒塌的櫃子，用燈照的時候有些家具會消失、倒塌」）。
    /// 只在褪色態（進屋門封住後、屋裡）出現，強度跟著失序分四段：
    ///   0%～   細微：相框歪了、椅子被拉開一點（「是不是本來就這樣？」）
    ///   30%～  小東西飄起來：拖鞋、壁爐上的相框、桌上的擺設
    ///   60%～  大家具飄起來、書櫃往前倒到一半停住
    ///   85%～  吊燈停在擺盪的半空、鏡子歪斜，全部飄得更高
    /// 提燈照到＝照出真相：
    ///   真的東西（本來就在這個家）→「咚」落回原位；離開燈光 8 秒後才又慢慢飄起來（所以轉頭再看又變了）。
    ///   假的東西（母親的版本硬加進去的：第五張椅子、空白的相框、多一雙拖鞋）→ 像紙一樣碎成白屑消失，這一輪不會再回來。
    /// 全部用動畫控制位置，不用物理（穩定、不會亂飛卡牆）。錨定回來的東西不會錯位。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        public enum DistortKind { Tilt, Float, Lean, Fake }

        public sealed class Distortion
        {
            public string Label;
            public Transform T;
            public DistortKind Kind;
            /// <summary>從失序幾 % 開始出現。</summary>
            public float Tier;
            public Vector3 BasePos;
            public Quaternion BaseRot;
            /// <summary>完全錯位時的位移（世界座標）。</summary>
            public Vector3 Offset;
            /// <summary>完全錯位時的旋轉（物件自己的軸）。</summary>
            public Vector3 Euler;
            /// <summary>旋轉中心（世界座標；書櫃是前下緣）。</summary>
            public Vector3 Pivot;
            /// <summary>漂浮時的上下浮動、慢慢轉。</summary>
            public float Bob, Spin, Phase;
            /// <summary>現在錯位多少（0＝原位、1＝完全錯位）。</summary>
            public float Weight;
            /// <summary>被燈照過、落回原位後，還要多久才會再飄起來。</summary>
            public float SettledFor;
            public bool Lit;
            public float FallT = -1f, FallFrom;
            public LanternErasable Erasable;
            public readonly List<Vector3> Probes = new List<Vector3>();
            // 假的東西
            public bool Gone;
            public float LitFor, DissolveT = -1f;
            public readonly List<Material> Mats = new List<Material>();
        }

        public readonly List<Distortion> Distortions = new List<Distortion>();
        /// <summary>褪色態的錯位整體強度（進出褪色時平順過渡）。</summary>
        public float DistortFade { get; private set; }
        public const float DistortSettleSeconds = 8f;
        public const float DistortRiseRate = 0.22f;      // 再飄起來很慢（約 4～5 秒）
        public const float FakeLitSeconds = 0.25f, FakeDissolveSeconds = 1.3f;
        private readonly List<Object> distortOwned = new List<Object>();
        private readonly List<(GameObject go, float t)> flakes = new List<(GameObject, float)>();
        private static readonly int EraseProp = Shader.PropertyToID("_Erase");

        private void SetupDistortion()
        {
            // 先把上一輪錯位的東西放回原位、清掉假的東西。
            foreach (var d in Distortions)
            {
                if (d.T == null) continue;
                if (d.Kind == DistortKind.Fake) DestroyObj(d.T.gameObject);
                else d.T.SetPositionAndRotation(d.BasePos, d.BaseRot);
            }
            Distortions.Clear();
            foreach (var f in flakes) if (f.go != null) DestroyObj(f.go);
            flakes.Clear();
            foreach (var o in distortOwned) if (o != null) DestroyObj(o);
            distortOwned.Clear();
            DistortFade = 0f;
            if (!ErasureEnabled || World == null || World.V2Root == null) return;

            var first = new Dictionary<string, Transform>();
            var all = new Dictionary<string, List<Transform>>();
            foreach (var t in World.V2Root.GetComponentsInChildren<Transform>(true))
            {
                if (!first.ContainsKey(t.name)) first[t.name] = t;
                if (!all.TryGetValue(t.name, out var l)) all[t.name] = l = new List<Transform>();
                l.Add(t);
            }
            Transform One(string n, int i = 0) => all.TryGetValue(n, out var l) && i < l.Count ? l[i] : null;

            // ---- 0%：細微 ----
            AddDistort(One("DN_FamilyFrame", 0), "家庭照", DistortKind.Tilt, 0f, Vector3.zero, new Vector3(0f, 0f, 11f));
            AddDistort(One("DN_FamilyFrame", 1), "家庭照", DistortKind.Tilt, 0f, Vector3.zero, new Vector3(0f, 0f, -7f));
            AddDistort(One("DN_ChairN1"), "餐椅", DistortKind.Tilt, 0f, new Vector3(0.05f, 0f, -0.26f), new Vector3(0f, 17f, 0f));   // 往後拉開（椅子自己的後方）
            AddDistort(One("DN_Award"), "獎狀", DistortKind.Tilt, 15f, Vector3.zero, new Vector3(0f, 0f, 14f));
            // ---- 30%：小東西飄起來 ----
            AddDistort(One("DN_Slippers"), "拖鞋", DistortKind.Float, 30f, new Vector3(0f, 0.38f, 0f), new Vector3(12f, 35f, -8f), 0.04f, 14f);
            AddDistort(One("DN_MantelFrame", 0), "壁爐上的相框", DistortKind.Float, 32f, new Vector3(0.06f, 0.2f, 0f), new Vector3(10f, 25f, 6f), 0.025f, 10f);
            AddDistort(One("DN_MantelFrame", 1), "壁爐上的相框", DistortKind.Float, 38f, new Vector3(0.08f, 0.28f, 0f), new Vector3(-8f, -30f, -5f), 0.03f, -12f);
            AddDistort(One("DN_TableDressing"), "桌上的東西", DistortKind.Float, 42f, new Vector3(0f, 0.22f, 0f), new Vector3(4f, 10f, -3f), 0.025f, 4f);
            // ---- 60%：大家具飄起來、書櫃倒到一半 ----
            AddDistort(One("DN_ChairS1"), "餐椅", DistortKind.Float, 60f, new Vector3(0f, 0.55f, -0.1f), new Vector3(14f, 20f, 0f), 0.05f, 6f);
            AddDistort(One("DN_ChairN2"), "她的椅子", DistortKind.Float, 64f, new Vector3(0.05f, 0.75f, 0.1f), new Vector3(-6f, -25f, -16f), 0.06f, -5f);
            AddDistort(One("DN_SideTable"), "小茶几", DistortKind.Float, 62f, new Vector3(0f, 0.45f, 0f), new Vector3(8f, 40f, 5f), 0.04f, 7f);
            AddDistort(One("DN_FloorPlant"), "盆栽", DistortKind.Float, 68f, new Vector3(0f, 0.5f, 0f), new Vector3(-10f, 0f, 12f), 0.05f, 9f);
            // 2026-12-09：鐵盒搬到書櫃頂上 → 書櫃不能歪（鐵盒會浮在半空），改成電視櫃往前歪。
            AddDistort(One("V2TVCabinet"), "電視櫃", DistortKind.Lean, 60f, Vector3.zero, new Vector3(18f, 0f, 0f));
            // ---- 85%：整間房子像被拆開 ----
            AddDistort(One("DN_Pendant"), "吊燈", DistortKind.Tilt, 85f, Vector3.zero, new Vector3(30f, 0f, 8f));
            AddDistort(One("DN_PendantSitting"), "吊燈", DistortKind.Tilt, 87f, Vector3.zero, new Vector3(-22f, 0f, -14f));
            AddDistort(One("DN_OvermantelFrame"), "鏡子", DistortKind.Tilt, 85f, Vector3.zero, new Vector3(24f, 0f, 0f));

            BuildFakes(first);
        }

        private Distortion AddDistort(Transform t, string label, DistortKind kind, float tier, Vector3 offset, Vector3 euler, float bob = 0f, float spin = 0f)
        {
            if (t == null) return null;
            var b = BoundsOf(t);
            var d = new Distortion
            {
                Label = label, T = t, Kind = kind, Tier = tier, Offset = offset, Euler = euler, Bob = bob, Spin = spin,
                BasePos = t.position, BaseRot = t.rotation, Pivot = b.center, Phase = Random.Range(0f, 6.28f),
                Erasable = t.GetComponent<LanternErasable>(),
            };
            if (kind == DistortKind.Lean)
            {
                // 往前倒：繞著前下緣轉（前面＝物件的 forward）。
                var fwd = t.forward; fwd.y = 0f; fwd.Normalize();
                float ext = Mathf.Abs(b.extents.x * fwd.x) + Mathf.Abs(b.extents.z * fwd.z);
                d.Pivot = new Vector3(b.center.x, b.min.y, b.center.z) + fwd * ext;
            }
            d.Probes.Add(t.InverseTransformPoint(b.center));
            d.Probes.Add(t.InverseTransformPoint(b.center + Vector3.up * b.extents.y * 0.6f));
            d.Probes.Add(t.InverseTransformPoint(b.center - Vector3.up * b.extents.y * 0.6f));
            Distortions.Add(d);
            return d;
        }

        private static Bounds BoundsOf(Transform t)
        {
            var b = new Bounds(t.position, Vector3.zero); bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        /// <summary>假的東西：第五張椅子、空白的相框、多一雙拖鞋（「數量對不上」）。</summary>
        private void BuildFakes(Dictionary<string, Transform> first)
        {
            // 第五張椅子：桌子西端（壁爐那一頭，走道夠寬）；東端到碗櫃之間太窄，只在西端被擋住時才用。
            if (first.TryGetValue("DN_Table", out var table) && first.TryGetValue("DN_ChairN1", out var chair))
            {
                var tb = BoundsOf(table);
                foreach (var (x, yaw) in new[] { (tb.min.x - 0.26f, 90f), (tb.max.x + 0.3f, -90f) })
                {
                    var at = new Vector3(x, chair.position.y, tb.center.z);
                    if (Blocked(at, table)) continue;
                    MakeFake(chair, "第五張椅子", at, Quaternion.Euler(0f, yaw, 0f), false);
                    break;
                }
            }
            // 空白的相框：家庭照那一組旁邊多一張，照片是一片白。
            // 放在那一組的外側、離煙囪柱最遠的那一邊（另一邊會被柱子吃掉）。
            if (first.TryGetValue("DN_FamilyFrame", out var frame))
            {
                var avoid = first.TryGetValue("DN_ChimneyBreast", out var chim) ? chim.position : frame.position + frame.right * 5f;
                Transform src = frame; Vector3 best = frame.position; float bestD = -1f;
                foreach (var t in World.V2Root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "DN_FamilyFrame") continue;
                    foreach (var s in new[] { -1f, 1f })
                    {
                        var p = t.position + t.right * (0.55f * s) - Vector3.up * 0.18f;
                        float dd = Vector3.Distance(new Vector3(p.x, 0f, p.z), new Vector3(avoid.x, 0f, avoid.z));
                        if (dd > bestD) { bestD = dd; best = p; src = t; }
                    }
                }
                MakeFake(src, "空白的相框", best, src.rotation, true);
            }
            // 多一雙一模一樣的拖鞋。
            if (first.TryGetValue("DN_Slippers", out var slip))
                MakeFake(slip, "多出來的拖鞋", slip.position + slip.right * 0.34f + slip.forward * 0.05f, slip.rotation * Quaternion.Euler(0f, -14f, 0f), false);
        }

        private bool Blocked(Vector3 feet, Transform ignore)
        {
            foreach (var c in Physics.OverlapBox(feet + Vector3.up * 0.5f, new Vector3(0.24f, 0.42f, 0.24f)))
            {
                if (c.isTrigger || c.transform.IsChildOf(ignore) || Player != null && c.transform.IsChildOf(Player.transform)) continue;
                if (c.name.Contains("Rug")) continue;
                return true;
            }
            return false;
        }

        private void MakeFake(Transform src, string label, Vector3 pos, Quaternion rot, bool blankPhoto)
        {
            var go = Object.Instantiate(src.gameObject, pos, rot, World.V2Root);
            go.name = "QA_Fake_" + src.name;
            // 複製出來的不帶任何互動／抹除（那些是真的東西才有的）。
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(mb);
            var d = new Distortion { Label = label, T = go.transform, Kind = DistortKind.Fake, BasePos = pos, BaseRot = rot };
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    arr[i] = new Material(arr[i]) { name = arr[i].name + "_Fake", hideFlags = HideFlags.DontSave };
                    if (arr[i].HasProperty(EraseProp)) arr[i].SetFloat(EraseProp, 0f);
                    if (blankPhoto && r.name.Contains("Photo"))
                    {
                        // 相框裡是一片白：沒有人的照片。
                        if (arr[i].HasProperty("_BaseMap")) arr[i].SetTexture("_BaseMap", null);
                        if (arr[i].HasProperty("_RealTex")) arr[i].SetTexture("_RealTex", null);
                        if (arr[i].HasProperty("_AnomalyTex")) arr[i].SetTexture("_AnomalyTex", null);
                        if (arr[i].HasProperty("_BaseColor")) arr[i].SetColor("_BaseColor", new Color(0.93f, 0.92f, 0.89f));
                        if (arr[i].HasProperty("_AnomalyColor")) arr[i].SetColor("_AnomalyColor", new Color(0.8f, 0.8f, 0.8f));
                    }
                    d.Mats.Add(arr[i]);
                    distortOwned.Add(arr[i]);
                }
                r.sharedMaterials = arr;
            }
            // 假的東西碰不到：走得過去、也不會擋住準星和動線（「它根本不在那裡」）。
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var b = BoundsOf(go.transform);
            d.Pivot = b.center;
            d.Probes.Add(go.transform.InverseTransformPoint(b.center));
            d.Probes.Add(go.transform.InverseTransformPoint(b.center + Vector3.up * b.extents.y * 0.6f));
            d.Probes.Add(go.transform.InverseTransformPoint(b.center - Vector3.up * b.extents.y * 0.6f));
            go.SetActive(false);
            Distortions.Add(d);
        }

        /// <summary>失序 → 這一件現在該錯位多少（0～1）。</summary>
        private float DistortTarget(Distortion d)
        {
            float tier = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(d.Tier, d.Tier + 10f, Disorder));
            if (d.Tier <= 0f) tier = 1f;
            return tier * DistortFade;
        }

        /// <summary>85% 以上全部飄得更高、歪得更多。</summary>
        private float DistortGrowth => 1f + 0.5f * Mathf.InverseLerp(85f, 100f, Disorder);

        private void StepDistortion(float dt)
        {
            if (Distortions.Count == 0) return;
            bool on = fadedOnWas && ErasureActive;
            DistortFade = dt > 0f ? Mathf.MoveTowards(DistortFade, on ? 1f : 0f, dt * 0.5f) : (on ? 1f : 0f);
            float time = Application.isPlaying ? Time.time : (float)(System.DateTime.Now.TimeOfDay.TotalSeconds % 1000.0);
            foreach (var d in Distortions)
            {
                if (d.T == null) continue;
                d.Lit = false;
                foreach (var p in d.Probes) if (LanternReveal.IsReal(d.T.TransformPoint(p))) { d.Lit = true; break; }
                if (d.Kind == DistortKind.Fake) { StepFake(d, dt, on); continue; }

                float want = DistortTarget(d);
                if (d.Erasable != null && d.Erasable.Anchored) want = 0f;   // 錨定回來的東西是穩的
                bool lit = d.Lit && on && Rig != null && Rig.On;
                if (lit && d.Weight > 0.02f && d.FallT < 0f) { d.FallT = 0f; d.FallFrom = d.Weight; }
                if (lit) d.SettledFor = DistortSettleSeconds;
                else if (d.SettledFor > 0f) d.SettledFor = Mathf.Max(0f, d.SettledFor - dt);

                if (d.FallT >= 0f)
                {
                    // 照出真相：像被放開一樣落回原位（加速掉下來），最後「咚」一聲。
                    float dur = d.Kind == DistortKind.Float ? 0.42f : 0.28f;
                    d.FallT += dt;
                    float k = Mathf.Clamp01(d.FallT / dur);
                    d.Weight = d.FallFrom * (1f - k * k);
                    if (k >= 1f)
                    {
                        d.Weight = 0f; d.FallT = -1f;
                        float size = d.Offset.magnitude + d.Euler.magnitude / 60f;
                        Audio?.Play(size > 0.4f ? LanternAudio.Impact : LanternAudio.Drop, Mathf.Clamp(0.25f + size * 0.6f, 0.25f, 0.8f));
                    }
                }
                else if (d.SettledFor > 0f) d.Weight = 0f;
                else d.Weight = dt > 0f ? Mathf.MoveTowards(d.Weight, want, dt * (want < d.Weight ? 0.6f : DistortRiseRate)) : want;

                ApplyDistort(d, time);
            }
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                var f = flakes[i];
                f.t -= dt;
                if (f.t <= 0f || f.go == null) { if (f.go != null) DestroyObj(f.go); flakes.RemoveAt(i); }
                else flakes[i] = f;
            }
        }

        private void ApplyDistort(Distortion d, float time)
        {
            float w = d.Weight * DistortGrowth;
            var e = d.Euler * w;
            var off = d.Offset * w;
            if (d.Kind == DistortKind.Float && d.Weight > 0f)
            {
                // 漂浮：慢慢上下浮、慢慢轉（安靜得有點不對勁）。
                float s = Mathf.Clamp01(d.Weight * 3f);
                off += Vector3.up * Mathf.Sin(time * 0.7f + d.Phase) * d.Bob * s;
                e += new Vector3(Mathf.Sin(time * 0.31f + d.Phase) * 3f, Mathf.Sin(time * 0.17f + d.Phase * 2f) * d.Spin, Mathf.Cos(time * 0.27f + d.Phase) * 3f) * s;
            }
            // 位移用物件自己的方向（房子在世界裡是轉過的），但「往上」永遠是世界的上。
            var yawOnly = Quaternion.Euler(0f, d.BaseRot.eulerAngles.y, 0f);
            var worldOff = yawOnly * new Vector3(off.x, 0f, off.z) + Vector3.up * off.y;
            var q = d.BaseRot * Quaternion.Euler(e) * Quaternion.Inverse(d.BaseRot);
            d.T.SetPositionAndRotation(d.Pivot + q * (d.BasePos - d.Pivot) + worldOff, q * d.BaseRot);
        }

        private void StepFake(Distortion d, float dt, bool on)
        {
            bool show = !d.Gone && DistortFade > 0.5f;
            if (d.T.gameObject.activeSelf != show) d.T.gameObject.SetActive(show);
            if (!show) { d.LitFor = 0f; return; }
            if (d.DissolveT < 0f)
            {
                d.LitFor = d.Lit && on && Rig != null && Rig.On ? d.LitFor + dt : 0f;
                if (d.LitFor < FakeLitSeconds) return;
                // 照出來是假的：碎成白屑。
                d.DissolveT = 0f;
                SpawnFlakes(BoundsOf(d.T));
                Audio?.Play(LanternAudio.Throw, 0.55f);
            }
            d.DissolveT += dt;
            float k = Mathf.Clamp01(d.DissolveT / FakeDissolveSeconds);
            foreach (var m in d.Mats) if (m != null && m.HasProperty(EraseProp)) m.SetFloat(EraseProp, Mathf.Lerp(0.3f, 1f, k));
            if (k >= 1f) { d.Gone = true; d.T.gameObject.SetActive(false); }
        }

        private Material flakeMat;

        private void SpawnFlakes(Bounds b)
        {
            var go = new GameObject("QA_Flakes");
            go.transform.SetParent(World.V2Root, false);
            go.transform.position = b.center;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1f; main.loop = false; main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.95f, 0.94f, 0.9f), new Color(0.82f, 0.82f, 0.8f));
            main.gravityModifier = -0.04f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(b.size.magnitude * 120f, 30f, 160f)) });
            var sh = ps.shape;
            sh.shapeType = ParticleSystemShapeType.Box;
            sh.scale = b.size;
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            if (flakeMat == null)
            {
                var shd = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (shd == null) shd = Shader.Find("Sprites/Default");
                flakeMat = new Material(shd) { name = "QA_FlakeMat", hideFlags = HideFlags.DontSave };
                if (flakeMat.HasProperty("_BaseColor")) flakeMat.SetColor("_BaseColor", Color.white);
            }
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = flakeMat;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
            flakes.Add((go, 3f));
        }

        /// <summary>測試用：讓某一件假的東西像被照到一樣碎掉。</summary>
        public void RevealFakeForTest(Distortion d) { if (d != null && d.Kind == DistortKind.Fake && d.DissolveT < 0f) { d.LitFor = FakeLitSeconds; d.DissolveT = 0f; } }

        private static void DestroyObj(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o);
        }

        private void OnDestroyDistortion()
        {
            foreach (var o in distortOwned) if (o != null) DestroyObj(o);
            distortOwned.Clear();
            if (flakeMat != null) DestroyObj(flakeMat);
        }
    }
}
