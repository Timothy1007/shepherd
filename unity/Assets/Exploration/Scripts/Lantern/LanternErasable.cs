using System.Collections.Generic;
using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 會被抹除的東西（Case01：失序＝抹除，docs/design/SHEPHERD_IDENTITY_AND_CASE_LAYERS_2026-12-08.md §3.4）。
    /// 只用在「和艾琳有關的東西」上；房子本身不會被抹除。
    /// Progress 0～1：
    ///   0～0.3 褪色——先失去「意義」（字跡、照片、花紋變成一片平的顏色）；
    ///   0.3～0.8 剝落——形狀一塊一塊缺掉（shader 的雜訊溶解），缺口邊緣是紙灰色；
    ///   0.8～1 殘影——只剩一點點，碰不到；
    ///   1 空白——不見了，留下一塊「空白的痕跡」（地板上椅子的淺色印子、牆上掛過畫框的乾淨方塊）。
    /// 提燈照到時：抹除暫停，看起來是完整的記憶樣子，而且碰得到（照 LanternMemory 的規則：光裡的記憶是實的）。
    /// 燈移開：從原本的進度繼續抹，不會一下子消失。
    /// 定（Hold）：暫停一段時間。
    /// 這一版只做「樣子」與暫停規則；失序值、錨定對錯是下一步。
    /// </summary>
    public sealed class LanternErasable : MonoBehaviour
    {
        public string Label = "東西";
        /// <summary>0＝完整，1＝空白。</summary>
        public float Progress;
        /// <summary>每秒抹除多少（失序值之後會乘上倍率）。</summary>
        public float Rate = 1f / 120f;   // 使用者 2026-12-08：兩分鐘才抹完；一開始不容易察覺，探索一陣子才發現「怎麼不見了」
        /// <summary>倍率（之後由失序值決定；QA 可以快轉）。</summary>
        public float RateScale = 1f;
        /// <summary>空白痕跡貼在哪：地板（椅子、拖鞋）或牆上（相框）。</summary>
        public enum MarkKind { Floor, Wall, None }
        public MarkKind Mark = MarkKind.Floor;
        /// <summary>牆上的痕跡朝哪個方向（從牆面指向房間）。</summary>
        public Vector3 WallNormal = Vector3.forward;
        public float HoldTime { get; private set; }
        public bool Lit { get; private set; }
        public bool Erased => Progress >= 1f;
        /// <summary>碰得到嗎：還沒剝落到殘影，或正被燈照著（光裡的記憶是實的）。</summary>
        public bool Solid => Anchored || Progress < 0.8f || Lit;

        public const float BlankStart = 0.3f, RemnantStart = 0.8f;
        private static readonly int EraseId = Shader.PropertyToID("_Erase");
        private readonly List<Material> mats = new List<Material>();
        private readonly List<Collider> cols = new List<Collider>();
        private readonly List<Vector3> probes = new List<Vector3>();
        private Renderer markR;
        private Material markMat;
        private float shown = -1f, markAlpha = 0.2f;
        private bool solidWas = true;

        /// <summary>複製材質（才能單獨抹除這一件）、記下碰撞、做空白痕跡。</summary>
        public void Init(Transform markParent, Material markBase)
        {
            var b = new Bounds(transform.position, Vector3.zero);
            bool any = false;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
                var arr = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null || !arr[i].HasProperty(EraseId)) continue;   // 不是雙態 shader（例如手繪材質）：這一版不抹
                    arr[i] = new Material(arr[i]) { name = arr[i].name + "_Erase", hideFlags = HideFlags.DontSave };
                    mats.Add(arr[i]);
                    changed = true;
                }
                if (changed) r.sharedMaterials = arr;
            }
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (!c.isTrigger) cols.Add(c);
            // 照到的判斷：中心＋上下各一點（照到任何一點就算照到）。
            probes.Add(transform.InverseTransformPoint(b.center));
            probes.Add(transform.InverseTransformPoint(b.center + Vector3.up * b.extents.y * 0.7f));
            probes.Add(transform.InverseTransformPoint(b.center - Vector3.up * b.extents.y * 0.7f));
            if (Mark != MarkKind.None && markBase != null) BuildMark(b, markParent, markBase);
            Apply(true);
        }

        /// <summary>空白的痕跡：比周圍淺一點的乾淨色塊，抹除接近完成時慢慢浮現。</summary>
        private void BuildMark(Bounds b, Transform parent, Material baseMat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = "ErasedMark_" + name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(parent, true);
            markMat = new Material(baseMat) { name = "ErasedMark", hideFlags = HideFlags.DontSave };
            if (markMat.HasProperty("_BaseColor")) markAlpha = markMat.GetColor("_BaseColor").a;
            markR = q.GetComponent<Renderer>();
            markR.sharedMaterial = markMat;
            markR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (Mark == MarkKind.Floor)
            {
                // 地板上的印子：家具底下長年壓著、沒被曬到的那一塊（比腳印範圍略小）。
                q.transform.position = new Vector3(b.center.x, FloorTop(b, parent) + 0.004f, b.center.z);
                q.transform.rotation = Quaternion.Euler(90f, transform.eulerAngles.y, 0f);
                var local = Quaternion.Inverse(Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
                // 用物件自己的方向量腳印大小（旋轉過的東西 AABB 會偏大）。
                var size = MeasureLocalFootprint(local);
                q.transform.localScale = new Vector3(size.x * 0.92f, size.y * 0.92f, 1f);
            }
            else
            {
                var n = WallNormal.normalized;
                q.transform.position = b.center - n * (Vector3.Dot(b.extents, new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z))) - 0.003f);
                q.transform.rotation = Quaternion.LookRotation(-n, Vector3.up);
                float w = Mathf.Abs(n.x) > 0.5f ? b.size.z : b.size.x;
                q.transform.localScale = new Vector3(w * 1.02f, b.size.y * 1.02f, 1f);
            }
        }

        /// <summary>腳底下最上面那一層（地毯沒有碰撞，所以用畫面上的方塊找）：痕跡要貼在地毯上，不是被地毯蓋住。</summary>
        private float FloorTop(Bounds b, Transform root)
        {
            float top = b.min.y;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(transform) || r == markR) continue;
                var rb = r.bounds;
                if (rb.max.y < b.min.y - 0.01f || rb.max.y > b.min.y + 0.06f || rb.size.y > 0.08f) continue;
                if (b.center.x < rb.min.x || b.center.x > rb.max.x || b.center.z < rb.min.z || b.center.z > rb.max.z) continue;
                top = Mathf.Max(top, rb.max.y);
            }
            return top;
        }

        private Vector2 MeasureLocalFootprint(Quaternion toLocal)
        {
            Vector2 mn = new Vector2(float.MaxValue, float.MaxValue), mx = -mn;
            foreach (var mf in GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var w = toLocal * (mf.transform.TransformPoint(c) - transform.position);
                    mn = Vector2.Min(mn, new Vector2(w.x, w.z)); mx = Vector2.Max(mx, new Vector2(w.x, w.z));
                }
            }
            return mn.x > mx.x ? new Vector2(0.4f, 0.4f) : mx - mn;
        }

        /// <summary>已經錨定：永遠不再被抹除，看起來是真實的樣子（之後再加使用痕跡）。</summary>
        public bool Anchored { get; private set; }
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private readonly Dictionary<Material, float> origMode = new Dictionary<Material, float>();

        /// <summary>錨定（這一版不分對錯）：抹除歸零、永遠顯示真實、碰得到、空白痕跡收起來。</summary>
        public void Anchor()
        {
            if (Anchored) return;
            Anchored = true;
            Progress = 0f;
            origMode.Clear();
            foreach (var m in mats) if (m != null && m.HasProperty(ModeId)) origMode[m] = m.GetFloat(ModeId);
            foreach (var m in mats) if (m != null && m.HasProperty(ModeId)) m.SetFloat(ModeId, (float)LanternReveal.Mode.AlwaysReal);
            Apply(true);
        }

        public void Hold(float seconds) { HoldTime = Mathf.Max(HoldTime, seconds); }

        public void ResetProgress(float p)
        {
            if (Anchored)
            {
                Anchored = false;
                foreach (var kv in origMode) if (kv.Key != null) kv.Key.SetFloat(ModeId, kv.Value);
            }
            Progress = Mathf.Clamp01(p); Apply(true);
        }

        public void Step(float dt)
        {
            bool lit = false;
            foreach (var p in probes) if (LanternReveal.IsReal(transform.TransformPoint(p))) { lit = true; break; }
            Lit = lit;
            if (Anchored) { Apply(false); return; }
            if (HoldTime > 0f) HoldTime = Mathf.Max(0f, HoldTime - dt);
            if (!lit && HoldTime <= 0f && Progress < 1f) Progress = Mathf.Min(1f, Progress + Rate * RateScale * dt);
            Apply(false);
        }

        private void Apply(bool force)
        {
            if (force || Mathf.Abs(shown - Progress) > 0.002f)
            {
                foreach (var m in mats) if (m != null) m.SetFloat(EraseId, Progress);
                shown = Progress;
            }
            bool solid = Solid;
            if (force || solid != solidWas)
            {
                foreach (var c in cols) if (c != null) c.enabled = solid;
                solidWas = solid;
            }
            if (markR != null)
            {
                // 空白痕跡：0.75 之後才開始浮現，完全抹除時最明顯；燈照著時（記憶回來）淡一點。
                float a = Mathf.InverseLerp(0.75f, 1f, Progress) * (Lit ? 0.35f : 1f) * (Mark == MarkKind.Wall ? 0.5f : 1f);
                markR.enabled = a > 0.01f;
                if (markR.enabled && markMat.HasProperty("_BaseColor"))
                {
                    var c = markMat.GetColor("_BaseColor"); c.a = a * markAlpha; markMat.SetColor("_BaseColor", c);
                }
            }
        }

        private void OnDestroy()
        {
            foreach (var m in mats) if (m != null) Object.DestroyImmediate(m);
            if (markMat != null) Object.DestroyImmediate(markMat);
            if (markR != null) Object.DestroyImmediate(markR.gameObject);
        }
    }
}
