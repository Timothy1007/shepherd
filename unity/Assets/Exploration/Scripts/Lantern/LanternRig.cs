using System.Collections.Generic;
using Shepherd.Battle.UI.Arena;
using UnityEngine;
#if SHEPHERD_URP
using UnityEngine.Rendering.Universal;
#endif

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 第一人稱的手、提燈與身體（灰盒造型）：
    /// - 右手提著提燈，提燈會隨轉頭與走路自然擺動；燈裡的光同時是照明與「顯示真實」的光圈來源。
    /// - 手與提燈畫在獨立的疊加鏡頭（不會穿進牆裡）；身體畫在主鏡頭，低頭看得到。
    /// - 走路時鏡頭有輕微上下晃動（可關閉）。
    /// </summary>
    public sealed class LanternRig
    {
        public const int ViewLayer = 31;
        /// <summary>提燈光的基準半徑（m）。實際形狀是往前偏的蛋形：前方 ×2.1、側面 ×0.85、後方 ×0.7；聚光時前方 ×5.2、側面 ×0.3（越遠越寬）。</summary>
        public static readonly float[] Radii = { 1.3f, 1.6f, 2.0f };
        public static readonly Vector3 NormalShape = new Vector3(2.1f, 0.85f, 0.7f);
        public static readonly Vector3 FocusShape = new Vector3(5.2f, 0.3f, 0.3f);
        /// <summary>側面每公尺變寬的倍率：平常 0.05、聚光 0.13（5 m 外約 1.1 m 寬的錐形）。</summary>
        public const float NormalSpread = 0.05f, FocusSpread = 0.13f;
        /// <summary>放著的提燈：圓形光圈的倍率。</summary>
        public const float PlacedShape = 1.2f;
        /// <summary>聚光（舉高提燈）：0～1 平滑過渡。</summary>
        public float FocusBlend { get; private set; }
        public bool Focus;
        public Light Beam { get; private set; }
        private Transform lanternArm;

        public Camera Camera { get; private set; }
        public Camera ViewCamera { get; private set; }
        public Transform ViewRoot { get; private set; }
        public Transform Hand { get; private set; }
        public Transform LanternPivot { get; private set; }
        /// <summary>Blender 做的左手提燈（美術風格 QA 定稿版）；Resources 裡沒有模型時為 null，用灰盒。</summary>
        public LanternViewmodel Model { get; private set; }
        public Transform Glass { get; private set; }
        public Light Light { get; private set; }
        public Transform Body { get; private set; }
        public readonly List<Renderer> BodyRenderers = new List<Renderer>();
        public readonly List<Renderer> ViewRenderers = new List<Renderer>();
        public readonly List<Material> Materials = new List<Material>();

        public bool On { get; private set; } = true;
        public int RadiusIndex { get; private set; } = 1;
        public float CurrentRadius { get; private set; }
        public bool HeadBob = true;
        /// <summary>步伐式晃動（相位跟移動距離走，幅度很小）。false＝原本的晃動（正式預設）；只在移動手感 QA 打開。</summary>
        public bool GaitBob;
        /// <summary>步伐式晃動的一步長度（公尺）。</summary>
        public float GaitStride = 0.7f;
        private float gaitPhase;
        public float RevealForward = 0.2f;
        public Transform Muzzle { get; private set; }
        public Transform Device { get; private set; }
        private Material deviceGlow;
        private float recoil;
        public Vector3 RevealCenter { get; private set; }

        private FirstPersonController player;
        private Vector2 swing, swingVel;
        private float bobPhase, bobAmount;
        private float lastYaw, lastPitch;
        private Material flame, glassMat;

        /// <summary>光圈大小的倍率（記憶視角：幼年、青春期的光比較小；成人＝1）。光、顯示真實的範圍、光源照射距離一起縮放。</summary>
        public float RadiusScale = 1f;
        /// <summary>
        /// 提燈放在某個地方（例如縫紉機桌上）：光與「顯示真實的範圍」改從那裡發出（圓的，不再跟著視線往前偏），
        /// 手上的提燈收起來、不能聚光。null＝拿在手上。
        /// </summary>
        public Vector3? PlacedAt;
        /// <summary>1＝前面空曠；越小＝提燈越貼近牆（光會調暗）。</summary>
        public float NearWall { get; private set; } = 1f;
        private float lampKeep = -1f;   // 燈往身體收的比例（平滑用；-1＝下一格直接套用）
        private bool placedWas;
        private readonly HashSet<Renderer> hiddenByDesign = new HashSet<Renderer>();
        public float TargetRadius => On ? Radii[RadiusIndex] * RadiusScale * EnergyRadius : 0f;

        // ---------------- 提燈能量（只在 LanternPrototypeQA.EnergyEnabled 時接上；null＝舊行為，完全不變） ----------------
        /// <summary>能量（LanternEnergy）。接上時：玻璃與火焰有細微呼吸、偏低時光圈單向收一點、耗盡時光圈慢慢收合。</summary>
        public LanternEnergy Energy;
        /// <summary>放著的提燈模型的發光網格（能量 QA 才設定）：放著時呼吸與開關也套在它身上。</summary>
        public Renderer PlacedGlow;
        /// <summary>
        /// 細微呼吸（只用在提燈本體的發光：火焰、玻璃、模型的 _Intensity）。不碰點光源亮度、光圈半徑、顯形判定——
        /// 使用者 2026-11-17：舊的呼吸燈讓整個房間和影子跟著閃，不能再那樣。週期約 4 秒、幅度約 ±4%，偏低時約 ±7%。
        /// </summary>
        public float Breath { get; private set; } = 1f;
        public float BreathAmplitude = 0.04f, BreathLowAmplitude = 0.07f;
        private float EnergyRadius => Energy != null ? Energy.RadiusFactor : 1f;
        private MaterialPropertyBlock placedMpb;

        public static LanternRig Build(Camera cam, FirstPersonController player)
        {
            var r = new LanternRig { Camera = cam, player = player };
            r.BuildView();
            r.BuildBody();
            r.lastYaw = player.Yaw;
            r.lastPitch = player.Pitch;
            r.CurrentRadius = r.TargetRadius;
            return r;
        }

        private Material Lit(string name, Color c, float smooth, Color? emission = null, float metallic = 0f)
        {
            var m = ArenaArt.Mat(c, smooth, emission, metallic);
            m.name = name;
            Materials.Add(m);
            return m;
        }

        private Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material m, Vector3? euler, string name, List<Renderer> list, int layer)
        {
            var t = ArenaArt.Prim(type, parent, pos, scale, m, euler, name, false, false);
            t.gameObject.layer = layer;
            list.Add(t.GetComponent<Renderer>());
            return t;
        }

        private void BuildView()
        {
            var sleeve = Lit("LR_Sleeve", new Color(0.16f, 0.15f, 0.17f), 0.15f);
            var skin = Lit("LR_Skin", new Color(0.72f, 0.56f, 0.46f), 0.3f);
            var brass = Lit("LR_Brass", new Color(0.55f, 0.4f, 0.2f), 0.6f, null, 0.8f);
            var iron = Lit("LR_Iron", new Color(0.12f, 0.12f, 0.13f), 0.45f, null, 0.6f);
            glassMat = Lit("LR_Glass", new Color(0.95f, 0.75f, 0.45f), 0.9f, new Color(1.4f, 0.95f, 0.5f));
            flame = Lit("LR_Flame", new Color(1f, 0.85f, 0.6f), 0.2f, new Color(6f, 4.2f, 2.2f));

            ViewRoot = new GameObject("LanternViewModel").transform;
            ViewRoot.SetParent(Camera.transform, false);
            ViewRoot.gameObject.layer = ViewLayer;

            // 左前臂提燈：從畫面左下外側伸進來。
            var arm = new GameObject("LeftArm").transform;
            lanternArm = arm;
            arm.SetParent(ViewRoot, false);
            arm.localPosition = new Vector3(-0.25f, -0.1f, 0.6f);
            arm.localScale = Vector3.one * 0.85f;
            arm.localRotation = Quaternion.identity;
            var foreL = Part(PrimitiveType.Capsule, arm, new Vector3(-0.07f, -0.09f, -0.2f), new Vector3(0.085f, 0.21f, 0.085f), sleeve, new Vector3(62f, 18f, 0f), "Forearm", ViewRenderers, ViewLayer);
            Hand = Part(PrimitiveType.Sphere, arm, new Vector3(0f, -0.01f, 0.02f), new Vector3(0.075f, 0.065f, 0.09f), skin, null, "Hand", ViewRenderers, ViewLayer);
            // 新版：Blender 做的左手＋提燈（掌心朝下握提把、IK 手臂）。有就用它，沒有才用舊的手套模型或灰盒。
            Model = LanternViewmodel.TryBuild(ViewRoot, ViewLayer);
            if (Model != null) { foreL.GetComponent<Renderer>().enabled = false; Hand.GetComponent<Renderer>().enabled = false; }
            // Blender 做的手套與大衣袖子（握著提燈的提把）；有模型就把灰盒的膠囊和圓球藏起來。
            else if (ArmModel("fp_arm_left", arm, new Vector3(0f, -0.03f, 0.02f), new Vector3(0f, 8f, 0f)))
            { foreL.GetComponent<Renderer>().enabled = false; Hand.GetComponent<Renderer>().enabled = false; }

            // 提燈：掛在手下方，以手為支點擺動。
            LanternPivot = new GameObject("LanternPivot").transform;
            LanternPivot.SetParent(arm, false);
            LanternPivot.localPosition = new Vector3(0f, -0.03f, 0.02f);
            var L = LanternPivot;
            Part(PrimitiveType.Cylinder, L, new Vector3(0f, -0.04f, 0f), new Vector3(0.008f, 0.04f, 0.008f), iron, null, "Handle", ViewRenderers, ViewLayer);
            Part(PrimitiveType.Cylinder, L, new Vector3(0f, -0.09f, 0f), new Vector3(0.11f, 0.012f, 0.11f), brass, null, "Cap", ViewRenderers, ViewLayer);
            Part(PrimitiveType.Sphere, L, new Vector3(0f, -0.085f, 0f), new Vector3(0.06f, 0.03f, 0.06f), brass, null, "Dome", ViewRenderers, ViewLayer);
            Glass = Part(PrimitiveType.Cylinder, L, new Vector3(0f, -0.17f, 0f), new Vector3(0.085f, 0.07f, 0.085f), glassMat, null, "Glass", ViewRenderers, ViewLayer);
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * 0.5f + Mathf.PI * 0.25f;
                Part(PrimitiveType.Cylinder, L, new Vector3(Mathf.Cos(a) * 0.046f, -0.17f, Mathf.Sin(a) * 0.046f), new Vector3(0.008f, 0.075f, 0.008f), brass, null, "Bar", ViewRenderers, ViewLayer);
            }
            Part(PrimitiveType.Sphere, L, new Vector3(0f, -0.18f, 0f), new Vector3(0.03f, 0.045f, 0.03f), flame, null, "Light", ViewRenderers, ViewLayer);
            Part(PrimitiveType.Cylinder, L, new Vector3(0f, -0.245f, 0f), new Vector3(0.105f, 0.01f, 0.105f), brass, null, "Base", ViewRenderers, ViewLayer);
            if (Model != null)
            {
                // 灰盒提燈藏起來（物件留著，擺動計算不受影響）；Glass 指到新模型的玻璃中心。
                foreach (var rr in L.GetComponentsInChildren<Renderer>(true)) rr.enabled = false;
                Glass = Model.Glass;
                ViewRenderers.AddRange(Model.Renderers);
            }

            var lg = new GameObject("LanternLight");
            lg.transform.SetParent(L, false);
            lg.transform.localPosition = new Vector3(0f, -0.17f, 0f);
            Light = lg.AddComponent<Light>();
            Light.type = LightType.Point;
            Light.color = new Color(1f, 0.86f, 0.66f);
            Light.intensity = 0.9f;
            Light.range = 4f;
            Light.shadows = LightShadows.Soft;
            Light.shadowNearPlane = 0.25f;

            // 往前照的光（平常較弱，聚光時變強、變窄、變遠）。
            var bg = new GameObject("LanternBeam");
            bg.transform.SetParent(Camera.transform, false);
            bg.transform.localPosition = new Vector3(-0.2f, -0.2f, 0.3f);
            Beam = bg.AddComponent<Light>();
            Beam.type = LightType.Spot;
            Beam.color = new Color(1f, 0.86f, 0.66f);
            Beam.shadows = LightShadows.Soft;
            Beam.shadowNearPlane = 0.2f;

            BuildDevice(sleeve, skin, brass, iron);

            // 手與提燈的補光（只照疊加層），讓手的輪廓在暗處也讀得出來。
            var fill = new GameObject("ViewModelFill").AddComponent<Light>();
            fill.transform.SetParent(Camera.transform, false);
            fill.transform.localPosition = new Vector3(-0.3f, 0.35f, 0.1f);
            fill.type = LightType.Point;
            fill.range = 2f;
            fill.intensity = 0.35f;
            fill.color = new Color(0.75f, 0.8f, 0.95f);
            fill.cullingMask = 1 << ViewLayer;
            fill.shadows = LightShadows.None;

            // 疊加鏡頭只畫手與提燈。
            Camera.cullingMask &= ~(1 << ViewLayer);
            var vc = new GameObject("ViewModelCamera");
            vc.transform.SetParent(Camera.transform, false);
            ViewCamera = vc.AddComponent<Camera>();
            ViewCamera.cullingMask = 1 << ViewLayer;
            ViewCamera.nearClipPlane = 0.01f;
            ViewCamera.farClipPlane = 3f;
            ViewCamera.fieldOfView = 58f;
            ViewCamera.clearFlags = CameraClearFlags.Depth;
            ViewCamera.depth = Camera.depth + 1;
