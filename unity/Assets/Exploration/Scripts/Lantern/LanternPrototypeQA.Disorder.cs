using System.Collections.Generic;
using Shepherd.Battle.UI.Arena;
using UnityEngine;
using UnityEngine.UI;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 失序值＋漂流瓶＋回溯點（2026-12-08；使用者試玩確認後併入正式遊戲，和抹除一樣從進屋門封住後開始）。
    /// - 失序 0～100：待在異域裡慢慢上升，提燈關著上升得更快；錨定成功大幅下降；站在回溯點旁邊慢慢下降。
    /// - 30% 起畫面邊緣開始泛白（世界從邊緣被抹掉）。
    /// - 100%：不是 Game Over。畫面被抹白，回到最近一個回溯點，失序降到 50%；被抹掉的東西維持被抹掉。
    /// - 回溯點：一開始只有店門口的漂流瓶；每錨定回一件東西，那件東西旁邊就是新的回溯點（周圍一小圈暖光）。
    ///   使用者 2026-12-08：不會有「整間房間穩定、整棟亮起來」，回溯點跟著「你守住的那件東西」。
    /// 錨定這一版不分對錯（照著燈按 E）；對／錯是下一步的餐桌謎題。
    /// 試玩鍵：-（減號）＝失序 +25。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        public const float DisorderRate = 100f / 400f;      // 提燈開著：約 6～7 分鐘滿
        public const float DisorderDarkScale = 3f;           // 提燈關著：快三倍
        public const float DisorderRestRate = 2.5f;          // 回溯點旁邊每秒下降
        public const float DisorderAnchorDrop = 20f;         // 錨定成功
        public const float DisorderAfterReturn = 50f;
        public const float CheckpointRadius = 1.6f;

        /// <summary>
        /// 每次進入異域只帶 3 個錨（使用者 2026-12-08：不能看到消失的就全部錨定，要有選擇）。
        /// 用掉就沒了：被抹白回到回溯點不會補，只有重新進來才補滿。之後錨定還要有「證據」（對／錯），那才是真正的門檻。
        /// </summary>
        public const int AnchorsPerRun = 3;
        public int AnchorsLeft { get; private set; } = AnchorsPerRun;
        /// <summary>
        /// 使用者 2026-12-09：拿掉「3 個錨」，改成花燈火——整個遊戲只有一個資源（燈）：照路、照出假的東西、錨定記憶都從這裡出。
        /// 耗電關掉時（只有自動測試）才回到舊的 3 個錨。
        /// </summary>
        public bool AnchorPaysEnergy => EnergyEnabled && Rig != null && Rig.Energy != null;
        public const float AnchorEnergyCost = 0.25f;
        /// <summary>這一輪錨定了幾次（看「會不會太頻繁」用）。</summary>
        public int AnchorsUsed { get; private set; }
        public float Disorder { get; private set; }
        public sealed class Checkpoint { public string Label; public Vector3 Pos; public float Yaw; public Transform Visual; public bool NoRest; }
        public readonly List<Checkpoint> Checkpoints = new List<Checkpoint>();
        public Checkpoint LastCheckpoint => Checkpoints.Count > 0 ? Checkpoints[Checkpoints.Count - 1] : null;
        public bool Returning => whiteT >= 0f;

        private float whiteT = -1f;
        private bool teleported;
        private GameObject disorderUi;
        private Image vignette, whiteout;
        private Text disorderText;
        private Material ringMat;
        private Texture2D ringTex, vignetteTex;
        private readonly List<Object> disorderOwned = new List<Object>();

        private void SetupDisorder(bool play)
        {
            Disorder = 0f; whiteT = -1f; Checkpoints.Clear(); AnchorsLeft = AnchorsPerRun; AnchorsUsed = 0;
            if (!ErasureEnabled || World == null) return;
            BuildDriftBottle();
            foreach (var e in Erasables)
            {
                var us = e.gameObject.AddComponent<LanternUsable>();
                var ee = e;
                us.Label = e.Label;
                us.PromptFn = () => ee.Anchored ? "（已經錨定：" + ee.Label + "）"
                    : AnchorPaysEnergy ? (!ee.Lit ? "（要用提燈照著才能錨定）"
                        : Energy.Value + 1e-4f < AnchorEnergyCost ? "（燈火不夠，錨不住" + ee.Label + "）"
                        : "E 錨定" + ee.Label + "（用掉一截燈火）")
                    : AnchorsLeft <= 0 ? "（錨用完了）"
                    : ee.Lit ? "E 錨定" + ee.Label + "（剩 " + AnchorsLeft + " 個錨）" : "（要用提燈照著才能錨定）";
                us.OnUse = () => AnchorErasable(ee);
            }
            if (play && disorderUi == null) BuildDisorderUi();
            UpdateDisorderUi();
        }

        /// <summary>
        /// 漂流瓶：店門口進來的地方，一開始唯一的回溯點。
        /// 使用者 2026-12-09：漂流瓶是一個「錨點的概念」，不要真的擺一個瓶子在地上——只記住位置，被抹白回來時用字幕說回到哪裡。
        /// 地上沒有東西，所以這裡也不是「站旁邊失序會降」的休息點（只有錨定回來的東西有那圈暖光、可以休息）。
        /// </summary>
        private void BuildDriftBottle()
        {
            Transform shop;
            if (!World.Marks.TryGetValue("V2Shop", out shop)) return;
            var f = shop.forward;
            Checkpoints.Add(new Checkpoint { Label = "漂流瓶", Pos = shop.position, Yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, Visual = null, NoRest = true });
        }

        private T Own<T>(T o) where T : Object { disorderOwned.Add(o); return o; }

        /// <summary>回溯點的一小圈暖光（地上的光暈＋一盞很弱的暖燈）。</summary>
        private Transform MakeRing(Vector3 at, string name)
        {
            if (ringMat == null)
            {
                ringTex = Own(new Texture2D(128, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "QA_RingTex" });
                for (int y = 0; y < 128; y++)
                    for (int x = 0; x < 128; x++)
                    {
                        float d = new Vector2(x - 63.5f, y - 63.5f).magnitude / 63.5f;
                        float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * 0.9f;
                        ringTex.SetPixel(x, y, new Color(1f, 0.82f, 0.55f, a));
                    }
                ringTex.Apply();
                ringMat = Own(new Material(LanternReveal.Additive) { name = "QA_RingMat" });
                ringMat.SetTexture("_BaseMap", ringTex);
                ringMat.SetColor("_BaseColor", new Color(1f, 0.85f, 0.6f, 0.35f));
            }
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            q.name = name;
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.transform.SetParent(World.V2Root, true);
            q.transform.position = new Vector3(at.x, at.y + 0.015f, at.z);
            q.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            q.transform.localScale = Vector3.one * CheckpointRadius * 2f;
            var r = q.GetComponent<Renderer>();
            r.sharedMaterial = ringMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var lg = new GameObject("Glow").AddComponent<Light>();
            lg.transform.SetParent(q.transform, false);
            lg.transform.position = q.transform.position + Vector3.up * 0.5f;
            lg.type = LightType.Point; lg.range = 2.2f; lg.intensity = 0.6f; lg.color = new Color(1f, 0.8f, 0.55f);
            lg.shadows = LightShadows.None;
            return q.transform;
        }

        /// <summary>錨定一件東西：永遠不再被抹除、失序下降、旁邊變成新的回溯點。</summary>
        public bool AnchorErasable(LanternErasable e)
        {
            if (e == null || e.Anchored || !e.Lit) return false;
            if (AnchorPaysEnergy)
            {
                if (!Energy.Spend(AnchorEnergyCost)) { Flow?.ShowToast("（燈火不夠，錨不住" + e.Label + "）", 2f); return false; }
                AnchorsUsed++;
                Rig.ShowLantern(1.8f);   // 看得到燈暗了一截
            }
            else
            {
                if (AnchorsLeft <= 0) return false;
                AnchorsLeft--;
            }
            e.Anchor();
            Disorder = Mathf.Max(0f, Disorder - DisorderAnchorDrop);
            // 回溯點：這件東西旁邊、朝玩家那一側的地板（回來時面向它）。
            var c = e.transform.position;
            var toPlayer = Player != null ? Player.transform.position - c : Vector3.back;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude < 0.01f) toPlayer = Vector3.back;
            var spot = c + toPlayer.normalized * 0.8f;
            spot.y = Player != null ? Player.transform.position.y : c.y;
            var look = c - spot;
            Checkpoints.Add(new Checkpoint { Label = e.Label, Pos = spot, Yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, Visual = MakeRing(new Vector3(c.x, spot.y, c.z), "QA_AnchorRing_" + e.name) });
            Flow?.ShowToast(AnchorPaysEnergy ? "（" + e.Label + "錨定了。燈火暗了一截；待在這圈暖光旁可以慢慢補回來）"
                : "（" + e.Label + "錨定了。這裡成了新的回溯點。還剩 " + AnchorsLeft + " 個錨）", 2.5f);
            return true;
        }

        private void StepDisorder(float dt)
        {
            if (!ErasureEnabled || Player == null) return;
            if (!ErasureActive) { if (Disorder > 0f || Returning) { Disorder = 0f; whiteT = -1f; } UpdateDisorderUi(); return; }   // 還在街上：不累積
            if (Application.isPlaying && Input.GetKeyDown(KeyCode.Minus)) { Disorder = Mathf.Min(100f, Disorder + 25f); Flow?.ShowToast("（失序 +25）", 1.2f); }
            if (Returning) { StepReturn(dt); UpdateDisorderUi(); return; }
            var p = Player.transform.position;
            bool resting = false;
            foreach (var cp in Checkpoints)
            {
                if (cp.NoRest) continue;
                var v =(cp.Visual != null ? cp.Visual.position : cp.Pos) - p; v.y = 0f;
                if (v.magnitude < CheckpointRadius) { resting = true; break; }
            }
            if (resting) Disorder = Mathf.Max(0f, Disorder - DisorderRestRate * dt);
            else Disorder = Mathf.Min(100f, Disorder + DisorderRate * (Rig != null && Rig.On ? 1f : DisorderDarkScale) * (EraseFast ? 6f : 1f) * dt);
            if (Disorder >= 100f) { whiteT = 0f; teleported = false; }
            UpdateDisorderUi();
        }

        /// <summary>被抹白：1.2 秒變白 → 回到回溯點、失序 50% → 停 0.5 秒 → 1.5 秒退白。</summary>
        private void StepReturn(float dt)
        {
            whiteT += dt;
            if (!teleported && whiteT >= 1.2f)
            {
                teleported = true;
                var cp = LastCheckpoint;
                if (cp != null) ReturnTo(cp);
                Disorder = DisorderAfterReturn;
            }
            if (whiteT >= 3.2f) whiteT = -1f;
        }

        public float WhiteAmount => whiteT < 0f ? 0f : whiteT < 1.2f ? whiteT / 1.2f : whiteT < 1.7f ? 1f : Mathf.Clamp01(1f - (whiteT - 1.7f) / 1.5f);

        private void ReturnTo(Checkpoint cp)
        {
            Actions.DropHeld(false);
            Actions.ReturnCarried();
            if (V2 != null && V2.Seated) V2.StandUp();
            CancelHomeSeat();
            seatAnim = 1f;
            Player.Teleport(cp.Pos, cp.Yaw, 0f);
            Rig.Snap();
            Flow?.ShowToast(cp.NoRest ? "（……回過神來，回到了漂流瓶帶你進來的地方：店門口）" : "（……回過神來，人在" + cp.Label + "旁邊）", 3f);
        }

        /// <summary>QA 用：直接觸發 100%（測試與截圖）。</summary>
        public void ForceDisorderFull() { Disorder = 100f; whiteT = 0f; teleported = false; }

        private void BuildDisorderUi()
        {
            disorderUi = new GameObject("QA_DisorderUI");
            disorderUi.transform.SetParent(transform, false);
            var canvas = disorderUi.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = disorderUi.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            // 邊緣泛白：中間透明、四周紙白（中心距離 0.55 起漸變）。
            vignetteTex = Own(new Texture2D(256, 144, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "QA_Vignette" });
            for (int y = 0; y < 144; y++)
                for (int x = 0; x < 256; x++)
                {
                    float dx = (x / 255f - 0.5f) * 2f, dy = (y / 143f - 0.5f) * 2f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                    vignetteTex.SetPixel(x, y, new Color(0.93f, 0.92f, 0.88f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d))));
                }
            vignetteTex.Apply();
            vignette = FullImage("Vignette", Color.clear);
            vignette.sprite = Own(Sprite.Create(vignetteTex, new Rect(0, 0, 256, 144), new Vector2(0.5f, 0.5f)));
            whiteout = FullImage("Whiteout", new Color(0.95f, 0.94f, 0.91f, 0f));
            var txtGo = new GameObject("DisorderText");
            txtGo.transform.SetParent(disorderUi.transform, false);
            disorderText = txtGo.AddComponent<Text>();
            disorderText.font = LanternFonts.UI;
            disorderText.fontSize = 18;
            disorderText.alignment = TextAnchor.LowerLeft;
            disorderText.color = new Color(1f, 1f, 1f, 0.6f);
            var rt = disorderText.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(24, 90);
            rt.sizeDelta = new Vector2(700, 30);
            disorderText.enabled = false;   // 使用者 2026-12-09：換成左下角的菱形圖示（Hud.cs）；文字讀數留著給除錯
        }

        private Image FullImage(string n, Color c)
        {
            var go = new GameObject(n);
            go.transform.SetParent(disorderUi.transform, false);
            var img = go.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        private void UpdateDisorderUi()
        {
            if (disorderUi == null) return;
            bool show = ErasureActive;
            if (disorderUi.activeSelf != show) disorderUi.SetActive(show);
            if (!show) return;
            vignette.color = new Color(1f, 1f, 1f, Mathf.InverseLerp(30f, 100f, Disorder) * 0.9f);
            whiteout.color = new Color(0.95f, 0.94f, 0.91f, WhiteAmount);
            var cp = LastCheckpoint;
            // 使用者 2026-12-09：燈和錨的 UI 要重做——能量看燈本身、錨不再有數量，畫面上只剩失序的試玩讀數（之後也會換掉）。
            disorderText.text = "失序 " + Mathf.RoundToInt(Disorder) + "%" + (AnchorPaysEnergy ? "" : "　錨 " + AnchorsLeft + "/" + AnchorsPerRun) + "　回溯點：" + (cp != null ? cp.Label : "—");
        }

        private void ResetDisorder()
        {
            Disorder = 0f; whiteT = -1f; AnchorsLeft = AnchorsPerRun; AnchorsUsed = 0;
            for (int i = Checkpoints.Count - 1; i >= 1; i--) { if (Checkpoints[i].Visual != null) { if (Application.isPlaying) Object.Destroy(Checkpoints[i].Visual.gameObject); else Object.DestroyImmediate(Checkpoints[i].Visual.gameObject); } Checkpoints.RemoveAt(i); }
        }

        private void OnDestroyDisorder()
        {
            foreach (var o in disorderOwned) if (o != null) Object.DestroyImmediate(o);
            disorderOwned.Clear();
            if (disorderUi != null) Object.DestroyImmediate(disorderUi);
        }
    }
}
