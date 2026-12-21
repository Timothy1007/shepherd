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

        // Shared cliff opening for the full game and the overlook preview.
        public static bool VistaPreview { get; set; }
        public bool VistaPlaying { get; private set; }
        float vistaTime;
        Vector3 vistaStart;
        const float VistaDuration = 8.4f;
        static Vector3 Lookout => PetRedEarth.Westward(new Vector3(-17.55f,0,6.25f));   // V4.2 灰盒整組往西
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
            vistaFromTumble=false;
            Rig.Camera.fieldOfView=22;
            Rig.Camera.nearClipPlane=1;
            Fade=0;
            revealShown=true;
            Banner("風從河谷吹上來了。",3);
        }

        // Use world directions during the shot. The gameplay rig keeps following underneath.
        Vector3 VistaWalk()
        {
            var delta=(Player.transform.position.z>8.65f ? PetRedEarth.Westward(new Vector3(-22,0,8.45f)) : Lookout)-Player.transform.position;
            delta.y=0;
            return Vector3.ClampMagnitude(delta*2.8f,1);
        }
        void VistaCamera()
        {
            float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,vistaTime));
            var cam=Rig.Camera;
            var playPos=cam.transform.position;
            var playRot=cam.transform.rotation;
            // Track past the exit before pushing east across the overlook.
            float clear=Ease(0,1.5f), push=Ease(1.15f,4.85f), back=Ease(5.65f,VistaDuration);
            float yaw=90f+16f*clear;
            float pitch=Mathf.Lerp(SidePitch,8f,clear)+4f*push;
            float fov=Mathf.Lerp(SideFov,52f,clear)*Mathf.Lerp(1,Mathf.Clamp(1.78f/cam.aspect,1,1.28f),clear);
            var rot=Quaternion.Euler(pitch,yaw,0);
            var opening=new Vector3(PetRedEarth.MouthC.x,PetRedEarth.MouthFloor+.76f,vistaStart.z-.18f)
                -Quaternion.Euler(SidePitch,90f,0)*Vector3.forward*SideRange;
            var start=opening+new Vector3(1.7f,1.45f,8.1f-opening.z);
            var end=Lookout+new Vector3(-1.5f,PetRedEarth.MouthFloor+(VistaPreview?3.8f:4.85f),.48f);
            var shot=Vector3.Lerp(opening,start,clear)+(end-start)*push;
            float fromNear=-1f;
            if(vistaFromTumble)
            {
                // 從工坊鑽出來（使用者 2026-12-17）：不從洞的橫切面開始，從洞口外的鏡頭慢慢轉到原本的路線上
                rot=Quaternion.Slerp(vistaFromRot,Quaternion.Euler(8f+4f*push,106f,0),clear);
                shot=Vector3.Lerp(vistaFromPos,start,clear)+(end-start)*push;
                fov=Mathf.Lerp(vistaFromFov,fov,clear);
                fromNear=.3f;
            }
            var rotation=Quaternion.Slerp(rot,playRot,back);
            var focus=Vector3.Lerp(shot+rot*Vector3.forward*5,playPos+playRot*Vector3.forward*Rig.Distance,back);
            var pos=focus-rotation*Vector3.forward*Mathf.Lerp(5,Rig.Distance,back);
            cam.transform.SetPositionAndRotation(pos,rotation);
            // Clear the western rock spur before bringing the near plane back through it.
            float lip=Mathf.Lerp(SideNear,3.6f,Ease(.12f,.76f));
            cam.nearClipPlane=fromNear>0f
                ? Mathf.Lerp(Mathf.Lerp(fromNear,.16f,clear),1,back)
                : Mathf.Lerp(Mathf.Lerp(lip,.16f,Ease(1.68f,2.95f)),1,back);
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

        private Transform tunnelCompanion;
        private Vector3 insideSize, outsideSize;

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
            SetupTunnel(PetRedEarth.TunnelPath, -1f, -5f, PetRedEarth.TunnelDuctEnd, PetRedEarth.TunnelMouthS, -1f);
            tunW = 1f; crawlK = 1f; mofuTunK = 1f;
            // 從工坊鑽過來（使用者 2026-12-17）：不在隧道裡接著走，改成三顆從洞口摔出來（PetGame.CaveTumble.cs）
            bool crossing = Workshop != null && Workshop.Stage == RuinStage.Leaving;
            Player.Teleport(PetRedEarth.StartPos + Vector3.up * .05f, 180f);
            // 毛球：跟工坊裡吃飽後差不多大
            var mofu = Pet.Body.Find("CozyMofu");
            if (mofu != null) mofu.localScale *= .45f;
            Pet.PopTo(PetRedEarth.StartPos + new Vector3(0f, 0.4f, 1.6f));
            var mb = transform.Find("Map/MouthBlock");
            if (mb != null) mouthBlock = mb.GetComponent<Collider>();
            SetupMural();
            SetupFires();   // 傳火：火堆、火把、大燈；身上的火快用光了
            SetupCrevice();   // 02 斷崖小徑的小副本（PetGame.Crevice.cs）
            SetupChests();   // 各地的寶箱（PetGame.Chests.cs）
            if (PaintedPreview)
            {
                Rig.Pitch = 39f;
                Rig.Distance = 33f;
                Rig.MinDistance = 20f;
                if (!VistaPreview && Workshop == null)
                {
                    // The dedicated mural preview still starts beside the pigment pools.
                    tunW = crawlK = mofuTunK = 0;
                    revealShown=true;
                    Player.Teleport(new Vector3(1.2f,.05f,-13.6f),45);
                    Pet.PopTo(Player.transform.position+new Vector3(-.8f,.35f,-.3f));
                }
            }
            SetupRiver();   // 逆流河灰盒
            var map = transform.Find("Map");
            if (map != null)
                foreach (var r in map.GetComponentsInChildren<Renderer>(true))
                    if (r.name == "ShelterRoof") shelterRoof = r;
            SetupMouthDark();
            if (crossing) StartTumble();
            Rig.Snap(); Rig.Follow(0f);
            if (crossing) { Trio?.Step(0f); TumbleCamera(); StepNight(0f, 0f); }
            StepTunnel(0f);
            Fade = 1f;
            if (revealShown) { muralCamW=1f; StepMuralCam(0f); }
            if (!revealShown && !crossing) Banner("按 D 沿著洞穴往右走。", 3f);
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
            if (StepCreviceMove(dt)) return;
            Fade = Mathf.Max(0f, Fade - dt / 0.5f);
            // 山洞裡很暗（只有身上的火），走出洞口越來越亮
            float cave = tunW * Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(PetRedEarth.TunnelMouthS,PetRedEarth.TunnelStartS,TunnelS));
            if (tunnelCompanion != null)
            {
                tunnelCompanion.localScale = Vector3.Lerp(outsideSize, insideSize, cave);
                if (cave <= 0f) tunnelCompanion = null;
            }
            StepNight(dt, cave); ApplyCreviceDark(); StepCreviceGate(dt); StepChests(dt); StepFireAnim(dt, input);   // 出洞後慢慢天黑（含洞裡的暗）
            StepMouthDark();
            if (Tumbling) { StepTumble(dt); return; }
            if(VistaPlaying) return;
            if (!revealShown && tunW < 0.6f && TunnelS < 0f)
            {
                revealShown = true;
                Banner("……外面，原來這麼大。", 6f);
            }
            // 按住 Shift 奔跑（使用者 2026-12-12：走太慢）
            Player.SpeedScale = Mathf.Lerp(RedEarthSpeed,RuinSpeed,cave) * (input.Run && TunnelS < 0f ? 2f : 1f);
            if (Trio == null) return;
            if (StepRiver(dt, input)) return;
            if (InFlight) { promptAt=null; return; }
            bool free = control && !FireActLock && !aimingLeap;
            // F：自己還是一疊就讓最上面那顆跳下來（改操控它）；自己已經只剩一顆，就把旁邊那疊再拆開（F 可以拆兩次）
            if (free && input.Split && !AtFishingPier)
            {
                string why;
                bool ok = Trio.SplitNext(out why);
                if (!ok && why != null) Banner(why, 4f);
                else if (ok && !toldSplit) { toldSplit = true; Banner("拆開了！按 1、2、3（或點那顆球）換操控哪一顆；走到別顆旁邊按 E 疊回去。", 7f); }
            }
            if (free && input.Switch) Trio.SwitchNext();
            if (free && input.SelectBall > 0) Trio.Select(input.SelectBall - 1);
            // 洞裡叫不到外面的球（小副本：要先打開石門出去才叫得到）
            if (free && input.Call && InCrevice) Banner("在洞裡叫，外面聽不到……", 3f);
            else if (free && input.Call && (CallToGate() || Trio.CallAll() > 0)) Popup("♪", Player.transform.position + Vector3.up * (Trio.Height + 0.35f), new Color(1f, 0.9f, 0.6f), 1.2f);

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
            if (!promptAt.HasValue) StepCreviceActs(input, free);
            if (!promptAt.HasValue) StepChestActs(input, free);
            StepPaint(dt);
            if (!promptAt.HasValue && !AimRiverLeap(input, free, dt) && !StepRiverActs(input, free) && !StepFireActs(input, free)) StepMuralActs(input, free);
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
                if (Prompt == HoldIgnite || Prompt == LeapPrompt)
                {
                    float fill = fireAct == null ? 0f : Mathf.Clamp01(fireActT / ChargeTime(fireAct));
                    if (Prompt == LeapPrompt) fill = aimingLeap ? Mathf.Clamp01(leapHold / LongLeap) : 0;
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