#if SHEPHERD_URP
            if (ShepherdShading.Urp)
            {
                var data = ViewCamera.GetUniversalAdditionalCameraData();
                data.renderType = CameraRenderType.Overlay;
                data.renderShadows = false;
                var baseData = Camera.GetUniversalAdditionalCameraData();
                if (!baseData.cameraStack.Contains(ViewCamera)) baseData.cameraStack.Add(ViewCamera);
            }
#endif
        }

        /// <summary>右手：事務所科學家做的「穩定器」（灰盒造型）。射擊／牽引／復原共用一把，線圈顏色代表目前模式。</summary>
        private void BuildDevice(Material sleeve, Material skin, Material brass, Material iron)
        {
            deviceGlow = Lit("LR_DeviceGlow", new Color(1f, 0.95f, 0.85f), 0.4f, new Color(1.2f, 1f, 0.7f));
            var wood = Lit("LR_DeviceGrip", new Color(0.3f, 0.18f, 0.1f), 0.35f);
            var arm = new GameObject("RightArm").transform;
            arm.SetParent(ViewRoot, false);
            arm.localPosition = LoweredDevice;
            arm.localScale = Vector3.one * 0.85f;
            rightArm = arm;
            var foreR = Part(PrimitiveType.Capsule, arm, new Vector3(0.06f, -0.08f, -0.2f), new Vector3(0.085f, 0.21f, 0.085f), sleeve, new Vector3(68f, -14f, 0f), "ForearmR", ViewRenderers, ViewLayer);
            var handR = Part(PrimitiveType.Sphere, arm, new Vector3(0f, -0.02f, 0f), new Vector3(0.075f, 0.07f, 0.09f), skin, null, "HandR", ViewRenderers, ViewLayer);
            if (ArmModel("fp_arm_right", arm, new Vector3(0f, 0.025f, 0.012f), new Vector3(-12f, 0f, 0f)))
            { foreR.GetComponent<Renderer>().enabled = false; handR.GetComponent<Renderer>().enabled = false; }
            // 拿小東西（杯子、保鮮盒、鐵盒）時東西掛在這裡：右手握拳的位置（穩定器握把那一點）。
            ItemAnchor = new GameObject("ItemAnchor").transform;
            ItemAnchor.SetParent(arm, false);
            ItemAnchor.localPosition = new Vector3(0f, -0.005f, 0.02f);
            ItemAnchor.gameObject.layer = ViewLayer;
            foreach (var r in arm.GetComponentsInChildren<Renderer>(true)) if (r.enabled) rightArmRenderers.Add(r);
            Device = new GameObject("Stabilizer").transform;
            Device.SetParent(arm, false);
            Device.localPosition = new Vector3(0f, 0.02f, 0.02f);
            Part(PrimitiveType.Cube, Device, new Vector3(0f, -0.04f, -0.01f), new Vector3(0.035f, 0.09f, 0.045f), wood, new Vector3(-12f, 0f, 0f), "Grip", ViewRenderers, ViewLayer);
            Part(PrimitiveType.Cube, Device, new Vector3(0f, 0.025f, 0.05f), new Vector3(0.05f, 0.05f, 0.17f), brass, null, "Body", ViewRenderers, ViewLayer);
            Part(PrimitiveType.Cylinder, Device, new Vector3(0f, 0.03f, 0.16f), new Vector3(0.026f, 0.05f, 0.026f), iron, new Vector3(90f, 0f, 0f), "Barrel", ViewRenderers, ViewLayer);
            for (int i = 0; i < 3; i++)
                Part(PrimitiveType.Cylinder, Device, new Vector3(0f, 0.03f, 0.1f + i * 0.035f), new Vector3(0.042f, 0.006f, 0.042f), deviceGlow, new Vector3(90f, 0f, 0f), "Coil", ViewRenderers, ViewLayer);
            Part(PrimitiveType.Sphere, Device, new Vector3(0f, 0.062f, 0.02f), new Vector3(0.03f, 0.03f, 0.03f), deviceGlow, null, "Core", ViewRenderers, ViewLayer);
            Muzzle = new GameObject("Muzzle").transform;
            Muzzle.SetParent(Device, false);
            Muzzle.localPosition = new Vector3(0f, 0.03f, 0.22f);
        }

        /// <summary>載入 Blender 做的手臂模型（Resources/Models/Custom），換成我們自己的材質、放到疊加層。回傳是否成功。</summary>
        private bool ArmModel(string res, Transform parent, Vector3 pos, Vector3 euler)
        {
            var prefab = Resources.Load<GameObject>("Models/Custom/" + res);
            if (prefab == null) return false;
            var inst = Object.Instantiate(prefab, parent, false);
            inst.name = res;
            inst.transform.localPosition = pos;
            inst.transform.localRotation = Quaternion.Euler(euler);
            var glove = Lit("LR_Glove", new Color(0.13f, 0.09f, 0.065f), 0.45f);
            var wool = Lit("LR_Wool", new Color(0.085f, 0.09f, 0.115f), 0.12f);
            var cuff = Lit("LR_Cuff", new Color(0.7f, 0.67f, 0.6f), 0.2f);
            foreach (var t in inst.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = ViewLayer;
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var n = r.sharedMaterial != null ? r.sharedMaterial.name : r.name;
                r.sharedMaterial = n.Contains("Glove") ? glove : n.Contains("Cuff") ? cuff : wool;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                ViewRenderers.Add(r);
            }
            return true;
        }

        /// <summary>穩定器的模式顏色與蓄力亮度（0～1）；active＝正在牽引／復原。</summary>
        public void SetDevice(int mode, float charge, bool active)
        {
            if (deviceGlow == null) return;
            var c = mode == 0 ? new Color(1.3f, 1.05f, 0.7f) : mode == 1 ? new Color(0.6f, 0.95f, 1.4f) : new Color(0.7f, 1.4f, 0.8f);
            float k = 0.6f + charge * 2.4f + (active ? 1.2f : 0f);
            deviceGlow.SetColor("_EmissionColor", c * k);
        }

        public void Recoil() { recoil = 1f; PokeDevice(); }

        private float shake;
        /// <summary>受傷時鏡頭震動（公尺）。</summary>
        public void Shake(float amount) => shake = Mathf.Max(shake, amount);

        private void BuildBody()
        {
            var coat = Lit("LR_Coat", new Color(0.13f, 0.12f, 0.14f), 0.15f);
            var trousers = Lit("LR_Trousers", new Color(0.09f, 0.09f, 0.1f), 0.15f);
            var shoe = Lit("LR_Shoe", new Color(0.05f, 0.04f, 0.04f), 0.5f);
            Body = new GameObject("FirstPersonBody").transform;
            Body.SetParent(player.transform, false);
            Part(PrimitiveType.Capsule, Body, new Vector3(0f, 1.08f, -0.1f), new Vector3(0.4f, 0.36f, 0.26f), coat, null, "Torso", BodyRenderers, 0);
            Part(PrimitiveType.Capsule, Body, new Vector3(-0.1f, 0.45f, -0.04f), new Vector3(0.15f, 0.42f, 0.15f), trousers, null, "LegL", BodyRenderers, 0);
            Part(PrimitiveType.Capsule, Body, new Vector3(0.1f, 0.45f, -0.04f), new Vector3(0.15f, 0.42f, 0.15f), trousers, null, "LegR", BodyRenderers, 0);
            Part(PrimitiveType.Cube, Body, new Vector3(-0.1f, 0.04f, 0.04f), new Vector3(0.1f, 0.08f, 0.26f), shoe, null, "ShoeL", BodyRenderers, 0);
            Part(PrimitiveType.Cube, Body, new Vector3(0.1f, 0.04f, 0.04f), new Vector3(0.1f, 0.08f, 0.26f), shoe, null, "ShoeR", BodyRenderers, 0);
        }

        public void Toggle() { On = !On; toggleShow = 1.4f; }
        public void SetOn(bool on) { if (on != On) toggleShow = 1.4f; On = on; }
        /// <summary>把提燈舉進畫面一下（能量偏低的提醒：讓玩家看到燈變弱）。</summary>
        public void ShowLantern(float seconds) => toggleShow = Mathf.Max(toggleShow, seconds);

        /// <summary>
        /// 電量偏低時「舉起來看一下燈」（使用者 2026-12-08）：燈抬到畫面中間、靠近臉、轉過來對著自己，
        /// 輕輕晃一下看火苗（火苗閃兩下），然後放回去。整段約 2.4 秒。
        /// </summary>
        public void CheckLantern() { checkT = 0f; }
        public const float CheckSeconds = 2.4f;
        /// <summary>舉燈查看的程度（0～1，平順起落）。</summary>
        public float CheckBlend { get; private set; }
        /// <summary>舉燈查看已經過了幾秒（沒在看＝-1）。</summary>
        public float CheckTime => checkT;
        private float checkT = -1f;

        /// <summary>提燈在畫面裡的程度（0＝收在畫面外、1＝舉起來）。</summary>
        public float LanternShown { get; private set; }
        /// <summary>右手與穩定器在畫面裡的程度。</summary>
        public float DeviceShown { get; private set; }
        /// <summary>近看、演出時把手全部收起來。</summary>
        public bool HideHands;
        private float toggleShow, deviceShow;
        private Transform rightArm;
        /// <summary>
        /// 右手拿著一件小東西（使用者 2026-12-08：拿起杯子卻看不到手很怪）。拿著時右手（不帶穩定器）舉到畫面右下，
        /// 東西握在 ItemAnchor；一樓也一樣（穩定器不出現，只有手）。提燈放下時其他手都不畫，這隻手照樣畫。
        /// </summary>
        public bool HoldingItem;
        public Transform ItemAnchor { get; private set; }
        public float ItemShown { get; private set; }
        public static readonly Vector3 HoldItemPose = new Vector3(0.21f, -0.24f, 0.44f);
        private readonly List<Renderer> rightArmRenderers = new List<Renderer>();
        public static readonly Vector3 LoweredLantern = new Vector3(-0.32f, -0.62f, 0.45f);
        public static readonly Vector3 LoweredDevice = new Vector3(0.3f, -0.62f, 0.32f);
        public static readonly Vector3 RaisedDevice = new Vector3(0.2f, -0.15f, 0.46f);
        /// <summary>做事的時候叫一下：右手伸出來，做完約一秒後收回去。</summary>
        public void PokeDevice(float seconds = 1.1f) { if (DeviceAllowed) deviceShow = Mathf.Max(deviceShow, seconds); }
        /// <summary>
        /// 右手的穩定器（槍）可以出現嗎。使用者 2026-11-16：一樓用不到，只有戰鬥時才拿出來；
        /// 收起來時，牽引／復原的光束改從提燈發出。
        /// </summary>
        public bool DeviceAllowed = true;
        /// <summary>光束的起點：拿著穩定器時從槍口，收起來時從提燈。</summary>
        public Vector3 BeamOrigin => DeviceAllowed && Muzzle != null ? Muzzle.position : Light != null ? Light.transform.position : Camera.transform.position;
        public void CycleRadius() => RadiusIndex = (RadiusIndex + 1) % Radii.Length;
        public void SetRadius(int i) => RadiusIndex = Mathf.Clamp(i, 0, Radii.Length - 1);

        /// <summary>每個影格：鏡頭跟隨眼睛、晃動、提燈擺動、更新光圈。</summary>
        public void Tick(float dt, float time)
        {
            if (dt <= 0f) dt = 1f / 60f;
            float speed = player.LastHorizontalSpeed;
            float moving = Mathf.Clamp01(speed / 1.5f);
            Vector3 bob;
            if (GaitBob)
            {
                // 步伐式晃動（移動手感 QA）：相位跟著「走了多遠」走，一步 GaitStride 公尺；停下來就停在原地，不會空轉。
                // 一步上下一次（約 ±0.8 cm），兩步左右一次（約 ±0.5 cm），沒有翻滾，避免暈。
                gaitPhase += speed * dt / GaitStride * Mathf.PI;
                bobAmount = Mathf.MoveTowards(bobAmount, HeadBob ? Mathf.Clamp01(speed / 1.2f) : 0f, dt * 5f);
                bob = new Vector3(Mathf.Sin(gaitPhase) * 0.005f, (Mathf.Abs(Mathf.Sin(gaitPhase)) - 0.64f) * 0.016f, 0f) * bobAmount;
                bobPhase = gaitPhase;
            }
            else
            {
                bobAmount = Mathf.MoveTowards(bobAmount, HeadBob ? moving : 0f, dt * 3f);
                bobPhase += dt * Mathf.Lerp(4f, 9f, Mathf.Clamp01(speed / 3f));
                bob = new Vector3(Mathf.Cos(bobPhase * 0.5f) * 0.012f, Mathf.Abs(Mathf.Sin(bobPhase * 0.5f)) * 0.022f - 0.011f, 0f) * bobAmount;
            }
            shake = Mathf.MoveTowards(shake, 0f, dt * 0.35f);
            var jolt = shake > 0f ? new Vector3(Mathf.Sin(time * 61f), Mathf.Sin(time * 47f + 1.3f), 0f) * shake : Vector3.zero;
            Camera.transform.position = player.EyePosition + player.ViewRotation * (bob + jolt);
            Camera.transform.rotation = player.ViewRotation;
            if (ViewCamera != null) ViewCamera.fieldOfView = Camera.fieldOfView;

            // 提燈擺動：轉頭時往反方向甩、走路時前後晃；阻尼彈簧。
            float dYaw = Mathf.DeltaAngle(lastYaw, player.Yaw), dPitch = player.Pitch - lastPitch;
            lastYaw = player.Yaw;
            lastPitch = player.Pitch;
            var push = new Vector2(dPitch * 0.9f + Mathf.Sin(bobPhase) * 2.2f * moving, -dYaw * 1.2f);
            var target = Vector2.ClampMagnitude(push, 22f);
            swingVel += (target - swing) * 60f * dt - swingVel * 9f * dt;
            swing += swingVel * dt;
            swing = Vector2.ClampMagnitude(swing, 28f);
            LanternPivot.localRotation = Quaternion.Euler(swing.x, 0f, swing.y);
            ViewRoot.localPosition = new Vector3(0f, -bob.y * 0.6f, 0f);
            recoil = Mathf.MoveTowards(recoil, 0f, dt * 6f);
            if (Device != null) Device.localRotation = Quaternion.Euler(-recoil * 14f, 0f, 0f);

            // 聚光：把燈舉高、往前；光變成細長光束。
            FocusBlend = Mathf.MoveTowards(FocusBlend, Focus && On && PlacedAt == null ? 1f : 0f, dt * 4f);
            float fb = Mathf.SmoothStep(0f, 1f, FocusBlend);
            // 平常畫面乾淨（使用者同意的做法）：提燈收在畫面左下角外面，只看得到它的光；
            // 聚光、開關提燈的時候舉進畫面。右手和穩定器只在做事（射擊、抓、復原、按 E）的時候伸出來。
            toggleShow = Mathf.Max(0f, toggleShow - dt);
            deviceShow = Mathf.Max(0f, deviceShow - dt);
            if (checkT >= 0f)
            {
                checkT += dt;
                if (checkT >= CheckSeconds || !On || PlacedAt != null || HideHands) checkT = -1f;
            }
            float cu = checkT < 0f ? 1f : checkT / CheckSeconds;
            CheckBlend = checkT < 0f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(cu / 0.22f)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((cu - 0.72f) / 0.28f)));
            bool wantLantern = !HideHands && On && PlacedAt == null && (Focus || toggleShow > 0f || checkT >= 0f);
            LanternShown = Mathf.MoveTowards(LanternShown, wantLantern ? 1f : 0f, dt * (wantLantern ? 3.5f : 2f));
            if (!DeviceAllowed) deviceShow = 0f;
            DeviceShown = Mathf.MoveTowards(DeviceShown, !HideHands && DeviceAllowed && deviceShow > 0f ? 1f : 0f, dt * (deviceShow > 0f ? 5f : 2.2f));
            float ls = Mathf.SmoothStep(0f, 1f, LanternShown), ds = Mathf.SmoothStep(0f, 1f, DeviceShown);
            var raised = Vector3.Lerp(new Vector3(-0.25f, -0.1f, 0.6f), new Vector3(-0.21f, -0.04f, 0.64f), fb);
            if (lanternArm != null) lanternArm.localPosition = Vector3.Lerp(LoweredLantern, raised, ls);
            ItemShown = Mathf.MoveTowards(ItemShown, HoldingItem && !HideHands ? 1f : 0f, dt * 5f);
            float its = Mathf.SmoothStep(0f, 1f, ItemShown);
            if (rightArm != null) rightArm.localPosition = Vector3.Lerp(Vector3.Lerp(LoweredDevice, RaisedDevice, ds), HoldItemPose, its);
            if (Device != null) Device.gameObject.SetActive(!HoldingItem);

            // 光：開關時光圈平滑展開／收合；亮度固定（使用者 2026-11-17：不要呼吸燈，一亮一暗會讓整個房間跟著閃）。
            // 能量耗盡：光圈約 1.5 秒慢慢收合（不閃、不晃）；平常開關仍是很快的展開／收合。
            CurrentRadius = Mathf.MoveTowards(CurrentRadius, TargetRadius, dt * (Energy != null && Energy.Fading ? 1.4f : 9f));
            const float breathe = 1f;   // 點光源與光圈不呼吸（保持房間、影子、顯形穩定）
            float k = CurrentRadius / Mathf.Max(0.01f, Radii[RadiusIndex] * RadiusScale);
            if (Energy != null)
            {
                // 兩個慢正弦疊在一起（約 4.3 秒與 2.9 秒），看起來像火焰自然起伏，不規則但不跳。
                float amp = Mathf.Lerp(BreathAmplitude, BreathLowAmplitude, Energy.LowBlend);
                float w = 0.65f * Mathf.Sin(time * (2f * Mathf.PI / 4.3f)) + 0.35f * Mathf.Sin(time * (2f * Mathf.PI / 2.9f) + 1.1f);
                Breath = 1f - amp + amp * w;   // 約 1−2amp ～ 1
            }
            else Breath = 1f;
            Light.enabled = CurrentRadius > 0.01f;
            float lightLv = Energy != null ? Energy.LightLevel : 1f;
            Light.intensity = 0.9f * breathe * Mathf.Clamp01(k) * Mathf.Lerp(1f, 0.35f, fb) * lightLv;
            Light.range = Mathf.Max(0.5f, CurrentRadius * 2f);
            Beam.enabled = Light.enabled && PlacedAt == null;
            Beam.intensity = Mathf.Lerp(0.7f, 2.6f, fb) * breathe * Mathf.Clamp01(k) * lightLv;
            Beam.range = CurrentRadius * Mathf.Lerp(NormalShape.x, FocusShape.x, fb) * 1.25f;
            Beam.spotAngle = Mathf.Lerp(95f, 30f, fb);
            Beam.innerSpotAngle = Beam.spotAngle * 0.45f;
            // 燈火有多旺看燈本身（使用者 2026-12-09：燈的 UI 要凸顯燈）：能量越少，火焰和玻璃越暗；光圈不變。
            float flameLv = Energy != null ? Energy.FlameLevel : 1f;
            flame.SetColor("_EmissionColor", new Color(6f, 4.2f, 2.2f) * Mathf.Lerp(0.05f, 1f, Mathf.Clamp01(k)) * Breath * flameLv);
            glassMat.SetColor("_EmissionColor", new Color(1.4f, 0.95f, 0.5f) * Mathf.Lerp(0.05f, 1f, Mathf.Clamp01(k)) * Breath * flameLv);
            // 新版手與提燈：平常垂在畫面外，開關燈或聚光時舉起來（同一個 LanternShown／聚光程度）。
            // 舉燈查看時火苗閃兩下（只有燈本體，房間的光不跟著閃）。
            float sputter = checkT < 0f ? 1f : 1f - 0.45f * CheckBlend * Mathf.Max(0f, Mathf.Sin(checkT * 9.5f)) * Mathf.Max(0f, Mathf.Sin(checkT * 3.1f + 0.4f));
            if (Model != null) Model.Tick(Camera.transform, player, dt, time, LanternShown, FocusBlend, Mathf.Clamp01(k) * Breath * sputter * flameLv, CheckBlend, Mathf.Max(0f, checkT));
            if (PlacedGlow != null)
            {
                if (placedMpb == null) placedMpb = new MaterialPropertyBlock();
                PlacedGlow.GetPropertyBlock(placedMpb);
                placedMpb.SetFloat("_Intensity", Mathf.Lerp(0.18f, 1.5f, Mathf.Clamp01(k) * Breath * flameLv));
                PlacedGlow.SetPropertyBlock(placedMpb);
            }

            // 光和顯示真實的範圍固定從「提燈原本在的位置」算起（提燈收起來時光還是在那裡）。
            // 提燈放下時，手（與手上的提燈模型）整個不畫（低頭時才不會看到空手還維持提燈的姿勢）。
            if (PlacedAt.HasValue != placedWas)
            {
                placedWas = PlacedAt.HasValue;
                // 拿回提燈時只恢復「本來就該畫」的部分：舊的灰盒手臂和提燈是刻意藏起來的，不能一起打開（否則會出現兩隻手）。
                if (placedWas) { hiddenByDesign.Clear(); foreach (var r in ViewRenderers) if (r != null && !r.enabled) hiddenByDesign.Add(r); }
                foreach (var r in ViewRenderers) if (r != null) r.enabled = !placedWas && !hiddenByDesign.Contains(r);
            }
            // 拿著小東西的右手：提燈放下（其他手都藏起來）時也要畫。
            if (placedWas) foreach (var r in rightArmRenderers) if (r != null) r.enabled = HoldingItem;
            if (PlacedAt.HasValue)
            {
                // 放著的提燈：往四周均勻照（半徑約等於手持時往前照的一半）。
                Light.transform.position = PlacedAt.Value;
                RevealCenter = PlacedAt.Value;
                LanternReveal.SetSphere(RevealCenter, CurrentRadius);
                LanternReveal.SetShape(Camera.transform.forward, Vector3.one * PlacedShape, 0f);
                return;
            }
            var lampLocal = Vector3.Lerp(new Vector3(-0.25f, -0.27f, 0.6f), new Vector3(-0.21f, -0.21f, 0.64f), fb);
            // 貼著牆或箱子時（例如站在紙箱上、臉靠近電箱）：燈往身體這邊收，不要穿進牆裡；光也調暗，免得一整片白。
            var eye = Camera.transform.position;
            var lampDir = Camera.transform.TransformDirection(lampLocal);
            float lampLen = lampDir.magnitude;
            float keepWant = 1f, nearWant = 1f;
            if (Physics.SphereCast(eye, 0.06f, lampDir / lampLen, out var wallHit, lampLen + 0.25f, ~(1 << ViewLayer), QueryTriggerInteraction.Ignore))
            {
                keepWant = Mathf.Clamp(wallHit.distance - 0.12f, 0.15f, lampLen) / lampLen;
                nearWant = Mathf.Clamp01((wallHit.distance - 0.1f) / (lampLen + 0.15f));
            }
            // 2026-12-08：經過門框時偵測一下有、一下沒有，燈的位置和亮度瞬間跳動＝「門框閃光」。
            // 改成平滑：往身體收很快（不穿牆），放回去慢一點；亮度也跟著慢慢變。
            if (lampKeep < 0f) { lampKeep = keepWant; NearWall = nearWant; }
            else
            {
                lampKeep = keepWant < lampKeep ? Mathf.MoveTowards(lampKeep, keepWant, dt * 6f) : Mathf.MoveTowards(lampKeep, keepWant, dt * 1.5f);
                NearWall = Mathf.MoveTowards(NearWall, nearWant, dt * 1.5f);
            }
            lampLocal *= lampKeep;
            Light.intensity *= Mathf.Lerp(0.6f, 1f, NearWall);
            var lampAt = Camera.transform.TransformPoint(lampLocal);
            Light.transform.position = lampAt;
            RevealCenter = lampAt + Camera.transform.forward * RevealForward;
            LanternReveal.SetSphere(RevealCenter, CurrentRadius);
            LanternReveal.SetShape(Camera.transform.forward, Vector3.Lerp(NormalShape, FocusShape, fb), Mathf.Lerp(NormalSpread, FocusSpread, fb));
        }

        /// <summary>立即套用目前開關與光圈（測試、截圖用）。</summary>
        public void Snap()
        {
            CurrentRadius = TargetRadius;
            lampKeep = -1f;
            Tick(0f, 0f);
        }

        public void Destroy()
        {
            if (ViewRoot != null) ArenaArt.Kill(ViewRoot.gameObject);
            if (ViewCamera != null) ArenaArt.Kill(ViewCamera.gameObject);
            if (Body != null) ArenaArt.Kill(Body.gameObject);
            foreach (var m in Materials) ArenaArt.Kill(m);
            Materials.Clear();
            LanternReveal.Clear();
        }
    }
}
