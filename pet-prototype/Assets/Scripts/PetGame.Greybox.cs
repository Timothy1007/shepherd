using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 赤土高原「整區灰盒」模式（使用者 2026-12-12）：只有地形和方塊，用來走一遍看整區的大小、距離、視線。
    /// 進來的方式（開發用）：工坊按 F5 → 赤土高原，在赤土高原再按 F5 → 整區灰盒。地形在 PetGreybox.cs。
    /// </summary>
    public sealed partial class PetGame
    {
        public bool IsGreybox { get; private set; }
        /// <summary>現在在哪一區（走進新的一區會在畫面上方跳名字）。</summary>
        public string GreyZone { get; private set; }
        private float greyZoneT;
        private bool greyExitTold;
        // 峽谷底：鏡頭慢慢往下俯一點（不然靠鏡頭這邊的岩壁會擋住角色）。只改俯角、很慢、進出有緩衝（使用者：不要大幅度、常常切換的視角）
        private float greyDeepW; private bool greyDeep;

        public static PetGame CreateGreybox(bool useMainCamera)
        {
            var game = new GameObject("PetGame").AddComponent<PetGame>();
            game.IsWorld = true;
            game.IsGreybox = true;
            game.Build(useMainCamera);
            return game;
        }

        /// <summary>赤土高原 → 整區灰盒（開發用的 F5）。</summary>
        public void GoGreybox()
        {
            redEarthGone = true;
            CreateGreybox(true);
            if (Application.isPlaying) Destroy(gameObject); else gameObject.SetActive(false);
        }

        private void SetupGreyboxLook()
        {
            Rig.UseDioramaView();
            var cam = Rig.Camera;
            if (cam != null) { cam.fieldOfView = 22f; cam.farClipPlane = 900f; cam.backgroundColor = new Color(0.93f, 0.78f, 0.62f); cam.clearFlags = CameraClearFlags.SolidColor; }
            Rig.Distance = 40f; Rig.MinDistance = 24f; Rig.MaxDistance = 140f;   // 灰盒：滾輪可以拉很遠，看整區的布局
            Rig.Anchor = null;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.64f, 0.7f);
            RenderSettings.ambientEquatorColor = new Color(0.62f, 0.47f, 0.37f);
            RenderSettings.ambientGroundColor = new Color(0.38f, 0.23f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.93f, 0.76f, 0.6f);
            RenderSettings.fogStartDistance = 120f; RenderSettings.fogEndDistance = 420f;
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f, 0.9f, 0.78f); l.intensity = 1f;
                    l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
                    l.transform.rotation = Quaternion.Euler(34f, 105f, 0f);
                }
            QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 160f);
            Shader.SetGlobalVector("_PetDark", Vector4.zero);
            Shader.SetGlobalVector("_PetVoid", Vector4.zero);
            Player.SpeedScale = RedEarthSpeed;
            Trio?.IgniteNow();
            Player.Teleport(PetGreybox.StartPos, 160f);
            var mofu = Pet.Body.Find("CozyMofu");
            if (mofu != null) mofu.localScale *= 0.45f;
            Pet.PopTo(PetGreybox.StartPos + new Vector3(1.2f, 0.4f, 1.2f));
            Rig.Snap(); Rig.Follow(0f);
            GreyZone = PetGreybox.Zone(Player.transform.position);
            greyZoneT = 4f;
            Banner("赤土高原・整區灰盒：只有地形和方塊，先走走看大小和距離（滾輪可以拉遠看全區）。", 8f);
        }

        private void StepGreybox(float dt, PetInput input, bool control)
        {
            Fade = Mathf.Max(0f, Fade - dt / 0.6f);   // 進來時是黑的，慢慢亮起來（之前漏了這行，畫面一直黑著）
            greyZoneT = Mathf.Max(0f, greyZoneT - dt);
            var pp = Player.transform.position;
            string z = PetGreybox.Zone(pp);
            if (z != GreyZone) { GreyZone = z; greyZoneT = 3.5f; }
            if (PetPhys.FlatDist(pp, PetGreybox.ExitPos) < 10f) { if (!greyExitTold) { greyExitTold = true; Banner("往下一區……（還沒做）", 4f); } }
            else greyExitTold = false;
            Player.SpeedScale = RedEarthSpeed * (input.Run ? 3f : 1f);   // 灰盒很大：按住 Shift 跑三倍快
            if (pp.y < -5f) greyDeep = true; else if (pp.y > -2.5f) greyDeep = false;
            greyDeepW = Mathf.MoveTowards(greyDeepW, greyDeep ? 1f : 0f, dt * 0.5f);
            Rig.Pitch = Mathf.Lerp(48f, 70f, Mathf.SmoothStep(0f, 1f, greyDeepW));
            if (Trio == null) return;
            bool free = control;
            if (free && input.Split)
            {
                string why;
                bool ok = Trio.ActiveCount >= 2 ? Trio.Split(out why) : Trio.SplitParked(out why);
                if (!ok && why != null) Banner(why, 4f);
            }
            if (free && input.Switch) Trio.SwitchNext();
            if (free && input.SelectBall > 0) Trio.Select(input.SelectBall - 1);
            if (control && input.Call && Trio.CallAll() > 0) Popup("♪", pp + Vector3.up * (Trio.Height + 0.35f), new Color(1f, 0.9f, 0.6f), 1.2f);
            promptAt = null;
            var near = Trio.Nearest(1.6f);
            if (near != null && !near.Lost)
            {
                Prompt = "E 疊上去"; promptAt = near.Root.position + Vector3.up * 0.9f;
                if (free && input.Grab) Trio.Merge(near);
            }
        }

        /// <summary>灰盒多畫的：畫面上方的區域名稱、附近的地點標籤。</summary>
        private void DrawGreyboxExtras(Camera cam, float W, float H)
        {
            foreach (var lb in Map.Labels)
                if (PetPhys.FlatDist(lb.pos, Player.transform.position) < 60f) WorldLabel(cam, lb.pos, lb.name, new Color(1f, 1f, 1f, 0.85f));
            if (!string.IsNullOrEmpty(GreyZone))
            {
                float a = 0.55f + 0.45f * Mathf.Clamp01(greyZoneT);
                float alt = Player.transform.position.y;
                string txt = GreyZone + "　高度 " + (alt >= 0f ? "+" : "") + alt.ToString("0") + " m";
                Panel(new Rect(W / 2f - 170f, 14f, 340f, 34f));
                Shadow(new Rect(W / 2f - 170f, 18f, 340f, 26f), txt, new Color(1f, 0.95f, 0.85f, a), sCenter);
            }
        }
    }
}
