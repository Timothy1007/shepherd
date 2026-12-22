using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PetProto
{
    /// <summary>
    /// 原型的進入點：打開 PetPrototype 場景按 Play，就會自動蓋出房間、玩家、寵物、鏡頭，4 秒後第 1 波怪出現。
    /// 一趟：三波怪 → 走到發光的出口。核心：你丟東西／引誘衝撞怪撞牆，製造「破綻」；毛球咬破綻中的怪傷害加倍。
    /// 操作見 PetGame.Hud.cs 左下角的說明。
    /// </summary>
    public sealed partial class PetGame : MonoBehaviour
    {
        public const float ZoomSensitivity = 8f;
        public const int WaveCount = 3;
        public const float FirstWaveDelay = 4f, BreakTime = 5f;
        public const float PickupReach = 1.6f, ReviveReach = 2.2f;
        public const float SmallCrateHeal = 40f, BigCratePetHp = 20f;
        // 噬光獸幼年體（tools/blender/light_pup），沿用原本的幼崽動作與切換開關。
        public static bool UseDandelionPup = true;
        // 蒲公英幼崽的絨球比舊毛球窄（0.58 m 對 0.85 m），放大到看起來差不多大。
        private const float DandelionPupScale = 1.35f;

        private static readonly EnemyKind[][] WavePlan =
        {
            new[] { EnemyKind.Charger, EnemyKind.Charger },
            new[] { EnemyKind.Spitter, EnemyKind.Spitter, EnemyKind.Charger },
            new[] { EnemyKind.Charger, EnemyKind.Charger, EnemyKind.Spitter, EnemyKind.Spitter },
        };

        public PetPlayer Player { get; private set; }
        public PetCompanion Pet { get; private set; }
        public PetLantern Lantern { get; private set; }
        /// <summary>試做的三顆陶土球主角（只有開場廢墟有）。</summary>
        public PetTrio Trio { get; private set; }
        public PetCameraRig Rig { get; private set; }
        public Transform Room { get; private set; }
        public PetWorld World { get; private set; }
        public readonly List<PetEnemy> Enemies = new List<PetEnemy>();
        public readonly List<PetProp> Props = new List<PetProp>();
        private readonly List<PetSpit> spits = new List<PetSpit>();
        private readonly List<(Transform t, float age, float radius)> booms = new List<(Transform, float, float)>();

        public bool AutoWaves { get; private set; }
        public int Wave { get; private set; }
        public bool WaveActive { get; private set; }
        public bool Cleared { get; private set; }
        public bool Won { get; private set; }
        public bool Lost { get; private set; }
        public int Kills { get; private set; }
        public float Clock { get; private set; }
        public string Prompt { get; private set; }
        public PetCrate CrateInRange { get; private set; }
        public bool AnyActiveEnemy { get { foreach (var e in Enemies) if (e.Active) return true; return false; } }
        /// <summary>有怪正在打（聚落被惹到、草食獸生氣）。毛球沒在打仗時回血比較快。</summary>
        public bool AnyFighting { get { foreach (var e in Enemies) if (e.Active && e.Aggro) return true; return false; } }
        private float waveTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (SceneManager.GetActiveScene().name != "PetPrototype") return;
            if (FindObjectOfType<PetGame>() != null) return;
            var oldGround = GameObject.Find("Ground");
            if (oldGround != null) oldGround.SetActive(false);   // 場景裡原本的空地板（被地圖取代）
            CreateRuins(true);   // 開場：在廢墟裡醒來（走出去才到小區域）
        }

        /// <summary>true＝小區域樣品（小屋＋森林＋異域）；按 Play 進來的就是這個。</summary>
        public bool IsGlade { get; private set; }

        /// <summary>小區域樣品（也算大地圖模式：聚落、野生動物、地名照常運作，只是沒有撤離和機關）。</summary>
        public static PetGame CreateGlade(bool useMainCamera)
        {
            var game = new GameObject("PetGame").AddComponent<PetGame>();
            game.IsWorld = true;
            game.IsGlade = true;
            game.Build(useMainCamera);
            return game;
        }

        /// <summary>true＝半開放大地圖（正式玩）；false＝小房間測試場（三波怪）。</summary>
        public bool IsWorld { get; private set; }
        public PetMap.Layout Map { get; private set; }
        public readonly List<PetCamp> Camps = new List<PetCamp>();
        /// <summary>這一趟收集到的材料（物資箱、打怪）；撤離才算數，倒下就掉光。</summary>
        public int Materials { get; private set; }
        public const float ExtractTime = 3f;
        public float ExtractProgress { get; private set; }

        /// <summary>小房間測試場。</summary>
        /// <param name="useMainCamera">true＝用場景裡的主鏡頭；false＝自己建一個（測試用）。</param>
        /// <param name="autoWaves">true＝自動出三波怪；false＝不出怪（測試自己放）。</param>
        public static PetGame Create(bool useMainCamera, bool autoWaves = true)
        {
            var game = new GameObject("PetGame").AddComponent<PetGame>();
            game.AutoWaves = autoWaves;
            game.Build(useMainCamera);
            return game;
        }

        /// <summary>半開放大地圖（按 Play 進來的就是這個）。</summary>
        public static PetGame CreateWorld(bool useMainCamera)
        {
            var game = new GameObject("PetGame").AddComponent<PetGame>();
            game.IsWorld = true;
            game.Build(useMainCamera);
            return game;
        }

        // An optional scene-owned art pass. The standard PetPrototype scene has no subscriber.
        public static event System.Action<PetGame> LandscapeReady;
        public static bool PaintedPreview => LandscapeReady != null;

        private void Build(bool useMainCamera)
        {
            Vector3 start;
            if (IsWorld)
            {
                ClearRiverShader();   // 清掉舊場景殘留的失色遮罩
            Map = IsRuins ? PetRuins.Build(transform) : IsGreybox ? PetGreybox.Build(transform) : IsRedEarth ? PetRedEarth.Build(transform) : IsGlade ? PetGlade.Build(transform) : PetMap.Build(transform);
                Room = transform.Find("Map");
                World = PetWorld.Build(Room, Map.World);
                if (IsGlade) InitRealm();
                if (IsRuins) InitRuins();
                start = Map.PlayerStart;
            }
            else
            {
                Room = PetRoom.Build(transform);
                World = PetWorld.Build(Room, PetWorldLayout.Arena);
                start = PetRoom.PlayerStart;
            }


            // 玩家：膠囊身體＋一個「鼻子」看得出面向。
            var pgo = new GameObject("Player");
            pgo.transform.SetParent(transform, false);
            pgo.AddComponent<CharacterController>();
            Player = pgo.AddComponent<PetPlayer>();
            Player.Init();
            var pbody = new GameObject("Body").transform;
            pbody.SetParent(pgo.transform, false);
            // 三顆疊在一起的陶土球主角：廢墟（2026-12-10）＋大世界／小區域（使用者 2026-12-11）都用它；舊的競技場測試還是 Q 版主角。
            if (IsWorld)
            {
                Trio = PetTrio.Create(pbody, Player, transform);
                if (!IsRuins) Trio.Ignite();   // 走出廢墟時火已經在身體裡了
            }
            else Player.Cozy = PetCozyHero.Create(pbody);
            if (Trio == null && Player.Cozy == null) Player.Visual = PetKnight.Create(pbody);
            if (Trio == null && Player.Cozy == null && Player.Visual == null)
            {
                PetRoom.Part(pbody, PrimitiveType.Capsule, new Vector3(0f, 0.9f, 0f), new Vector3(0.8f, 0.9f, 0.8f), PetRoom.Mat("Player", new Color(0.2f, 0.62f, 0.55f)));
                PetRoom.Part(pbody, PrimitiveType.Cube, new Vector3(0f, 1.35f, 0.38f), new Vector3(0.3f, 0.16f, 0.2f), PetRoom.Mat("PlayerFace", new Color(0.12f, 0.3f, 0.28f)));
            }
            Player.Body = pbody;
            Player.Teleport(start, 0f);
            // 廢墟裡不用提燈（火在身體裡）；外面的戰鬥還靠提燈自動射光球，先留著。
            Lantern = IsRuins || IsRedEarth || IsGreybox ? null : PetLantern.Create(transform, Player);

            // 寵物：圓滾滾的身體、兩個耳朵、兩隻眼睛（飄在離地一點的地方）。
            var cgo = new GameObject("Pet");
            cgo.transform.SetParent(transform, false);
            Pet = cgo.AddComponent<PetCompanion>();
            Pet.Player = Player;
            Pet.Game = this;
            var bodyMat = PetRoom.Mat("Pet", new Color(0.98f, 0.74f, 0.42f));
            var body = new GameObject("Body").transform;
            body.SetParent(cgo.transform, false);
            // 自己做的毛球（Blender）。Body 的縮放＝直徑 0.64，模型原本寬約 0.85 m，再放大 1.35 倍才配得上主角。
            float mofuScale = 1.35f / (PetCompanion.BodyRadius * 2f);
            Transform mofu = null;
            if (UseDandelionPup)
            {
                string pup = PetCozy.Load("CozyLightPup") ? "CozyLightPup" : "CozyDandelionPup";
                mofu = PetCozy.Spawn(pup, body, cgo.transform.position, mofuScale * DandelionPupScale, 0f, true);
                // 沿用舊名字，工坊、隧道、赤土高原裡找 "CozyMofu" 調大小和動作的程式都不用改。
                if (mofu != null) mofu.name = "CozyMofu";
            }
            bool isDandelionPup = mofu != null;
            if (mofu == null) mofu = PetCozy.Spawn("CozyMofu", body, cgo.transform.position, mofuScale, 0f, true);
            if (mofu != null)
            {
                mofu.localPosition = new Vector3(0f, -0.05f, 0f); mofu.localRotation = Quaternion.identity;
                if (isDandelionPup) PetDandelionPupMotion.Attach(mofu);
            }
            else
            {
                PetRoom.Part(body, PrimitiveType.Sphere, Vector3.zero, Vector3.one, bodyMat);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(-0.28f, 0.42f, 0f), new Vector3(0.28f, 0.42f, 0.2f), bodyMat);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0.28f, 0.42f, 0f), new Vector3(0.28f, 0.42f, 0.2f), bodyMat);
                var eye = PetRoom.Mat("PetEye", new Color(0.08f, 0.07f, 0.06f));
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(-0.17f, 0.1f, 0.44f), Vector3.one * 0.13f, eye);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0.17f, 0.1f, 0.44f), Vector3.one * 0.13f, eye);
            }
            Pet.Body = body;
            body.localScale = Vector3.one * (PetCompanion.BodyRadius * 2f);
            Pet.PopTo(start + new Vector3(1.3f, PetCompanion.HoverHeight, -0.9f));
            // 主角、毛球、提燈走進異域也不會失色。
            foreach (var t in new[] { pgo.transform, cgo.transform, Lantern != null ? Lantern.transform : null })
                if (t != null)
                    foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                        foreach (var m in r.sharedMaterials)
                            if (m != null && m.HasProperty("_VoidImmune")) m.SetFloat("_VoidImmune", 1f);

            lockRing = PetRoom.Part(transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.9f, 0.01f, 1.9f), PetRoom.Mat("LockRing", new Color(1f, 0.2f, 0.15f))).transform;
            lockRing.gameObject.SetActive(false);
            aimRing = PetRoom.Part(transform, PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.2f, 0.01f, 1.2f), PetRoom.Mat("AimRing", new Color(1f, 0.95f, 0.6f))).transform;
            aimRing.gameObject.SetActive(false);
            slash = PetRoom.Part(transform, PrimitiveType.Cube, Vector3.zero, new Vector3(1.6f, 0.08f, 0.25f), PetRoom.Mat("Slash", new Color(0.95f, 0.98f, 1f))).transform;
            slash.gameObject.SetActive(false);

            if (IsWorld)
            {
                foreach (var p in Map.Rocks) Props.Add(PetProp.Create(this, PropKind.Rock, p));
                foreach (var p in Map.Barrels) Props.Add(PetProp.Create(this, PropKind.Barrel, p));
                foreach (var def in Map.Camps)
                {
                    var camp = new PetCamp { Name = def.Name, Center = def.Center, Radius = def.Radius };
                    Camps.Add(camp);
                    foreach (var m in def.Members)
                    {
                        var e = SpawnEnemy(m.kind, m.pos, true);
                        e.SetCamp(camp);
                        if (IsGlade) e.MakeColorless();   // 異域裡的失序體沒有顏色
                    }
                }
                foreach (var g in Map.Grazers) SpawnEnemy(EnemyKind.Grazer, g, true).SetWild(8f);
            }
            else
            {
                foreach (var p in PetRoom.RockSpots) Props.Add(PetProp.Create(this, PropKind.Rock, p));
                foreach (var p in PetRoom.BarrelSpots) Props.Add(PetProp.Create(this, PropKind.Barrel, p));
            }

            // 鏡頭。
            var cam = useMainCamera ? Camera.main : null;
            if (cam == null)
            {
                cam = new GameObject("PetCamera").AddComponent<Camera>();
                cam.transform.SetParent(transform, false);
                if (useMainCamera) cam.tag = "MainCamera";
            }
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.2f;
            PetLook.Setup(transform, cam);
            Rig = new PetCameraRig { Camera = cam, Target = Player.transform, Yaw = 0f };
            if (IsGlade) Rig.UseDioramaView();
            Rig.Snap();
            Rig.Follow(0f);
            Physics.SyncTransforms();

            gameObject.AddComponent<PetInk>().Bind(this);
            if (IsRuins) SetupRuinsLook();
            else if (IsGreybox) SetupGreyboxLook();
            else if (IsRedEarth) SetupRedEarthLook();
            else if (IsGlade)
                Banner("東北高台上的「異域」失去了顏色。提燈會照出現實（F 開關燈）：找回 2 樣屬於這裡的東西，放回原位", 12f);
            else if (IsWorld)
                Banner("探索地圖：開物資箱、打怪收集材料，到北邊綠色撤離點站 " + ExtractTime.ToString("0") + " 秒撤離。深色地面＝怪物的地盤", 9f);
            else if (AutoWaves)
            {
                waveTimer = FirstWaveDelay;
                Banner("第 1 波 " + FirstWaveDelay.ToString("0") + " 秒後出現：走到石頭旁按 E 撿起來，左鍵丟向滑鼠位置", FirstWaveDelay + 1f);
            }
            if (IsRedEarth || IsGreybox) LandscapeReady?.Invoke(this);
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            // 滑鼠右鍵：點怪＝毛球去咬；點壓力板＝毛球去站；點空地＝取消。左鍵在 Step 裡（攻擊／丟）。
            if (!VistaPlaying && !Tumbling && !RollingOut && Input.GetMouseButtonDown(1) && !Player.Dead && !Won) ClickScreen(Input.mousePosition);
            // 開發用（使用者 2026-12-12）：工坊裡按 F5 直接走出去到赤土高原，不用玩完序章
            // 2026-12-17：直接接高原那頭的過場（三顆從洞口摔出來），測過場不用每次滾一遍
            if (IsRuins && Input.GetKeyDown(KeyCode.F5)) { Stage = RuinStage.Leaving; GoOutside(); return; }
            // 赤土高原再按 F5：整區測距灰盒（使用者 2026-12-12）
            if (IsRedEarth && Input.GetKeyDown(KeyCode.F5)) { GoGreybox(); return; }
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (IsRuins) CreateRuins(true); else if (IsGreybox) CreateGreybox(true); else if (IsRedEarth) CreateRedEarth(true); else if (IsGlade) CreateGlade(true); else if (IsWorld) CreateWorld(true); else Create(true, AutoWaves);
                Destroy(gameObject);
                enabled = false;
                return;
            }
            var input = new PetInput
            {
                Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
                Dodge = Input.GetKeyDown(KeyCode.Space),
                Zoom = Input.GetAxis("Mouse ScrollWheel") * ZoomSensitivity,
                Grab = Input.GetKeyDown(KeyCode.E),
                GrabHeld = Input.GetKey(KeyCode.E),
                Call = Input.GetKeyDown(KeyCode.Q),
                Light = Input.GetKeyDown(KeyCode.F),
                Split = Input.GetKeyDown(KeyCode.F),
                Switch = Input.GetKeyDown(KeyCode.Tab),
                Primary = Input.GetMouseButtonDown(0),
                PrimaryHeld = Input.GetMouseButton(0),
            };
            input.Run = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) input.SelectBall = 1;
            if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) input.SelectBall = 2;
            if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) input.SelectBall = 3;
            // 點一下散在地上的那一疊：改操控它（畫面上 70 像素內）
            if (input.Primary && Explore && Trio != null)
            {
                float best = 70f;
                foreach (var g in Trio.Groups)
                {
                    if (g.Active || g.Lost || g.Root == null || g.M.Count == 0) continue;
                    var sp = Rig.Camera.WorldToScreenPoint(g.Root.position + Vector3.up * 0.2f);
                    if (sp.z <= 0f) continue;
                    float d = Vector2.Distance(sp, Input.mousePosition);
                    if (d < best) { best = d; input.SelectBall = g.M[0] + 1; }
                }
            }
            // 滑鼠指著的地面（以玩家腳下的高度算）。
            var ray = Rig.Camera.ScreenPointToRay(Input.mousePosition);
            if (new Plane(Vector3.up, Player.transform.position).Raycast(ray, out float t)) { input.HasAim = true; input.Aim = ray.GetPoint(t); }
            // 滑鼠指在怪的身上（畫面上 60 像素內）：當作點那隻怪（怪比較高，地面上的點會偏）。
            if (input.Primary)
            {
                PetEnemy best = null; float bestD = 60f;
                foreach (var e in Enemies)
                {
                    if (!e.Active) continue;
                    var sp = Rig.Camera.WorldToScreenPoint(e.transform.position + Vector3.up * 0.8f);
                    if (sp.z <= 0f) continue;
                    float d = Vector2.Distance(Input.mousePosition, sp);
                    if (d < bestD) { bestD = d; best = e; }
                }
                if (best != null) { input.HasAim = true; input.Aim = best.transform.position; }
            }
            Step(Mathf.Min(Time.deltaTime, 0.05f), input);
        }

        /// <summary>一幀的遊戲邏輯（測試直接呼叫）。</summary>
        public void Step(float dt, PetInput input)
        {
            WorkshopCameraStudy.Active?.BeginStep(this);   // 只有鏡頭試玩副本有；正式版是 null
            Clock += dt;
            if(VistaPlaying)
            {
                if(input.Dodge) SkipVista();
                else vistaTime+=dt;
                input=default;
            }
            if (RollingOut || Tumbling) input = default;   // 鑽出山洞的過場：整段不能操控
            Rig.ApplyInput(input.Look, input.Zoom);
            bool control = !Player.Dead && !Won;
            var keys = TunnelInput(input.Move);   // 洞內沿通道前進
            if (keys.sqrMagnitude > 1f) keys.Normalize();
            var move = keys;
            if (!control) CancelOrder();
            else
            {
                // 廢墟（序章）不能點地面走路（使用者 2026-12-11：點視窗、放大視窗時角色會亂跑）。滑鼠照常可以移動。
                if (!Explore && input.Primary && input.HasAim) OnLeftClick(input);
                else if (!Explore && input.PrimaryHeld && input.HasAim) OnLeftHeld(input);
                if (keys.sqrMagnitude > 0.01f) CancelOrder();          // 按 WASD＝取消點擊指令
                else if (Order != ClickOrder.None) move = StepOrder(dt);
                // 閃避：有按方向鍵＝往那邊；沒有＝往滑鼠的方向。
                if (input.Dodge && keys.sqrMagnitude < 0.01f && input.HasAim && Player.CanDodge)
                {
                    CancelOrder();
                    var toAim = PetPhys.Flat(input.Aim - Player.transform.position);
                    if (toAim.sqrMagnitude > 0.01f) move = toAim.normalized;
                }
            }
            // 面向：打怪＝面向那隻怪；點擊走路＝面向前進方向；其他＝面向滑鼠。
            if (Order == ClickOrder.Attack && OrderEnemy != null) Player.FacePoint = OrderEnemy.transform.position;
            else if (Order != ClickOrder.None) Player.FacePoint = null;
            // 探索地圖（廢墟、林地、世界）：往哪走就面向哪（使用者 2026-12-10）；拿著東西要丟時才面向滑鼠。
            else Player.FacePoint = input.HasAim && (!IsWorld || Player.Carrying != null) ? input.Aim : (Vector3?)null;
            // 抓著重物（使用者 2026-12-11）：跟平常一樣面向移動方向（只是轉得慢）；只有往正後方走才算「拉」，面對箱子倒退。
            if (IsRuins && HeldBox != null)
            {
                var toBox = PetPhys.Flat(HeldBox.position - Player.transform.position);
                bool pull = move.sqrMagnitude > 0.01f && toBox.sqrMagnitude > 1e-4f && Vector3.Dot(move.normalized, toBox.normalized) < -0.82f;
                Player.FacePoint = pull ? HeldBox.position : (Vector3?)null;
            }
            if (IsRuins) { if (RuinsLock) move = Vector3.zero; lastMoveWorld = control ? move : Vector3.zero; }
            if (FireActLock || aimingLeap) move = Vector3.zero;   // 傳火：吸火／點火的動作中站著不動
            if(VistaPlaying) move=VistaWalk();
            if (RiverTravelling) StepRiverTravel(dt, input.Move.x);
            else if (InFlight) FlyRiverLeap(dt);
            else Player.Step(dt, control ? move : Vector3.zero, control && input.Dodge && !Explore);
            if (IsGlade) StepRealm(dt, input, control);
            if (Locked != null && !Locked.Active) Locked = null;
            AimPoint = input.HasAim ? input.Aim : (Vector3?)null;
            UpdateMoveMarker();
            if (control)
            {
                Interact(dt, input);
                if (input.Call && PetFree) CallPet();
            }
            else Prompt = null;
            if (Trio != null)
            {
                Trio.CanRest = control && !RiverBusy && !RollingOut && !InTunnel && !RuinsLock && held == null
                    && Fade < .01f && input.Move.sqrMagnitude < .001f;
                Trio.Playmate = PetFree && Pet != null ? Pet.transform : null;
            }
            if (IsRuins) StepRuins(dt, input, control);
            if (IsRedEarth) { StepRedEarth(dt, input, control); if (redEarthGone) return; }
            if (IsGreybox) StepGreybox(dt, input, control);
            // 揮擊的白色弧光。
            slash.gameObject.SetActive(Player.SwingT > 0f && Player.Visual == null && Player.Cozy == null && Trio == null);
            if (Player.SwingT > 0f)
            {
                float k = 1f - Player.SwingT / 0.15f;
                slash.position = Player.transform.position + Vector3.up * 0.9f + Player.transform.forward * 1.0f;
                slash.rotation = Player.transform.rotation * Quaternion.Euler(0f, Mathf.Lerp(-50f, 50f, k), 0f);
            }
            aimRing.gameObject.SetActive(control && Player.Carrying != null && AimPoint.HasValue && PetPhys.FlatDist(AimPoint.Value, Player.transform.position) <= MaxThrowRange);
            if (aimRing.gameObject.activeSelf) aimRing.position = ThrowTarget(AimPoint.Value, out _) + Vector3.down * 0.65f;

            StepLantern(dt, control);
            if (PetFree) Pet.Step(dt);
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                var e = Enemies[i];
                e.Step(dt);
                if (e.Gone) { Enemies.RemoveAt(i); Kill(e.gameObject); }
            }
            foreach (var p in Props) p.Step(dt);
            StepSpits(dt);
            StepBooms(dt);
            World.Plate.Step(this);
            World.Gate.Step(dt, this, World.Plate);
            StepWaves(dt);
            StepPopups(dt);
            // 鎖定目標腳下的紅圈。
            lockRing.gameObject.SetActive(Locked != null);
            if (Locked != null) lockRing.position = Locked.transform.position + Vector3.up * 0.04f;
            if (Player.Dead && !Lost) { Lost = true; Banner(IsWorld && Materials > 0 ? "你倒下了，" + Materials + " 個材料全部掉了　按 R 重來" : "你倒下了　按 R 重來", 999f); }
            Rig.Follow(dt);
            // 虛化遮罩全部拿掉（使用者 2026-12-11：不要讓物件消失，樹也一樣）。
            PetMap.SeeThrough(null, Vector3.zero);
            if (!IsRuins) Trio?.Step(dt);
            if (Tumbling) { SpinTumble(); TumbleCamera(); return; }   // 洞口外的鏡頭
            if(VistaPlaying) { VistaCamera(); return; }
            StepTunnel(dt);
            if (IsRuins && Stage == RuinStage.Leaving && Application.isPlaying) { GoOutside(); return; }
            if (IsRedEarth) StepMuralCam(dt);   // 整個谷地共用近景
        }

        // ───────── 互動（E）─────────
        private void Interact(float dt, PetInput input)
        {
            Prompt = null;
            CrateInRange = null;
            Player.Interacting = false;
            var pp = Player.transform.position;
            if (Player.Carrying != null)
            {
                // 左鍵＝丟向滑鼠位置（在 Primary 處理）；E＝放下。
                Prompt = AimPoint.HasValue && PetPhys.FlatDist(AimPoint.Value, pp) > MaxThrowRange ? "太遠丟不到：左鍵＝走過去　E 放下" : "左鍵 丟向滑鼠位置　E 放下";
                if (input.Grab)
                {
                    var held = Player.Carrying;
                    Player.Carrying = null;
                    held.Drop(pp + Player.transform.forward * 0.8f);
                }
                return;
            }
            PetCrate crate = null;
            foreach (var c in World.Crates)
            {
                if (c.Opened) continue;
                if (PetPhys.FlatDist(c.Pos, pp) < PetCrate.Reach && Mathf.Abs(c.Pos.y - pp.y) < 0.6f) crate = c;
                else c.Progress = Mathf.Max(0f, c.Progress - dt * 3f);
            }
            PetProp prop = null; float bestD = PickupReach;
            foreach (var p in Props)
            {
                if (p.State != PropState.Ground) continue;
                float d = PetPhys.FlatDist(p.transform.position, pp);
                if (d < bestD && Mathf.Abs(p.transform.position.y - pp.y) < 1.2f) { bestD = d; prop = p; }
            }

            if (Pet.Mode == PetMode.Downed && PetPhys.FlatDist(Pet.transform.position, pp) < ReviveReach)
            {
                Prompt = "E 救起" + PetCompanion.Name;
                if (input.Grab) RevivePet();
            }
            else if (prop != null)
            {
                Prompt = prop.Kind == PropKind.Rock ? "E 撿起石頭" : "E 撿起桶子（丟出去會爆炸）";
                if (input.Grab) { prop.PickUp(); Player.Carrying = prop; }
            }
            else if (crate != null)
            {
                CrateInRange = crate;
                Prompt = "按住 E 開箱";
                if (input.GrabHeld || input.Grab || (Order == ClickOrder.Crate && orderCrate == crate))
                {
                    crate.Progress += dt;
                    Player.Interacting = true;
                    if (Player.HurtGrace > PetPlayer.HurtGraceTime - 0.1f) { crate.Progress = 0f; Popup("被打斷了！", pp + Vector3.up * 2.2f, new Color(1f, 0.5f, 0.4f)); }
                    if (crate.Progress >= PetCrate.OpenTime) { OpenCrate(crate); if (orderCrate == crate) CancelOrder(); }
                }
                else crate.Progress = Mathf.Max(0f, crate.Progress - dt * 3f);
            }
        }

        private void OpenCrate(PetCrate c)
        {
            c.Open();
            var at = c.Pos + Vector3.up * 1.6f;
            if (IsWorld)
            {
                int gain = c.Big ? 6 : 3;
                Materials += gain;
                Popup("材料 +" + gain, at + Vector3.up * 0.6f, new Color(1f, 0.9f, 0.5f), 1.1f);
            }
            if (c.Big)
            {
                Player.Heal(PetPlayer.MaxHealth);
                Pet.GrowMaxHealth(BigCratePetHp);
                Popup(PetCompanion.Name + "變壯了！血量上限 +" + BigCratePetHp.ToString("0") + "，你也回滿血", at, new Color(1f, 0.85f, 0.3f), 1.2f);
            }
            else
            {
                Player.Heal(SmallCrateHeal);
                Pet.Health.Heal(SmallCrateHeal);
                Popup("你和" + PetCompanion.Name + "回復 " + SmallCrateHeal.ToString("0"), at, new Color(0.5f, 1f, 0.6f), 1.1f);
            }
        }

        // ───────── 滑鼠點選 ─────────
        /// <summary>目前鎖定的怪（滑鼠點的）：毛球去咬牠，E 丟東西也丟向牠。</summary>
        public PetEnemy Locked { get; private set; }
        private Transform lockRing;

        /// <summary>滑鼠點在畫面上：點到怪（游標附近 70 像素內）就鎖定，否則當作點地面。</summary>
        public void ClickScreen(Vector2 screen)
        {
            var cam = Rig.Camera;
            PetEnemy best = null; float bestD = 70f;
            foreach (var e in Enemies)
            {
                if (!e.Active) continue;
                var sp = cam.WorldToScreenPoint(e.transform.position + Vector3.up * 0.8f);
                if (sp.z <= 0f) continue;
                float d = Vector2.Distance(screen, sp);
                if (d < bestD) { bestD = d; best = e; }
            }
            if (best != null) { Lock(best); return; }
            var ray = cam.ScreenPointToRay(screen);
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float t)) ClickGround(ray.GetPoint(t));
        }

        public void Lock(PetEnemy e)
        {
            if (e == null || !e.Active) return;
            Locked = e;
            if (Pet.Mode == PetMode.Downed) return;
            Pet.CommandAttack(e);
            Popup(PetCompanion.Name + "，咬牠！", Player.transform.position + Vector3.up * 2.3f, new Color(1f, 0.85f, 0.4f));
        }

        /// <summary>點地面：點壓力板＝叫毛球去站；其他地方＝取消鎖定。</summary>
        public void ClickGround(Vector3 point)
        {
            if (PetPhys.FlatDist(point, World.Plate.Center) < PetPlate.Radius + 0.6f && Pet.Mode != PetMode.Downed)
            {
                Pet.CommandStay(World.Plate.Center + Vector3.up * PetCompanion.HoverHeight);
                Popup(PetCompanion.Name + "，站上去！", Player.transform.position + Vector3.up * 2.3f, new Color(1f, 0.85f, 0.4f));
                return;
            }
            Locked = null;
        }

        // ───────── 左鍵：普通攻擊／丟東西 ─────────
        public Vector3? AimPoint { get; private set; }
        private Transform slash, aimRing;

        /// <summary>丟東西的落點：滑鼠點在怪附近（1.6 m 內）就瞄準那隻怪的身體，否則丟到地上那一點。</summary>
        public Vector3 ThrowTarget(Vector3 aim, out PetEnemy enemy)
        {
            enemy = null; float best = 1.6f;
            foreach (var e in Enemies)
            {
                if (!e.Active) continue;
                float d = PetPhys.FlatDist(e.transform.position, aim);
                if (d < best) { best = d; enemy = e; }
            }
            if (enemy != null) return enemy.transform.position + Vector3.up * 0.7f;
            var p = aim; p.y = PetPhys.GroundY(aim) + 0.7f;
            return p;
        }

        private void ThrowAt(Vector3 aim)
        {
            var prop = Player.Carrying;
            Player.Carrying = null;
            var target = ThrowTarget(aim, out _);
            var to = PetPhys.Flat(target - Player.transform.position);
            if (to.sqrMagnitude > 0.01f) Player.transform.rotation = Quaternion.LookRotation(to);
            prop.Throw(target);
        }

        // ───────── 叫寵物回來（Q）─────────
        private void CallPet()
        {
            if (Pet.Mode == PetMode.Downed) { Popup(PetCompanion.Name + "倒下了，走過去按 E 救牠", Player.transform.position + Vector3.up * 2.3f, new Color(1f, 0.6f, 0.5f)); return; }
            Locked = null;
            Pet.Recall();
            Popup(PetCompanion.Name + "，回來！", Player.transform.position + Vector3.up * 2.3f, new Color(1f, 0.85f, 0.4f));
        }

        // ───────── 怪物、口水、爆炸 ─────────
        public PetEnemy SpawnEnemy(EnemyKind kind, Vector3 pos, bool instant = false)
        {
            var e = PetEnemy.Create(this, kind, pos, instant);
            Enemies.Add(e);
            return e;
        }

        public PetProp SpawnProp(PropKind kind, Vector3 groundPos)
        {
            var p = PetProp.Create(this, kind, groundPos);
            Props.Add(p);
            return p;
        }

        public void OnEnemyKilled(PetEnemy e)
        {
            Kills++;
            if (IsWorld)
            {
                int gain = e.Kind == EnemyKind.Grazer ? 2 : 1;
                Materials += gain;
                Popup("打倒了！材料 +" + gain, e.transform.position + Vector3.up * 1.8f, new Color(0.7f, 1f, 0.6f));
            }
            else Popup("打倒了！", e.transform.position + Vector3.up * 1.8f, new Color(0.7f, 1f, 0.6f));
        }

        public void SpawnSpit(Vector3 from, Vector3 target, PetEnemy owner = null)
        {
            var go = PetRoom.Part(transform, PrimitiveType.Sphere, from, Vector3.one * 0.32f, PetRoom.Mat("Spit", new Color(0.55f, 1f, 0.3f)));
            var dir = target - from;
            spits.Add(new PetSpit { Owner = owner, T = go.transform, Velocity = (dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector3.forward) * PetEnemy.SpitSpeed });
        }

        private void StepSpits(float dt)
        {
            for (int i = spits.Count - 1; i >= 0; i--)
            {
                var s = spits[i];
                s.Age += dt;
                var pos = s.T.position;
                var next = pos + s.Velocity * dt;
                bool done = s.Age > 3f;
                if (!done && !Player.Dead && Vector3.Distance(next, Player.transform.position + Vector3.up) < 0.7f && Player.TryHurt(PetEnemy.SpitDamage, pos))
                {
                    Popup("-" + PetEnemy.SpitDamage.ToString("0"), Player.transform.position + Vector3.up * 2.2f, new Color(1f, 0.35f, 0.3f));
                    done = true;
                }
                if (!done && Pet.Mode != PetMode.Downed && Vector3.Distance(next, Pet.transform.position) < 0.55f)
                {
                    Pet.Hurt(PetEnemy.SpitPetDamage, pos, s.Owner);
                    done = true;
                }
                if (!done && PetPhys.LineBlocked(pos, next)) done = true;
                if (done) { Kill(s.T.gameObject); spits.RemoveAt(i); }
                else s.T.position = next;
            }
        }

        public void Boom(Vector3 at, float radius)
        {
            var go = PetRoom.Part(transform, PrimitiveType.Sphere, at, Vector3.one * 0.5f, PetRoom.Mat("Boom", new Color(1f, 0.6f, 0.15f)));
            booms.Add((go.transform, 0f, radius));
            Popup("轟！", at + Vector3.up * 1.5f, new Color(1f, 0.6f, 0.2f), 1.3f);
        }

        private void StepBooms(float dt)
        {
            for (int i = booms.Count - 1; i >= 0; i--)
            {
                var b = booms[i];
                b.age += dt;
                booms[i] = b;
                b.t.localScale = Vector3.one * Mathf.Lerp(0.5f, b.radius * 2f, Mathf.Clamp01(b.age / 0.2f));
                if (b.age > 0.32f) { Kill(b.t.gameObject); booms.RemoveAt(i); }
            }
        }

        // ───────── 大地圖：撤離 ─────────
        private void StepExtraction(float dt)
        {
            bool inZone = PetPhys.FlatDist(Player.transform.position, World.ExitPos) < PetMap.ExtractRadius;
            if (!inZone) { if (ExtractProgress > 0f) Banner("離開撤離點了", 1.5f); ExtractProgress = 0f; return; }
            if (Pet.Mode == PetMode.Downed) { ExtractProgress = 0f; Banner(PetCompanion.Name + "倒下了，先回去救牠才能撤離", 1f); return; }
            ExtractProgress += dt;
            Banner("撤離中… " + Mathf.Max(0f, ExtractTime - ExtractProgress).ToString("0.0") + " 秒（被打會中斷）", 0.5f);
            if (Player.HurtGrace > PetPlayer.HurtGraceTime - 0.1f) ExtractProgress = 0f;
            if (ExtractProgress >= ExtractTime)
            {
                Won = true;
                Banner("撤離成功！帶回 " + Materials + " 個材料　打倒 " + Kills + " 隻　按 R 再玩一次", 999f);
            }
        }

        // ───────── 三波怪 ─────────
        private void StepWaves(float dt)
        {
            if (Lost || Won) return;
            if (IsWorld) { StepExtraction(dt); return; }
            if (Cleared)
            {
                if (PetPhys.FlatDist(Player.transform.position, World.ExitPos) < 1.8f)
                {
                    Won = true;
                    Banner("通關！　打倒 " + Kills + " 隻　按 R 再玩一次", 999f);
                }
                return;
            }
            if (!AutoWaves) return;
            if (WaveActive)
            {
                foreach (var e in Enemies) if (e.Alive) return;
                WaveActive = false;
                foreach (var p in Props) if (p.Kind == PropKind.Barrel && p.State == PropState.Gone) p.Respawn();
                if (Wave >= WaveCount)
                {
                    Cleared = true;
                    PetRoom.SetColor(World.ExitMat, new Color(0.35f, 1f, 0.55f));
                    Banner("清空了！走到北邊發光的出口", 6f);
                }
                else
                {
                    waveTimer = BreakTime;
                    Banner("第 " + Wave + " 波清空！第 " + (Wave + 1) + " 波 " + BreakTime.ToString("0") + " 秒後（桶子補回來了）", BreakTime);
                }
                return;
            }
            waveTimer -= dt;
            if (waveTimer <= 0f) SpawnWave();
        }

        private void SpawnWave()
        {
            Wave++;
            WaveActive = true;
            var plan = WavePlan[Mathf.Clamp(Wave - 1, 0, WavePlan.Length - 1)];
            // 出生點：離玩家最遠的那幾個。
            var pts = new List<Vector3>(PetRoom.SpawnPoints);
            var pp = Player.transform.position;
            pts.Sort((a, b) => PetPhys.FlatDist(b, pp).CompareTo(PetPhys.FlatDist(a, pp)));
            for (int i = 0; i < plan.Length; i++) SpawnEnemy(plan[i], pts[i % pts.Count]);
            Banner("第 " + Wave + " 波！" + WaveHint(Wave), 4f);
        }

        private static string WaveHint(int wave)
        {
            switch (wave)
            {
                case 1: return "紅色衝撞怪：牠蓄力時往旁邊閃讓牠撞牆，再右鍵點牠叫毛球趁破綻咬";
                case 2: return "紫色遠程怪會吐口水：提燈的光球打中可以打斷牠，也可以拿石頭丟";
                default: return "全部一起來！把桶子丟進怪堆裡";
            }
        }

        private static void Kill(Object o)
        {
            if (Application.isPlaying) Destroy(o); else DestroyImmediate(o);
        }
    }
}
