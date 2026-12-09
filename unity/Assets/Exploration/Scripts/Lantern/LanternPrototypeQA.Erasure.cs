using System.Collections.Generic;
using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 抹除（2026-12-08，docs/design/SHEPHERD_IDENTITY_AND_CASE_LAYERS_2026-12-08.md §3.4）：
    /// 幾件和艾琳有關的東西從不同進度開始慢慢被抹掉；舉燈照著會暫停、看到完整的記憶樣子。
    /// 2026-12-08 使用者試玩確認後併入正式遊戲：進屋、身後的門封住（World.V2Sealed）那一刻才開始；街上不算。
    /// 測試鍵：Backspace＝全部回到起始進度；=（等號）＝快轉 ×6 開／關。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        /// <summary>抹除系統開關（正式遊戲開著；只給自動測試關掉用）。</summary>
        [System.NonSerialized] public bool ErasureEnabled = true;
        /// <summary>現在正在抹除嗎：進屋門封住之後。</summary>
        public bool ErasureActive => ErasureEnabled && World != null && World.V2Sealed;
        public readonly List<LanternErasable> Erasables = new List<LanternErasable>();
        public bool EraseFast { get; private set; }
        private readonly List<float> eraseStart = new List<float>();
        private Material erasedMarkMat;

        /// <summary>QA 裡會被抹除的東西：名稱、起始進度、空白痕跡貼在哪。</summary>
        private static readonly (string name, float start, LanternErasable.MarkKind mark, string label)[] ErasureTargets =
        {
            // 使用者 2026-12-08：一開始不要讓玩家注意到；全部從「還完整」開始，稍微錯開，探索一陣子才會陸續發現少了東西。
            ("DN_ChairN2", 0.10f, LanternErasable.MarkKind.Floor, "她的椅子"),
            ("DN_ChairS1", 0.00f, LanternErasable.MarkKind.Floor, "餐椅"),
            ("V2DiningPhoto", 0.20f, LanternErasable.MarkKind.Wall, "電視上方的照片"),
            ("DN_Slippers", 0.15f, LanternErasable.MarkKind.Floor, "拖鞋"),
            ("DN_SideTable", 0.05f, LanternErasable.MarkKind.Floor, "小茶几"),
            // 使用者 2026-12-09：抹除的東西太少。加到 10 件，都是和艾琳有關、看得出「少了」的東西。
            ("DN_FamilyFrame", 0.12f, LanternErasable.MarkKind.Wall, "全家福"),
            ("DN_MantelFrame", 0.18f, LanternErasable.MarkKind.None, "壁爐上的小相框"),
            ("DN_FloorPlant", 0.08f, LanternErasable.MarkKind.Floor, "她種的盆栽"),
            ("DN_Award", 0.22f, LanternErasable.MarkKind.Wall, "獎狀"),
            ("DN_SideboardDressing", 0.14f, LanternErasable.MarkKind.None, "碗櫃上的擺設"),
        };

        /// <summary>相框和裡面的照片（鏡框和鏡面）是分開的方塊：照片收到最近的框底下，一起抹除、一起歪。</summary>
        private void GroupFramePhotos()
        {
            var lists = new Dictionary<string, List<Transform>>();
            foreach (var t in World.V2Root.GetComponentsInChildren<Transform>(true))
            {
                if (!lists.TryGetValue(t.name, out var l)) lists[t.name] = l = new List<Transform>();
                l.Add(t);
            }
            foreach (var (fr, ph) in new[] { ("DN_FamilyFrame", "DN_FamilyPhoto"), ("DN_MantelFrame", "DN_MantelPhoto"), ("DN_OvermantelFrame", "DN_OvermantelMirror") })
            {
                if (!lists.TryGetValue(fr, out var frames) || !lists.TryGetValue(ph, out var photos)) continue;
                foreach (var p in photos)
                {
                    if (p.parent != null && p.parent.name == fr) continue;
                    Transform best = null; float bd = 0.3f;
                    foreach (var f in frames) { float d = Vector3.Distance(f.position, p.position); if (d < bd) { bd = d; best = f; } }
                    if (best != null) p.SetParent(best, true);
                }
            }
        }

        /// <summary>沒有碰撞的東西（掛在牆上、擺在架上）：加一個包住它的碰撞，準星才對得到（才能錨定）。</summary>
        private static void EnsureAimCollider(Transform t)
        {
            if (t.GetComponentInChildren<Collider>() != null) return;
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            var bc = t.gameObject.AddComponent<BoxCollider>();
            var ls = t.lossyScale;
            bc.center = t.InverseTransformPoint(b.center);
            var size = t.InverseTransformVector(b.size);
            bc.size = new Vector3(Mathf.Max(Mathf.Abs(size.x), 0.06f / Mathf.Max(ls.x, 1e-4f)), Mathf.Max(Mathf.Abs(size.y), 0.06f / Mathf.Max(ls.y, 1e-4f)), Mathf.Max(Mathf.Abs(size.z), 0.06f / Mathf.Max(ls.z, 1e-4f)));
        }

        private void SetupErasure()
        {
            Erasables.Clear(); eraseStart.Clear();
            // 房子重建時舊的燈／燈罩都沒了：褪色狀態從頭記。
            fadedLights.Clear(); fadedGlow = null; fadedOnWas = false; EraseFast = false;
            if (!ErasureEnabled || World == null) return;
            if (erasedMarkMat == null) erasedMarkMat = MakeErasedMarkMaterial();
            GroupFramePhotos();
            var all = new Dictionary<string, Transform>();
            foreach (var t in World.V2Root.GetComponentsInChildren<Transform>(true)) if (!all.ContainsKey(t.name)) all[t.name] = t;
            foreach (var (n, start, mark, label) in ErasureTargets)
            {
                Transform t;
                if (!all.TryGetValue(n, out t)) continue;
                // 照片的畫面是另一個方塊：收到相框底下，一起被抹除。
                if (n == "V2DiningPhoto")
                {
                    Transform img; if (all.TryGetValue("V2DiningPhotoImg", out img)) img.SetParent(t, true);
                    // 照片原本沒有碰撞：加一個，準星才對得到（才能錨定）。
                    if (t.GetComponent<Collider>() == null) { var bc = t.gameObject.AddComponent<BoxCollider>(); bc.size = new Vector3(1f, 1f, 3f); }
                }
                EnsureAimCollider(t);
                var e = t.gameObject.AddComponent<LanternErasable>();
                e.Label = label;
                e.Mark = mark;
                if (mark == LanternErasable.MarkKind.Wall) e.WallNormal = WallNormalFor(t);
                e.Progress = start;
                e.Init(World.V2Root, erasedMarkMat);
                Erasables.Add(e);
                eraseStart.Add(start);
            }
        }

        /// <summary>掛在牆上的東西：離它最近的牆面朝向（往房間裡）。</summary>
        private static Vector3 WallNormalFor(Transform t)
        {
            var best = Vector3.forward; float bestD = float.MaxValue;
            foreach (var d in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                RaycastHit h;
                if (Physics.Raycast(t.position + d * 0.05f, -d, out h, 0.6f) && h.distance < bestD && h.transform != t && !h.transform.IsChildOf(t)) { bestD = h.distance; best = d; }
            }
            return best;
        }

        private static Material MakeErasedMarkMaterial()
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh != null ? sh : Shader.Find("Sprites/Default")) { name = "ErasedMarkBase", hideFlags = HideFlags.DontSave };
            // 比周圍淺一點的乾淨色塊（半透明）：像家具底下沒被曬到的那一塊。
            m.SetColor("_BaseColor", new Color(0.95f, 0.93f, 0.88f, 0.22f));
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_Smoothness", 0.1f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = 3000;
            return m;
        }

        /// <summary>全部回到起始進度（QA 用）。</summary>
        public void ResetErasure()
        {
            for (int i = 0; i < Erasables.Count; i++) if (Erasables[i] != null) Erasables[i].ResetProgress(eraseStart[i]);
            ResetDisorder();
        }

        private void StepErasure(float dt)
        {
            if (!ErasureActive || Erasables.Count == 0) return;
            if (Application.isPlaying)
            {
                if (Input.GetKeyDown(KeyCode.Backspace)) { ResetErasure(); Flow?.ShowToast("（抹除回到起始進度）", 1.5f); }
                if (Input.GetKeyDown(KeyCode.Equals)) { EraseFast = !EraseFast; Flow?.ShowToast(EraseFast ? "（抹除快轉 ×6）" : "（抹除正常速度）", 1.5f); }
            }
            foreach (var e in Erasables)
            {
                if (e == null) continue;
                e.RateScale = EraseFast ? 6f : 1f;
                e.Step(dt);
            }
        }

        /// <summary>
        /// 褪色氛圍（使用者 2026-12-08：現在褪色和正常只差燈光顏色、太亮；要比之前全黑那版亮一點，但看不到全景）。
        /// 褪色＝記憶正在褪去：整體壓暗、遠處被灰霧吃掉（大約 5～6 m 後就看不清），屋裡的燈也變弱。
        /// 只有提燈照到的地方是清楚、有顏色的；錨定回來的東西永遠有顏色。
        /// QA 用 0 鍵切換新舊比較。
        /// </summary>
        public bool FadedMood = true;
        public const float FadedAmbientScale = 0.26f, FadedSunScale = 0.17f, FadedLampScale = 0.3f, FadedFogDensity = 0.2f;   // 使用者 2026-12-08：再暗 10～15%
        /// <summary>家裡的暖燈在褪色態幾乎不亮（暖色只屬於提燈和錨定回來的東西）。</summary>
        public const float FadedStaticLampScale = 0f;   // 燈泡就在燈罩裡，就算調暗還是很亮：褪色時直接熄掉
        private readonly Dictionary<Light, (float intensity, bool enabled)> fadedLights = new Dictionary<Light, (float, bool)>();
        private List<Renderer> fadedGlow;
        private bool fadedOnWas;
        public static readonly Color FadedFog = new Color(0.1f, 0.105f, 0.125f);

        private void ApplyFadedMood(bool indoor)
        {
            if (!ErasureEnabled || World == null) return;
            if (Application.isPlaying && ErasureActive && Input.GetKeyDown(KeyCode.Alpha0)) { FadedMood = !FadedMood; Flow?.ShowToast(FadedMood ? "（褪色氛圍：開）" : "（褪色氛圍：關＝原本的亮度）", 1.5f); }
            bool on = FadedMood && indoor && ErasureActive;
            World.V2LampScale = on ? FadedLampScale : 1f;
            // 只在「進入／離開褪色」那一刻動屋裡的燈（平常不碰，別的系統開關燈不會被這裡蓋掉）。
            if (on != fadedOnWas)
            {
                fadedOnWas = on;
                SetStaticLightsFaded(on);
                SetShadeGlowFaded(on);
            }
            if (!on) return;
            RenderSettings.ambientLight *= FadedAmbientScale;
            if (World.V2Sun != null) World.V2Sun.intensity *= FadedSunScale;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = FadedFog;
            RenderSettings.fogDensity = FadedFogDensity;
        }

        /// <summary>
        /// 客廳／餐廳自己的燈（壁爐兩側壁燈、照壁爐的聚光、吊燈、茶几檯燈）是固定亮度、不歸 World.Tick 管：
        /// 褪色時熄掉（使用者 2026-12-08：「壁爐上面的燈為什麼亮著？」），離開褪色時照原樣還回去。回溯點的暖光（QA_ 開頭）不動。
        /// </summary>
        private void SetStaticLightsFaded(bool on)
        {
            if (World.V2Root == null) return;
            if (on)
            {
                fadedLights.Clear();
                foreach (var l in World.V2Root.GetComponentsInChildren<Light>(true))
                {
                    if (World.AnomalyLights.Contains(l) || l.transform.parent != null && l.transform.parent.name.StartsWith("QA_")) continue;
                    if (l.name.StartsWith(LanternGraybox.NightLightPrefix)) continue;   // 走廊的小夜燈：褪色時才需要它（使用者 2026-12-09）
                    fadedLights[l] = (l.intensity, l.enabled);
                    l.intensity *= FadedStaticLampScale;
                    if (FadedStaticLampScale <= 0f) l.enabled = false;
                }
                return;
            }
            foreach (var kv in fadedLights)
                if (kv.Key != null) { kv.Key.intensity = kv.Value.intensity; kv.Key.enabled = kv.Value.enabled; }
            fadedLights.Clear();
        }

        /// <summary>燈罩本身的自發光（壁燈、吊燈）：褪色時也熄掉，不然看起來還是「燈亮著」。</summary>
        private void SetShadeGlowFaded(bool on)
        {
            if (fadedGlow == null && World.V2Root != null)
            {
                fadedGlow = new List<Renderer>();
                foreach (var t in World.V2Root.GetComponentsInChildren<Transform>(true))
                    if (t.name.StartsWith("DN_Sconce") || t.name.StartsWith("DN_Pendant") && !t.name.Contains("Light") && !t.name.Contains("Down"))
                        fadedGlow.AddRange(t.GetComponentsInChildren<Renderer>(true));
            }
            if (fadedGlow != null)
            {
                foreach (var r in fadedGlow)
                {
                    if (r == null) continue;
                    if (!on) { r.SetPropertyBlock(null); continue; }
                    var m = r.sharedMaterial;
                    if (m == null || !m.HasProperty("_EmissionColor")) continue;
                    var mpb = new MaterialPropertyBlock();
                    mpb.SetColor("_EmissionColor", m.GetColor("_EmissionColor") * FadedStaticLampScale);
                    if (m.HasProperty("_AnomalyEmission")) mpb.SetColor("_AnomalyEmission", m.GetColor("_AnomalyEmission") * FadedStaticLampScale);
                    r.SetPropertyBlock(mpb);
                }
            }
        }

        private void OnDestroyErasure()
        {
            if (erasedMarkMat != null) Object.DestroyImmediate(erasedMarkMat);
        }
    }
}
