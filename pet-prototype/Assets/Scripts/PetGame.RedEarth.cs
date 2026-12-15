using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 第 1 區「赤土高原」的第一小塊（使用者 2026-12-12）。從工坊的山洞通道爬出來就到這裡：
    /// 一開始還在管道裡（側面視角、三顆球排成一排滾），爬出山洞口後鏡頭慢慢拉高，看到整片高原。
    /// 洞口按 E 回工坊（工坊的狀態都還在）。控制跟工坊一樣：WASD 走、F 拆開、Tab 切換、Q 呼喚。地形在 PetRedEarth.cs。
    /// </summary>
    public sealed partial class PetGame
    {
        /// <summary>true＝赤土高原（大世界的第一小塊）。</summary>
        public bool IsRedEarth { get; private set; }
        /// <summary>探索模式（工坊、赤土高原）：不能點地面走路、沒有閃避。</summary>
        private bool Explore => IsRuins || IsRedEarth || IsGreybox;
        public const float RedEarthSpeed = 0.5f;

        private float sunBase = 1f; private Light sunLight;
        private Color ambSkyOut, ambEqOut, ambGroundOut;
        private bool revealShown, mouthArmed;
        private float backT = -1f;
        private Collider mouthBlock;
        private Renderer shelterRoof;   // 長影族遮棚的布頂：主角走到棚子底下時只留影子，免得被蓋住看不到
        /// <summary>回工坊的轉場跑完了（這個場景已經收起來）。</summary>
        private bool redEarthGone;

        // Enabled only by the separate cliff study bootstrap.
        public static bool VistaPreview { get; set; }
        public bool VistaPlaying { get; private set; }
        float vistaTime;
        const float VistaDuration = 8.4f;
        static readonly Vector3 Lookout = new Vector3(-17.55f,0,6.25f);
        public void SkipVista()
        {
            if (!VistaPlaying) return;
            if(vistaTime<3.3f)
            {
                Player.Teleport(PetRedEarth.OnGround(Lookout,.04f),104);
                Pet.PopTo(Player.transform.position+new Vector3(-.8f,.35f,-.3f));
            }
            vistaTime=VistaDuration;
            FinishVista();
            Rig.Snap(); Rig.Follow(0);
        }
        void FinishVista()
        {
            VistaPlaying=false;
            Rig.Camera.fieldOfView=22;
            Rig.Camera.nearClipPlane=1;
            Fade=0;
            revealShown=true;
            Banner("風從河谷吹上來了。",3);
        }

        // Use world directions during the shot. The gameplay rig keeps following underneath.
        Vector3 VistaWalk()
        {
            var delta=(Player.transform.position.z>8.65f ? new Vector3(-22,0,8.45f) : Lookout)-Player.transform.position;
            delta.y=0;
            return Vector3.ClampMagnitude(delta*2.8f,1);
        }
        void VistaCamera()
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,vistaTime));
            var cam=Rig.Camera;
            var playPos=cam.transform.position;
            var playRot=cam.transform.rotation;
            float arc=Ease(.45f,3.6f), sweep=Ease(2.5f,6.4f), back=Ease(5.9f,VistaDuration);
            float yaw=39+71*arc+5*sweep;
            float pitch=26-14*arc+2*sweep;
            float distance=6.2f+2.95f*arc+1.2f*sweep;
            float fov=Mathf.Lerp(35,51,arc);
            float narrow=Mathf.Clamp(1.78f/cam.aspect,1,1.36f);
            fov*=Mathf.Lerp(1,narrow,arc);
            var aim=Player.transform.position+Vector3.up*.61f;
            var rotation=Quaternion.Slerp(Quaternion.Euler(pitch,yaw,0),playRot,back);
            // Orbit about the party, not a straight chord through the foreground.
            var focus=Vector3.Lerp(aim,playPos+playRot*Vector3.forward*Rig.Distance,back);
            var lift=Quaternion.Euler(fov*.23f*arc*(1-back),0,0);
            var pos=focus+rotation*lift*Vector3.back*Mathf.Lerp(distance,Rig.Distance,back);
            cam.transform.SetPositionAndRotation(pos,rotation);
            cam.nearClipPlane=Mathf.Lerp(.16f,1,back);
            cam.fieldOfView=Mathf.Lerp(fov,22,back);
            if(vistaTime>=VistaDuration) FinishVista();
        }

        public static PetGame CreateRedEarth(bool useMainCamera)
        {
            var game = new GameObject("PetGame").AddComponent<PetGame>();
            game.IsWorld = true;
            game.IsRedEarth = true;
            game.Build(useMainCamera);
            return game;
        }

        private void SetupRedEarthLook()
        {
            Rig.UseDioramaView();
            var cam = Rig.Camera;
            if (cam != null) { cam.fieldOfView = 22f; cam.farClipPlane = 400f; cam.backgroundColor = new Color(0.93f, 0.78f, 0.62f); cam.clearFlags = CameraClearFlags.SolidColor; }
            TunnelCamBase(22f, 1f);
            Rig.Distance = 36f; Rig.MinDistance = 24f; Rig.MaxDistance = 50f;
            Rig.Anchor = null;
            // 傍晚的太陽從西邊斜斜照過來：紅土更紅、影子往東拉長
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSkyOut = new Color(0.62f, 0.64f, 0.7f);
            RenderSettings.ambientEquatorColor = ambEqOut = new Color(0.62f, 0.47f, 0.37f);
            RenderSettings.ambientGroundColor = ambGroundOut = new Color(0.38f, 0.23f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.93f, 0.76f, 0.6f);
            RenderSettings.fogStartDistance = 55f; RenderSettings.fogEndDistance = 150f;
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional)
                {
                    l.color = new Color(1f, 0.9f, 0.78f); l.intensity = sunBase = 1.0f;
                    l.shadows = LightShadows.Soft; l.shadowStrength = 0.85f;
                    l.transform.rotation = Quaternion.Euler(34f, 105f, 0f);
                    sunLight = l;
                }
            Shader.SetGlobalVector("_PetDark", Vector4.zero);
            Shader.SetGlobalVector("_PetVoid", Vector4.zero);
            Player.SpeedScale = RedEarthSpeed;
            // 從管道裡開始（接著工坊那頭爬過來的動作）：面向南邊的洞口
            SetupTunnel(PetRedEarth.TunnelPath, -1f, -5f, PetRedEarth.TunnelDuctEnd, PetRedEarth.TunnelMouthS, -1f, Vector3.left);
            tunW = 1f; crawlK = 1f; mofuTunK = 1f;
            Player.Teleport(PetRedEarth.StartPos + Vector3.up * 0.05f, 180f);
            // 毛球：跟工坊裡吃飽後差不多大
            var mofu = Pet.Body.Find("CozyMofu");
            if (mofu != null) mofu.localScale *= 0.45f;
            Pet.PopTo(PetRedEarth.StartPos + new Vector3(0f, 0.4f, 1.6f));
            var mb = transform.Find("Map/MouthBlock");
            if (mb != null) mouthBlock = mb.GetComponent<Collider>();
            SetupMural();
            SetupFires();   // 傳火：火堆、火把、大燈；身上的火快用光了
            if (PaintedPreview)
            {
                Rig.Pitch = 39f;
                Rig.Distance = 33f;
                Rig.MinDistance = 20f;
                tunW = crawlK = mofuTunK = 0;
                VistaPlaying=VistaPreview;
                if (VistaPlaying) Player.Teleport(PetRedEarth.OnGround(new Vector3(-22,0,10.2f),.04f),180);
                else Player.Teleport(new Vector3(1.2f,.05f,-13.6f),45);
                Pet.PopTo(Player.transform.position + new Vector3(-.7f,.45f,.4f));
            }
            SetupRiver();   // 乾河道異域（沒有顏色的河、深溝裡的謎題、修橋）
            var map = transform.Find("Map");
            if (map != null)
                foreach (var r in map.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "ShelterRoof") shelterRoof = r;
            Rig.Snap(); Rig.Follow(0f);
            if(VistaPlaying) VistaCamera(); else StepTunnel(0f);
            Fade = 1f;
            Banner("前面……有光。", 4f);
        }

        private void StepRedEarth(float dt, PetInput input, bool control)
        {
            if (redEarthGone) return;
            // 回工坊：畫面暗下來 → 收起這裡、打開工坊
            if (backT >= 0f)
            {
                backT += dt;
                Fade = Mathf.Clamp01(backT / 0.35f);
                if (backT >= 0.4f) BackToWorkshop();
                return;
            }
            Fade = Mathf.Max(0f, Fade - dt / 0.5f);
            // 山洞裡很暗（只有身上的火），走出洞口越來越亮
            float cave = Mathf.SmoothStep(0f, 1f, tunW);
            StepNight(dt, cave); StepFireAnim(dt, input);   // 出洞後慢慢天黑（含洞裡的暗）
            if(VistaPlaying) return;
            if (!revealShown && (tunW < 0.6f && TunnelS < 0f || TunnelS > PetRedEarth.TunnelMouthS + 1f))
            {
                revealShown = true;
                Banner("……外面，原來這麼大。", 6f);
            }
            // 按住 Shift 奔跑（使用者 2026-12-12：走太慢）
            Player.SpeedScale = RedEarthSpeed * (input.Run && TunnelS < 0f ? 2f : 1f);
            if (Trio == null) return;
            StepRiver(dt);
            bool free = control && !FireActLock;
            // F：自己還是一疊就讓最上面那顆跳下來（改操控它）；自己已經只剩一顆，就把旁邊那疊再拆開（F 可以拆兩次）
            if (free && input.Split)
            {
                string why;
                bool ok = Trio.ActiveCount >= 2 ? Trio.Split(out why) : Trio.SplitParked(out why);
                if (!ok && why != null) Banner(why, 4f);
                else if (ok && !toldSplit) { toldSplit = true; Banner("拆開了！按 1、2、3（或點那顆球）換操控哪一顆；走到別顆旁邊按 E 疊回去。", 7f); }
            }
            if (free && input.Switch) Trio.SwitchNext();
            if (free && input.SelectBall > 0) Trio.Select(input.SelectBall - 1);
            if (free && input.Call && Trio.CallAll() > 0) Popup("♪", Player.transform.position + Vector3.up * (Trio.Height + 0.35f), new Color(1f, 0.9f, 0.6f), 1.2f);

            // 山洞口：走開一段再回來才出現「E 回工坊」（剛爬出來時不要馬上跳）；出來以後洞口擋住
            var pp = Player.transform.position;
            var door = new Vector3(PetRedEarth.MouthC.x, PetRedEarth.MouthFloor, PetRedEarth.MouthC.z - 0.9f);
            float d = PetPhys.FlatDist(pp, door);
            if (d > 3f && TunnelS < 0f) mouthArmed = true;
            if (mouthBlock != null) mouthBlock.enabled = mouthArmed;
            if (shelterRoof != null)
            {
                bool under = PetPhys.FlatDist(Player.transform.position, PetRedEarth.ShelterC) < 3.7f;
                shelterRoof.shadowCastingMode = under ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
            promptAt = null;
            if (mouthArmed && d < 1.5f)
            {
                Prompt = "E 回工坊";
                promptAt = door + new Vector3(0f, 1.55f, 0.6f);
                if (free && input.Grab)
                {
                    if (!Trio.AllTogether) Banner("還有人沒跟上……（Q 呼喚）", 5f);
                    else backT = 0f;
                }
            }
            if(VistaPreview && PetPhys.FlatDist(pp,PetRedEarth.Waystone)<1.95f &&
                Mathf.Abs(pp.y-PetRedEarth.Waystone.y)<1.1f)
            {
                Prompt="E 查看路石";
                promptAt=PetRedEarth.Waystone+Vector3.up*1.55f;
                if(free && input.Grab)
                    Banner("石上刻著三道蹄印。順著日出的方向，牠們走向畫滿角獸的岩壁。",6f);
            }
            StepPaint(dt);
            if (!promptAt.HasValue && !StepRiverActs(input, free) && !StepFireActs(input, free)) StepMuralActs(input, free);
        }

        private void BackToWorkshop()
        {
            var w = Workshop;
            if (w != null) { w.gameObject.SetActive(true); w.ReenterFromOutside(); }
            else CreateRuins(true);
            redEarthGone = true;
            ClearRiverShader();
            if (Application.isPlaying) Destroy(gameObject); else gameObject.SetActive(false);
        }

        private void DrawRedEarthHud(Camera cam, float W, float H)
        {
            if (VistaPlaying)
            {
                var prior=GUI.color;
                GUI.color=new Color(1,1,1,.82f);
                GUI.Label(new Rect(W-148,H-42,140,30),"Space   跳過開場");
                GUI.color=prior;
                return;
            }
            if (IsGreybox) DrawGreyboxExtras(cam, W, H);
            foreach (var p in pops) DrawBubble(cam, p);
            DrawCompass(cam);
            DrawBallPanel(W, H);
            if (BannerText != null)
            {
                if (sSubtitle == null) sSubtitle = new GUIStyle(sCenter) { fontSize = 17, fontStyle = FontStyle.Normal, wordWrap = true };
                if (sSubtitleL == null) sSubtitleL = new GUIStyle(sSubtitle) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
                float a = Mathf.Clamp01(bannerLeft / 0.5f);
                float fw = Mathf.Min(760f, sSubtitleL.CalcSize(new GUIContent(BannerText)).x);
                Shadow(new Rect(W / 2f - fw / 2f, H * 0.72f, 760f, 52f), BannerTyped, new Color(1f, 1f, 1f, a), sSubtitleL);
            }
            // E（跟工坊一樣只畫一個小方塊）
            if (!string.IsNullOrEmpty(Prompt) && promptAt.HasValue && ToScreen(cam, promptAt.Value, out var ps))
            {
                const float s = 15f;
                float x = ps.x - s / 2f, y = ps.y - s / 2f;
                GUI.color = new Color(0.95f, 0.93f, 0.88f, 0.95f);
                GUI.DrawTexture(new Rect(x, y, s, s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, GUI.color, 0f, 3f);
                GUI.color = new Color(0.15f, 0.12f, 0.1f, 1f);
                int oc = sCenter.fontSize; sCenter.fontSize = 11;
                GUI.Label(new Rect(x, y, s, s), "E", sCenter);
                sCenter.fontSize = oc;
                if (Prompt == HoldIgnite)
                {
                    float fill = fireAct == null ? 0f : Mathf.Clamp01(fireActT / ChargeTime(fireAct));
                    GUI.color = new Color(0f, 0f, 0f, .45f);
                    GUI.DrawTexture(new Rect(x-2f, y+s+3f, s+4f, 3f), Texture2D.whiteTexture);
                    GUI.color = new Color(1f, .72f, .35f);
                    GUI.DrawTexture(new Rect(x-2f, y+s+3f, (s+4f)*fill, 3f), Texture2D.whiteTexture);
                }
                GUI.color = Color.white;
            }
            Panel(new Rect(12f, H - 42f, 780f, 30f));
            Shadow(new Rect(22f, H - 38f, 780f, 22f), IsGreybox ? "WASD 走路　Shift 奔跑　F 拆開　1/2/3 換球　E 疊回去　Q 全部叫回來　滾輪 遠近（可以拉很遠）　R 重來" : "WASD 走路　Shift 奔跑　F 拆開　1/2/3 換球　E 疊回去／蓋章／吸火／點火／撿起　Q 全部叫回來　滾輪 遠近", Color.white, sText);
            if (Fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, Fade);
                GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
