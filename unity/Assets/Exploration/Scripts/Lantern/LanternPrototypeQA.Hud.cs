using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 新的畫面圖示（使用者 2026-12-09：「燈的能量太不明顯，還是要做 UI；舊 UI 拿掉；失序也要一個圖示，一個是滿到 0、一個是 0 到滿，失序先用菱形」）。
    /// 左下角兩個圖示，都沒有底板、沒有文字框：
    ///   提燈：燈的剪影，玻璃裡的火光由下往上填滿＝燈火剩多少（滿 → 0）；玻璃上一條細線標出「關燈自然恢復只到這裡」（餘燼）。
    ///   菱形：失序由下往上填滿（0 → 滿）；越接近滿越白、85% 以上輕輕脈動。
    /// 能量突然變化（錨定花掉、記憶補滿）時圖示輕輕彈一下。自己一張畫布，排在失序泛白的上面；泛白時數字與外框改深色。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        private RectTransform lanternIcon, diamondIcon;
        private Image lanternFill, lanternGlassBack, lanternFrame, lanternEmberTick, diamondFill, diamondBack, diamondFrame;
        private Text lanternPct, disorderPct;
        private float hudEnergyWas = -1f, lanternPunch, diamondPunch, hudDisorderWas = -1f;
        private readonly List<Object> hudOwned = new List<Object>();
        private GameObject hudCanvas;
        // 玻璃在提燈圖裡的上下範圍（填滿量要換算到這一段）。
        private const float GlassV0 = 0.21f, GlassV1 = 0.73f, DiamondV0 = 0.1f, DiamondV1 = 0.9f;

        public bool LanternHudVisible => lanternIcon != null && lanternIcon.gameObject.activeSelf;
        public bool DisorderHudVisible => diamondIcon != null && diamondIcon.gameObject.activeSelf;
        /// <summary>測試用：圖示目前顯示的填滿量（0～1）。</summary>
        public float LanternHudFill => lanternFill == null ? -1f : Mathf.InverseLerp(GlassV0, GlassV1, lanternFill.fillAmount);
        public float DisorderHudFill => diamondFill == null ? -1f : Mathf.InverseLerp(DiamondV0, DiamondV1, diamondFill.fillAmount);

        private void BuildHud()
        {
            // 自己一張畫布，排在失序的泛白（sortingOrder 50）上面，否則失序越高圖示越被白霧蓋掉。
            hudCanvas = new GameObject("LanternHUD");
            hudCanvas.transform.SetParent(transform, false);
            var cv = hudCanvas.AddComponent<Canvas>();
            cv.renderMode = RenderMode.ScreenSpaceOverlay;
            cv.sortingOrder = 60;
            var sc = hudCanvas.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);

            var lanternFrameTex = HudTex(96, 144, (u, v) => LanternShape(u, v, false));
            var lanternGlassTex = HudTex(96, 144, (u, v) => LanternShape(u, v, true));
            lanternIcon = new GameObject("HUD_Lantern").AddComponent<RectTransform>();
            lanternIcon.SetParent(hudCanvas.transform, false);
            lanternIcon.anchorMin = lanternIcon.anchorMax = lanternIcon.pivot = new Vector2(0f, 0f);
            lanternIcon.anchoredPosition = new Vector2(34f, 46f);
            lanternIcon.sizeDelta = new Vector2(70f, 105f);
            lanternGlassBack = HudImage("GlassBack", lanternIcon, lanternGlassTex, new Color(0.07f, 0.06f, 0.05f, 0.6f));
            lanternFill = HudImage("GlassFill", lanternIcon, lanternGlassTex, new Color(1f, 0.74f, 0.34f, 0.95f));
            lanternFill.type = Image.Type.Filled;
            lanternFill.fillMethod = Image.FillMethod.Vertical;
            lanternFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            lanternFrame = HudImage("Frame", lanternIcon, lanternFrameTex, new Color(0.93f, 0.85f, 0.7f, 0.9f));
            // 餘燼線：關燈自然恢復只到這裡。
            lanternEmberTick = new GameObject("EmberTick").AddComponent<Image>();
            lanternEmberTick.transform.SetParent(lanternIcon, false);
            lanternEmberTick.raycastTarget = false;
            lanternEmberTick.color = new Color(1f, 0.95f, 0.85f, 0.45f);
            var et = lanternEmberTick.rectTransform;
            et.anchorMin = new Vector2(0.27f, 0f); et.anchorMax = new Vector2(0.73f, 0f);
            et.pivot = new Vector2(0.5f, 0.5f);
            et.sizeDelta = new Vector2(0f, 1.5f);
            lanternPct = HudText("LanternPct", new Vector2(110f, 80f));

            var diamondFrameTex = HudTex(96, 96, (u, v) => DiamondShape(u, v, false));
            var diamondInnerTex = HudTex(96, 96, (u, v) => DiamondShape(u, v, true));
            diamondIcon = new GameObject("HUD_Disorder").AddComponent<RectTransform>();
            diamondIcon.SetParent(hudCanvas.transform, false);
            diamondIcon.anchorMin = diamondIcon.anchorMax = diamondIcon.pivot = new Vector2(0f, 0f);
            diamondIcon.anchoredPosition = new Vector2(180f, 60f);
            diamondIcon.sizeDelta = new Vector2(72f, 72f);
            diamondBack = HudImage("Back", diamondIcon, diamondInnerTex, new Color(0.07f, 0.07f, 0.09f, 0.5f));
            diamondFill = HudImage("Fill", diamondIcon, diamondInnerTex, new Color(0.95f, 0.94f, 0.9f, 0.9f));
            diamondFill.type = Image.Type.Filled;
            diamondFill.fillMethod = Image.FillMethod.Vertical;
            diamondFill.fillOrigin = (int)Image.OriginVertical.Bottom;
            diamondFrame = HudImage("Frame", diamondIcon, diamondFrameTex, new Color(0.9f, 0.9f, 0.88f, 0.85f));
            disorderPct = HudText("DisorderPct", new Vector2(260f, 80f));
            lanternIcon.gameObject.SetActive(false);
            diamondIcon.gameObject.SetActive(false);
            lanternPct.enabled = disorderPct.enabled = false;
        }

        private Image HudImage(string name, RectTransform parent, Texture2D tex, Color c)
        {
            var img = new GameObject(name).AddComponent<Image>();
            img.transform.SetParent(parent, false);
            img.raycastTarget = false;
            img.sprite = HudOwn(Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f)));
            img.color = c;
            var rt = img.rectTransform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return img;
        }

        /// <summary>圖示旁邊的小數字（沒有底、沒有陰影）。</summary>
        private Text HudText(string name, Vector2 pos)
        {
            var t = new GameObject(name).AddComponent<Text>();
            t.transform.SetParent(hudCanvas.transform, false);
            t.font = LanternFonts.UI;
            t.fontSize = 20;
            t.alignment = TextAnchor.MiddleLeft;
            t.raycastTarget = false;
            t.color = new Color(1f, 0.96f, 0.9f, 0.75f);
            var rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(80f, 30f);
            return t;
        }

        private T HudOwn<T>(T o) where T : Object { hudOwned.Add(o); return o; }

        /// <summary>用形狀函式畫一張白色遮罩貼圖（3×3 超取樣，邊緣平滑）。</summary>
        private Texture2D HudTex(int w, int h, System.Func<float, float, bool> inside)
        {
            var tex = HudOwn(new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "HUD_Tex" });
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int n = 0;
                    for (int sy = 0; sy < 3; sy++)
                        for (int sx = 0; sx < 3; sx++)
                            if (inside((x + (sx + 0.5f) / 3f) / w, (y + (sy + 0.5f) / 3f) / h)) n++;
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(n * 255 / 9));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>提燈剪影（u 右、v 上，0～1）。glass＝只要玻璃那一塊；否則＝燈框、提把、燈帽、底座。</summary>
        private static bool LanternShape(float u, float v, bool glass)
        {
            bool inGlass = u > 0.27f && u < 0.73f && v > GlassV0 && v < GlassV1;
            if (glass) return inGlass;
            // 中間一根細框條（畫在火光上面）
            if (inGlass) return Mathf.Abs(u - 0.5f) < 0.018f;
            // 燈身外框
            if (u > 0.2f && u < 0.8f && v > 0.16f && v < 0.78f) return true;
            // 燈帽（梯形）＋頂上的小鈕
            if (v >= 0.78f && v < 0.87f) { float half = Mathf.Lerp(0.32f, 0.17f, (v - 0.78f) / 0.09f); if (Mathf.Abs(u - 0.5f) < half) return true; }
            if (v >= 0.87f && v < 0.91f && Mathf.Abs(u - 0.5f) < 0.06f) return true;
            // 提把：上半個橢圓環
            if (v >= 0.86f)
            {
                float dx = (u - 0.5f) / 0.24f, dy = (v - 0.86f) / 0.12f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 0.78f && r < 1f) return true;
            }
            // 底座＋腳
            if (v > 0.09f && v <= 0.16f && Mathf.Abs(u - 0.5f) < 0.36f) return true;
            if (v > 0.04f && v <= 0.09f && Mathf.Abs(u - 0.5f) < 0.26f) return true;
            return false;
        }

        /// <summary>菱形：inner＝裡面填色的部分；否則＝外框。</summary>
        private static bool DiamondShape(float u, float v, bool inner)
        {
            float d = Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f);
            return inner ? d < 0.4f : d < 0.48f && d >= 0.42f;
        }

        private void UpdateHud(float dt)
        {
            if (lanternIcon == null) return;
            var p = Player != null ? Player.transform.position : Vector3.zero;
            bool formal = World != null && !World.InAbilitySpace(p);   // 能力測試場（N／M）以外都算正式遊戲
            bool showLantern = formal && Rig.Energy != null && Inspecting == null;
            if (lanternIcon.gameObject.activeSelf != showLantern) lanternIcon.gameObject.SetActive(showLantern);
            lanternPct.enabled = showLantern;
            float time = Time.unscaledTime;
            // 失序高時左下角泛白：數字和外框改用深色，才看得清楚（不加底板、不加陰影）。
            float wash = ErasureActive ? Mathf.InverseLerp(30f, 100f, Disorder) * 0.9f : 0f;
            float inkK = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.4f, wash));
            lanternPct.color = disorderPct.color = Color.Lerp(new Color(1f, 0.96f, 0.9f, 0.8f), new Color(0.16f, 0.12f, 0.1f, 0.9f), inkK);
            lanternFrame.color = Color.Lerp(new Color(0.93f, 0.85f, 0.7f, 0.9f), new Color(0.22f, 0.17f, 0.13f, 0.95f), inkK);
            diamondFrame.color = Color.Lerp(new Color(0.9f, 0.9f, 0.88f, 0.85f), new Color(0.2f, 0.18f, 0.2f, 0.95f), inkK);
            if (showLantern)
            {
                float e = Energy.Value;
                if (hudEnergyWas >= 0f && Mathf.Abs(e - hudEnergyWas) > 0.03f) lanternPunch = 1f;   // 錨定花掉、記憶補滿：彈一下
                hudEnergyWas = e;
                lanternFill.fillAmount = Mathf.Lerp(GlassV0, GlassV1, e);
                // 顏色：滿＝暖橘；偏低轉成暗紅，而且輕輕閃（不刺眼）。
                var warm = new Color(1f, 0.74f, 0.34f, 0.95f);
                var low = new Color(0.92f, 0.36f, 0.22f, 0.95f);
                var c = Color.Lerp(warm, low, Energy.LowBlend);
                if (Energy.Low) c.a *= 0.7f + 0.3f * Mathf.Sin(time * 5f);
                if (!Rig.On) c = Color.Lerp(c, new Color(0.55f, 0.45f, 0.35f, 0.8f), 0.55f);   // 關著：火光收起來、顏色淡一點
                lanternFill.color = c;
                lanternEmberTick.rectTransform.anchoredPosition = new Vector2(0f, lanternIcon.sizeDelta.y * Mathf.Lerp(GlassV0, GlassV1, Energy.EmberCap));
                lanternPct.text = Mathf.RoundToInt(e * 100f) + "%";
                lanternPunch = Mathf.MoveTowards(lanternPunch, 0f, dt * 2.5f);
                lanternIcon.localScale = Vector3.one * (1f + 0.18f * Mathf.Sin(lanternPunch * Mathf.PI));
            }
            else hudEnergyWas = -1f;

            bool showDisorder = ErasureActive && Inspecting == null;
            if (diamondIcon.gameObject.activeSelf != showDisorder) diamondIcon.gameObject.SetActive(showDisorder);
            disorderPct.enabled = showDisorder;
            if (showDisorder)
            {
                float d = Mathf.Clamp01(Disorder / 100f);
                if (hudDisorderWas >= 0f && hudDisorderWas - d > 0.08f) diamondPunch = 1f;   // 錨定、被抹白回來：失序一下子掉下來
                hudDisorderWas = d;
                diamondFill.fillAmount = Mathf.Lerp(DiamondV0, DiamondV1, d);
                var c = Color.Lerp(new Color(0.75f, 0.76f, 0.8f, 0.75f), new Color(1f, 1f, 0.97f, 0.98f), d);
                if (Disorder >= 85f) c.a *= 0.75f + 0.25f * Mathf.Sin(time * 6f);
                diamondFill.color = c;
                disorderPct.text = Mathf.RoundToInt(Disorder) + "%";
                diamondPunch = Mathf.MoveTowards(diamondPunch, 0f, dt * 2.5f);
                diamondIcon.localScale = Vector3.one * (1f + 0.15f * Mathf.Sin(diamondPunch * Mathf.PI));
            }
            else hudDisorderWas = -1f;
        }

        private void OnDestroyHud()
        {
            foreach (var o in hudOwned) if (o != null) Object.DestroyImmediate(o);
            hudOwned.Clear();
            if (hudCanvas != null) Object.DestroyImmediate(hudCanvas);
        }
    }
}
