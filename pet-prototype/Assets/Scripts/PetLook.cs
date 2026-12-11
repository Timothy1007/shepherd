using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PetProto
{
    /// <summary>
    /// 畫面氣氛：暖色陽光＋柔和陰影、三色環境光、遠處淡淡的霧、後製（泛光、色彩、暗角、抗鋸齒）。
    /// 使用者 2026-12-09：不要白模，稍微渲染一下，不要那麼粗略。
    /// </summary>
    public static class PetLook
    {
        public static readonly Color Sky = new Color(0.66f, 0.8f, 0.92f);

        public static void Setup(Transform root, Camera cam)
        {
            Light sun = null;
            foreach (var l in Object.FindObjectsOfType<Light>()) if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null)
            {
                sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.transform.SetParent(root, false);
            }
            sun.color = new Color(1f, 0.93f, 0.8f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.7f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.58f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.3f, 0.26f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Sky;
            RenderSettings.fogStartDistance = 28f;
            RenderSettings.fogEndDistance = 80f;

            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Sky;
                cam.farClipPlane = 120f;
                var data = cam.GetUniversalAdditionalCameraData();
                if (data != null)
                {
                    data.renderPostProcessing = true;
                    data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                    data.antialiasingQuality = AntialiasingQuality.High;
                    data.renderShadows = true;
                }
            }

            var vgo = new GameObject("PostFX");
            vgo.transform.SetParent(root, false);
            var vol = vgo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "PetPostFX";
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.6f);
            bloom.clamp.Override(8f);   // 保險：某個像素算爆（NaN／超亮）也不會擴散成整片白（使用者 2026-12-10 遇過）
            var ca = profile.Add<ColorAdjustments>(true);
            ca.postExposure.Override(0.15f);
            ca.contrast.Override(14f);
            ca.saturation.Override(18f);
            var wb = profile.Add<WhiteBalance>(true);
            wb.temperature.Override(6f);
            var vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);
            vig.smoothness.Override(0.5f);
            var tm = profile.Add<Tonemapping>(true);
            tm.mode.Override(TonemappingMode.Neutral);
            vol.sharedProfile = profile;
        }
    }
}
