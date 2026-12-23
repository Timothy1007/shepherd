using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 序章：陶匠工坊（使用者 2026-12-10 同意的設計）。
    /// 主線：最小那顆在冷掉的窯裡醒來 → 吸一口餘燼 → 從煙道鑽出去 → 推木箱讓中間那顆跳下來 → 兩顆一起推開碎磚、救出最大那顆
    /// → 把柴推進窯口 → 三顆疊起來踩風箱，火越燒越旺 → 把火吸進身體 → 打開活板門下地窖（全黑）→ 拆開，讓最小那顆鑽進窄縫把毛球推出來
    /// → 麵包頂在頭上帶去給毛球 → 帶著火和毛球從東牆的缺口離開。
    /// 每個能力只教一次，都靠玩出來，不靠文字說明；順序只有合理的前提，其他自由。
    /// 弱提示（飄著的暖色灰塵）只出現在「現在做了會有進展」的東西上。
    /// </summary>
    public sealed partial class PetGame
    {
        public enum RuinStage { Dark, Ember, MidFound, BigFound, WoodIn, Roaring, Absorbed, MofuFreed, HasBread, Fed, Leaving }

        public bool IsRuins { get; private set; }
        /// <summary>目前走到最遠的進度（只是摘要；順序是自由的）。</summary>
        public RuinStage Stage { get; private set; }
        public bool PetFree => !IsRuins || Stage >= RuinStage.Fed;
        public float DarkRadius { get; private set; }
        public float Fade { get; private set; } = 1f;
        public const float RuinReach = 1.5f, RuinSpeed = 0.45f, RuinPushBase = 0.62f, MofuScale = 0.5f, HopMax = 0.46f;   // 使用者 2026-12-11：一般走路慢 27%（推東西的速度不變）

        public bool EmberTaken { get; private set; }
        public bool MidFound { get; private set; }
        public bool BigFound { get; private set; }
        public bool BricksCleared => BigFound;
        public bool WoodIn { get; private set; }
        public int Pumps { get; private set; }
        public bool Roaring => Pumps >= 3;
        public bool FireAbsorbed { get; private set; }
        public bool HatchOpen { get; private set; }
        public bool InCellar { get; private set; }
        public bool MofuFreed { get; private set; }
        public bool HasBread { get; private set; }
        public bool Fed { get; private set; }
        public bool CrateReady => ruin != null && PetPhys.FlatDist(ruin.Crate.T.position, PetRuins.CrateSpot) < 0.45f;
        /// <summary>跳上去、拆開／合體的動畫中、轉場中：不能走。</summary>
        public bool RuinsLock => IsRuins && (hopT < 1f || transitT >= 0f || (Trio != null && Trio.Busy) || absorbing || feedT >= 0f || (Trio != null && Trio.PuffT > 0f));

        private PetRuins.Refs ruin;
        private PetTrio.Group midLost, bigLost;
        // 保留首次求救和受驚反應，拉開同一段探索中的重複提醒。
        private const float WhimperRepeatSeconds = 18f, ScaredRepeatSeconds = 12f;
        private const float WorkshopKeyFadeSeconds = .28f;
        private float workshopKeyTime;
        private string lastWorkshopPrompt;

        private float darkTarget, whimperT = 14f, fireLevel, fireTarget, clearT, hatchT, pumpT, pumpCd, bundleT;
        private float hopT = 1f, blockedT, transitT = -1f;
        private Vector3 hopFrom, hopTo, lastPos, mofuSpot, lastMoveWorld;
        private System.Action transitDo;
        private bool heardWhimper, pushedThisFrame;
        private int breadBall = -1;
        private Color moonCol, ambSky, ambEq, ambGround; private float moonInt;
        private static readonly int DarkId = Shader.PropertyToID("_PetDark");

        private struct RuinAct { public Vector3 Pos; public float Extra, Bias; public string Prompt; public System.Action Do; }
        private readonly List<RuinAct> acts = new List<RuinAct>();
        private enum Hint { Ember, Flue, Crate, Mid, Bricks, Bundle, Pedal, Absorb, Hatch, Gap, Mofu, Bread, Exit }
        private readonly Dictionary<Hint, ParticleSystem> hints = new Dictionary<Hint, ParticleSystem>();

        public static PetGame CreateRuins(bool useMainCamera)
        {
            var game = new GameObject("PetGame").AddComponent<PetGame>();
            game.IsWorld = true;
            game.IsRuins = true;
            game.Build(useMainCamera);
            return game;
        }

        private void InitRuins()
        {
            ruin = PetRuins.Built;
            Stage = RuinStage.Dark;
            DarkRadius = darkTarget = PetRuins.DarkStart;
            if (ruin.MoteMat != null)
                foreach (Hint h in System.Enum.GetValues(typeof(Hint)))
                {
                    var ps = PetRuins.Motes(ruin.Root, "Hint" + h, ruin.MoteMat, Vector3.down * 50f, 0.25f, 30);
                    var m = ps.main;
                    m.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
                    m.startSize = new ParticleSystem.MinMaxCurve(0.035f, 0.07f);
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.88f, 0.55f, 0.75f), new Color(1f, 0.96f, 0.8f, 0.5f));
                    var em = ps.emission; em.rateOverTime = 8f;
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                    vel.x = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f); vel.y = new ParticleSystem.MinMaxCurve(0.04f, 0.12f); vel.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);
                    var noise = ps.noise; noise.enabled = true; noise.strength = 0.15f; noise.frequency = 0.5f;
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    hints[h] = ps;
                }
            // 只是看看的東西：更淡的閃光點點（使用者 2026-12-11：交互物都要有）。
            if (ruin.MoteMat != null)
                foreach (var (pos, _) in PetRuins.Looks)
                {
                    var ps = PetRuins.Motes(ruin.Root, "LookGlint", ruin.MoteMat, pos + Vector3.up * 0.45f, 0.22f, 12);
                    var m = ps.main;
                    m.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
                    m.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.045f);
                    m.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.8f, 0.45f), new Color(1f, 1f, 0.9f, 0.3f));
                    var em = ps.emission; em.rateOverTime = 2f;
                    var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
                    vel.x = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f); vel.y = new ParticleSystem.MinMaxCurve(0.02f, 0.06f); vel.z = new ParticleSystem.MinMaxCurve(-0.02f, 0.02f);
                }
        }

        /// <summary>鏡頭、光線、三顆球、毛球的初始狀態（Build 最後呼叫）。</summary>
        private void SetupRuinsLook()
        {
            var cam0 = Rig.Camera;
            Rig.UseDioramaView();
            // 偽立體（使用者 2026-12-10）：很窄的鏡頭從很遠看＝幾乎沒有透視，像在看一個模型；畫面固定框住整塊小景，縮放範圍很小。
            if (cam0 != null) cam0.fieldOfView = WorkshopFov;
            Rig.Distance = 36f; Rig.MinDistance = 30f; Rig.MaxDistance = 40f;
            Rig.Anchor = HallAnchor; Rig.AnchorPull = WorkshopAnchorPull;
            var cam = Rig.Camera;
            cam.backgroundColor = Color.black;
            RenderSettings.fog = false;
            RenderSettings.ambientSkyColor = ambSky = new Color(0.12f, 0.15f, 0.24f);
            RenderSettings.ambientEquatorColor = ambEq = new Color(0.1f, 0.11f, 0.15f);
            RenderSettings.ambientGroundColor = ambGround = new Color(0.08f, 0.08f, 0.1f);
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { l.color = moonCol = new Color(0.62f, 0.7f, 1f); l.intensity = moonInt = 0.62f; l.shadows = LightShadows.Soft; l.shadowStrength = 1f; l.transform.rotation = PetRuins.MoonRotation; }
            Player.SpeedScale = RuinSpeed;
            // 毛球縮小（主角約 1 m），卡在地窖的陶缸後面。
            var mofu = Pet.Body.Find("CozyMofu");
            if (mofu != null)
            {
                mofu.localScale *= MofuScale; mofu.localPosition = new Vector3(0f, -0.55f, 0f);
                mofuT = mofu; mofuBase = mofu.localScale / MofuScale; mofuRends = mofu.GetComponentsInChildren<Renderer>();
                Pet.Body.localRotation = Quaternion.identity; Pet.Body.localScale = Vector3.one;
                mofuBottom0 = MofuBottom() - Pet.transform.position.y;   // 原本大小站著時腳底的高度（吃完麵包後的行為用這個）
                mofuSize = MofuSmall; ApplyMofuSize();
            }
            Pet.Body.gameObject.SetActive(true);
            mofuSpot = PetRuins.MofuNook;
            Pet.transform.position = mofuSpot + Vector3.up * 0.28f;
            // 另外兩顆散落在工坊裡：中間那顆卡在晾坯架最上層、最大那顆半埋在窯口的碎磚裡。
            if (Trio != null)
            {
                if (Application.isPlaying) PinkWorkshop.Attach(this);
                Trio.Gates.Add(ruin.FlueGate);
                Trio.Gates.Add(ruin.GapGate);
                midLost = Trio.Strand(1, PetRuins.MidShelf, 270f, PetTrio.Pose.Shelf);
                bigLost = Trio.Strand(0, PetRuins.OnGround(PetRuins.BigPos), 200f, PetTrio.Pose.Buried);
                Player.Teleport(PetRuins.OnGround(PetRuins.StartPos, 0.05f), 200f);
            }
            lastPos = Player.transform.position;
            // 山洞通道：進入缺口後轉入側面剖視
            float x0 = 4.6f; var zc = PetRuins.ExitPos.z;
            // 管道從 DuctX0 開始微微往下斜（使用者 2026-12-17）：三顆球照著這條路線的高度滾下去
            float ductDrop = (PetRuins.TunnelX1 - PetRuins.DuctX0) * PetRuins.DuctSlope;
            SetupTunnel(new[] { new Vector3(x0, 0f, zc), new Vector3(PetRuins.DuctX0, 0f, zc), new Vector3(PetRuins.TunnelX1, -ductDrop, zc) },
                PetRuins.ExitPos.x - 0.2f - x0, PetRuins.DuctX0 - x0, PetRuins.TunnelX1 - x0, float.MaxValue, PetRuins.CutX - x0);
            TunnelCamBase(WorkshopFov, 1f);
            Fade = 1f;
            Banner("……好暗。這裡是……哪裡？", 7f);
            ApplyDark();
        }

        // 使用者 2026-12-22 試玩後選定：比原本（15°、高原 22°）放大 1.7 倍，三顆球約佔畫面高 14%。只收窄視角，朝向、距離、滾輪範圍不變。
        // 換算：2·atan(tan(原視角/2)/1.7)
        public const float WorkshopFov = 8.86f, HighlandFov = 13.05f;
        /// <summary>原本只跟主角三成，放大後走到牆邊會出畫面；1−0.7/1.7，讓主角在畫面上的位置跟放大前一樣。</summary>
        public const float WorkshopAnchorPull = 0.588f;
        private static readonly Vector3 HallAnchor = new Vector3(-0.8f, 0.6f, -0.1f);

        private void ApplyDark()
        {
            bool lit = InCellar || InTunnel;   // 山洞通道（使用者 2026-12-12）跟地下室一樣：靠身上的火照路
            if (Trio != null) { Trio.CastLight = lit; Trio.LightRangeScale = InCellar ? 0.6f : 1f; Trio.Steer = InCellar ? CellarSteer : KilnSteer;
                // 窄縫（使用者 2026-12-11）：地下室的牆洞、樓上窯的煙道。叫回來時隔著縫就拆開，一顆一顆擠過去再疊回來
                Trio.NeedSqueeze = InCellar ? AcrossPartition : AcrossKiln;
                Trio.SqueezeAt = InCellar ? PetRuins.GapPos : PetRuins.FluePos;
                Trio.SqueezeCols.Clear();
                foreach (var nm in InCellar ? new[] { "CellarBlocksS", "CellarBlocksN", "GapGate" } : new[] { "KilnWestA", "KilnWestB", "FlueGate" }) { var go = GameObject.Find(nm); if (go != null) Trio.SqueezeCols.Add(go.GetComponent<Collider>()); } }   // 使用者 2026-12-11：工坊裡不要打光（窯火已經照亮了），只有地下室靠身上的火照路
            if (lit) { Shader.SetGlobalVector(DarkId, Vector4.zero); return; }
            var c = WoodIn ? PetRuins.FirePos : Player.transform.position;
            Shader.SetGlobalVector(DarkId, new Vector4(c.x, c.y, c.z, third != null ? Mathf.Max(DarkRadius, ThirdPersonSight) : DarkRadius));
        }

        private void OnDestroy()
        {
            if (IsRuins) Shader.SetGlobalVector(DarkId, Vector4.zero);
        }

        private void Reach(RuinStage s) { if (s > Stage) Stage = s; }

        private void StepRuins(float dt, PetInput input, bool control)
        {
            // 轉場（下地窖、爬上來）：畫面變黑 → 換地方 → 變亮。
            if (transitT >= 0f)
            {
                transitT += dt;
                if (transitDo != null && transitT >= 0.4f) { var d = transitDo; transitDo = null; d(); }
                Fade = transitT < 0.4f ? transitT / 0.4f : Mathf.Clamp01(1f - (transitT - 0.5f) / 0.5f);
                if (transitT > 1.0f) transitT = -1f;
            }
            else Fade = Mathf.Max(0f, Fade - dt / 1.6f);
            DarkRadius = Mathf.MoveTowards(DarkRadius, darkTarget, dt * (darkTarget > DarkRadius ? 4f : 2f));
            ApplyDark();
            StepFire(dt);
            StepProps(dt);
            Trio?.Step(dt);
            pushedThisFrame = false;
            var pp = Player.transform.position;
            var previousPrompt = lastWorkshopPrompt;
            lastWorkshopPrompt = null;
            var previousAnchor = promptAt;
            Prompt = null; promptAt = null;

            if (Stage == RuinStage.Leaving) return;
            if (Trio == null) return;
            if (RollingOut) { StepRollOut(dt); return; }   // 鑽出山洞的過場（PetGame.CaveTumble.cs）

            // 窄縫：只有單獨一顆最小的鑽得過去。
            ruin.FlueGate.enabled = !Trio.SmallOnly;
            ruin.GapGate.enabled = !Trio.SmallOnly;

            bool free = control && !RuinsLock;
            if (free && input.Split)
            {
                if (!Trio.SplitNext(out var why) && why != null) Banner(why, 4f);
            }
            if (free && input.Switch) Trio.SwitchNext();
            if (free && input.SelectBall > 0) Trio.Select(input.SelectBall - 1);
            if (control && input.Call && Trio.CallAll() > 0) Popup("♪", pp + Vector3.up * (Trio.Height + 0.35f), new Color(1f, 0.9f, 0.6f), 1.2f);

            StepAbsorb(dt, control && input.GrabHeld);
            StepFeed(dt);
            StepFuse(dt);
            if (free || held != null) StepHold(dt);
            StepHop(dt, free);
            if (InCellar) { StepWater(); StepMofuFollow(dt); StepWallLip(dt); }
            else StepMofuFlyUp(dt);
            pp = Player.transform.position;

            // 地板下面的聲音（毛球救出來之前）
            if (!MofuOut)
            {
                whimperT -= dt;
                if (whimperT <= 0f)
                {
                    whimperT = WhimperRepeatSeconds;
                    var at = InCellar ? mofuSpot + Vector3.up * 0.7f : PetRuins.TrapPos + Vector3.up * 0.5f;
                    Noise(MofuWhimper, at);   // 看不到是誰，只聽到聲音：發抖的顏文字
                    if (!heardWhimper && !InCellar) { heardWhimper = true; Banner("……地板下面，好像有什麼聲音？", 5f); }
                }
            }

            // 這一幀能做的事（離得最近的那個）
            acts.Clear();
            int n = Trio.ActiveCount;
            if (!InCellar)
            {
                if (!EmberTaken)
                    Act(PetRuins.FirePos, 0.2f, emberP > 0f ? "E 按住 繼續吸" : "E 按住 吸一口餘燼", () => StartAbsorb(true));
                if (!MidFound)
                {
                    var below = new Vector3(PetRuins.MidShelf.x - 0.5f, 0f, PetRuins.MidShelf.z);
                    // 木箱墊好、放開以後，架上那顆會自己跳下來（StepFuse），不用再按 E
                    if (!CrateReady || held != null) Act(below, 0.4f, "E 叫它", () => Banner("太高了……牠自己下不來。要是下面有東西能墊腳就好了。", 6f));
                }
                // 窯外才會跳碎磚／窯口的提示（使用者 2026-12-11：在窯裡面別跳）
                bool inKiln = pp.x > 0.2f && pp.x < 3.3f && pp.z > 1.5f;
                if (inKiln) { }
                else if (!BigFound)
                {
                    if (n >= 2) Act(PetRuins.BrickPos, 0.3f, "E 一起推開碎磚", ClearBricks);
                    else Act(PetRuins.BrickPos, 0.3f, "E 推推看", () => Banner("推不動……底下好像有什麼在動？", 6f));
                }
                else if (!WoodIn) Act(PetRuins.MouthPos, 0.1f, "E 看看窯口", () => Banner("只剩一點餘燼了……得餵點柴。", 5f));
                else if (!Roaring) Act(PetRuins.MouthPos, 0.1f, "E 看看窯口", () => Banner("火還太小……旁邊那個風箱，也許有用？", 5f));
                else if (!FireAbsorbed)
                {
                    if (Trio.AllTogether) Act(PetRuins.MouthPos, 0.3f, absorbP > 0f ? "E 按住 繼續吸" : "E 按住 把火吸進身體", () => StartAbsorb(false));
                    else Act(PetRuins.MouthPos, 0.3f, "E 吸火", () => Banner("火好旺……一個吸不動，要三個一起。", 5f));
                }
                // 風箱：站在踏板上才踩得到
                if (PetPhys.FlatDist(pp, PetRuins.PedalPos) < 0.65f)
                {
                    if (n == 3) Act(PetRuins.PedalPos, 0f, "E 踩風箱", Pump, -1f);
                    else Act(PetRuins.PedalPos, 0f, "E 踩踩看", () => { Trio.Stomp(); Banner(n == 1 ? "踏板好重……一個壓不下去。" : "還差一點點……", 5f); }, -1f);
                }
                else Act(PetRuins.PedalPos + new Vector3(0.3f, 0f, 0.7f), 0f, "E 看看風箱", () => Banner("好大的風箱……踏板這麼重，要夠重才踩得下去吧。", 6f), 0.3f);
                if (!HatchOpen) Act(PetRuins.TrapPos, 0.1f, "E 打開活板門", OpenHatch);
                else Act(PetRuins.TrapPos, 0.1f, "E 下去", GoDown);
                if (!HasBread && !Fed) Act(PetRuins.BreadPos, 0.2f, "E 頂在頭上", TakeBread);
                // 剛拿了東西（麵包）還沒走開：先不跳附近的「看看」（使用者 2026-12-11：拿完麵包提示又貼臉）
                bool quietLooks = lookQuietAt.HasValue && PetPhys.FlatDist(Player.transform.position, lookQuietAt.Value) < 0.9f;
                if (!quietLooks) lookQuietAt = null;
                foreach (var (pos, text) in PetRuins.Looks)
                {
                    if (quietLooks) break;
                    if (inKiln && pos.x > 3.3f) continue;   // 使用者 2026-12-11：在窯裡面別跳牆外東西（水缸、外套）的提示
                    Act(pos, 0.1f, "E 看看", () => Banner(text, 6f), 0.6f);
                }
            }
            else
            {
                Act(PetRuins.LadderPos, 0.2f, "E 爬上去", () =>
                {
                    if (!Trio.AllTogether) { Banner("還有人沒跟上……", 5f); return; }
                    Transit(ExitCellar);
                }, -1f);   // 毛球就躺在梯子旁邊，爬梯子優先
                if (!MofuOut)
                {
                    bool inside = pp.x > PetRuins.GapPos.x + 0.25f;
                    if (inside) Act(mofuSpot, 0.3f, "E 靠近牠", CoaxMofu, -1f);
                    else Act(PetRuins.GapPos, 0.1f, "E 看看縫隙", () => Banner(Trio.SmallOnly ? "這個大小……應該鑽得過去。" : "縫隙好窄……只有最小的鑽得進去。（F 拆開）", 6f));
                }
                Act(PetRuins.BirdBench, 0.3f, "E 看看", () => Banner("一隻做到一半的小陶鳥……翅膀還只是一團土。", 6f), 0.4f);
                Act(PetRuins.CellarO + new Vector3(-0.1f, 0f, -1.05f), 0.1f, "E 看看", () => Banner("牆在滲水……地上積了一灘。", 6f), 0.8f);
            }
            if (MofuFreed && !Fed && InCellar == PetRuins.InCellar(mofuSpot))
            {
                if (HasBread) Act(Pet.transform.position, 0.3f, "E 把麵包給牠", FeedPet, -0.5f);
            }
            foreach (var p in ruin.Pushables)
                if (CanGrab(p, pp) && !(p == ruin.Crate && CrateReady && !MidFound))   // 木箱墊好了就先不能抓，只留「叫它下來」一個 E
                {
                    var box = p;
                    Act(p.T.position, 0.6f, "E 抓住" + BoxName(p), () => GrabBox(box), -0.5f);
                }
            var near = Trio.Nearest(1.3f);
            if (near != null) Act(near.Root.position, 0f, "E 疊在一起", () => Trio.Merge(near), -0.4f);
            if (feedT >= 0f) acts.Clear();
            if (absorbing || Trio.PuffT > 0f) { acts.Clear(); if (absorbing) Act(absorbEmber ? PetRuins.FirePos : PetRuins.MouthPos, 9f, "E 按住 吸……", () => { }, -9f); }   // 按住時 E 留在原本的位置
            if (held != null) { acts.Clear(); Act(pp, 9f, "E 放開" + BoxName(held), ReleaseBox, -9f); }

            // 剛做完一件事（使用者 2026-12-12）：還站在原地時，不要馬上跳出別的 E（例如推完磚，窯口的 E 就亮了）。
            // 走開一小段再回來才出現；同一件事可以連按（踩風箱、放開又抓住同一個箱子）。抓著／正在吸的強制提示不受影響。
            if (quietAt.HasValue && PetPhys.FlatDist(pp, quietAt.Value) > QuietLeave) quietAt = null;
            if (quietAt.HasValue) acts.RemoveAll(a => a.Bias > -9f && !a.Prompt.StartsWith(quietKeep) && !(quietKeep == "E 打開活板門" && a.Prompt == "E 下去"));   // 開門→下去是同一件事的下一步

            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < acts.Count; i++)
            {
                if (!Near(acts[i].Pos, pp, acts[i].Extra)) continue;
                float d = PetPhys.FlatDist(acts[i].Pos, pp) - acts[i].Extra * 0.5f + acts[i].Bias;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best >= 0)
            {
                Prompt = acts[best].Prompt;
                promptAt = held != null ? held.T.position + Vector3.up * 0.45f : acts[best].Pos + Vector3.up * 0.55f;
                if (free && input.Grab)
                {
                    var used = acts[best];
                    used.Do();
                    if (used.Bias > -9f || used.Prompt.StartsWith("E 放開"))
                    {
                        quietAt = Player.transform.position;
                        quietKeep = used.Prompt.StartsWith("E 放開") ? "E 抓住" + used.Prompt.Substring(4) : used.Prompt.StartsWith("E 按住") ? "E 按住" : used.Prompt;
                    }
                }
            }

            // 出口
            bool canLeave = Fed && FireAbsorbed && Trio.AllTogether;
            ruin.ExitBlock.SetActive(!canLeave);
            if (PetRuins.NearExit(pp) && !canLeave) promptAt = pp + Vector3.up * (Trio.Height + 0.35f);
            if (PetRuins.NearExit(pp) && !canLeave)
                Prompt = !FireAbsorbed ? "外面太暗了。身體裡沒有火，走不出去" : !MofuFreed ? "……好像有什麼聲音。先別走" : !Fed ? "牠還餓著，等等牠" : "大家還沒到齊";
            // 只改顯示，不延遲按鍵。手持物跟著玩家移動時不重播淡入。
            bool continuing = previousPrompt == Prompt && previousAnchor.HasValue && promptAt.HasValue
                && (previousAnchor.Value - promptAt.Value).sqrMagnitude < 1f;
            lastWorkshopPrompt = Prompt;
            workshopKeyTime = continuing ? Mathf.Min(WorkshopKeyFadeSeconds, workshopKeyTime + dt) : 0f;

            // 使用者 2026-12-17：一進洞就不能操控，直接播鑽出山洞的過場（滾到管道中間、全黑時換到高原）
            if (canLeave && InTunnel && pp.x >= PetRuins.ExitPos.x + RollTriggerDepth) StartRollOut();

            StepHints();
            StepWorkshopGuide(dt, input, free);

            // 毛球體型：吃了麵包慢慢長大。
            if (mofuT != null)
            {
                float want = Fed ? MofuFedSize : MofuSmall;
                if (Mathf.Abs(mofuSize - want) > 0.0005f) { mofuSize = Mathf.MoveTowards(mofuSize, want, dt * 0.12f); ApplyMofuSize(); }
            }
            // 毛球：跟著光走的時候站起來、一跳一跳；在暗處縮成一團發抖。
            if (MofuOut && !Fed && InCellar == PetRuins.InCellar(mofuSpot))   // 到了月光也維持一樣的姿勢（使用者 2026-12-11：不要卡一下、像換了狀態）
            {
                // 飄著飛（使用者 2026-12-11：一跳一跳很怪 → 改成浮在半空、慢慢上下飄，往前飛時身體微微前傾、轉彎時側一點）
                var vel = (mofuSpot - mofuPrevSpot) / Mathf.Max(dt, 1e-4f); mofuPrevSpot = mofuSpot;
                if (vel.sqrMagnitude > 100f) vel = Vector3.zero;   // 瞬移不算
                float spd = PetPhys.Flat(vel).magnitude;
                float hover = (mofuScared ? 0.1f : 0.22f) + Mathf.Sin(Clock * 2.2f) * 0.035f;
                float hop = hover + mofuAnimOff.y;
                Pet.transform.position = mofuSpot + new Vector3(mofuAnimOff.x, 0.28f + hop, mofuAnimOff.z);
                if (mofuFace.sqrMagnitude > 0.01f) Pet.transform.rotation = Quaternion.Slerp(Pet.transform.rotation, Quaternion.LookRotation(mofuFace), 1f - Mathf.Exp(-6f * dt));
                float lean = Mathf.Clamp(spd / MofuSpeed, 0f, 1f) * 12f;
                var localV = Pet.transform.InverseTransformDirection(PetPhys.Flat(vel));
                float bank = Mathf.Clamp(-localV.x * 6f, -14f, 14f);
                var wantRot = mofuScared ? Quaternion.Euler(Mathf.Sin(Clock * 40f) * 3f, 0f, Mathf.Sin(Clock * 33f) * 3f) : Quaternion.Euler(lean + mofuSniff * 28f, 0f, bank + Mathf.Sin(Clock * 1.7f) * 3f);
                mofuBodyRot = Quaternion.Slerp(mofuBodyRot, wantRot, 1f - Mathf.Exp(-8f * dt));
                Pet.Body.localRotation = Quaternion.Euler(0f, mofuSpin, 0f) * mofuBodyRot;   // 轉圈直接疊上去（不能拿去 Slerp，轉一整圈會被當成沒轉）
                Pet.Body.localScale = Vector3.one * (mofuScared ? 0.9f : 1f + Mathf.Sin(Clock * 3f) * 0.02f);
                GroundMofu(mofuSpot.y + hop);
            }
            else if (!Fed)
            {
                Pet.transform.position = PetRuins.InCellar(mofuSpot) ? mofuSpot + Vector3.up * 0.28f : PetRuins.OnGround(mofuSpot, 0.28f);
                Pet.Body.localRotation = Quaternion.Euler(0f, 200f, 62f + Mathf.Sin(Clock * 18f) * 2f);
                Pet.Body.localScale = Vector3.one;
                GroundMofu(Pet.transform.position.y - 0.28f);
            }
            // 頂在頭上的麵包。
            if (HasBread && !Fed && breadBall >= 0)
            {
                var g = Trio.GroupOf(breadBall);
                ruin.Bread.position = Trio.TopOf(g) + Vector3.up * 0.06f;
                ruin.Bread.rotation = g.Root.rotation;
            }
        }

        private void Act(Vector3 pos, float extra, string prompt, System.Action act, float bias = 0f) => acts.Add(new RuinAct { Pos = pos, Extra = extra, Prompt = prompt, Do = act, Bias = bias });

        private void Transit(System.Action a) { transitT = 0f; transitDo = a; }

        // ───────── 推箱子（使用者 2026-12-11：直接頂著推太難，方向對不準）：按 E 抓住，之後往哪走箱子就往哪動（推、拉都可以），再按 E 放開 ─────────
        private PetRuins.Pushable held;
        private Vector3? promptAt;
        private bool absorbing, absorbHintShown, absorbEmber;
        private float emberP;
        private System.Action afterPuff;
        private float absorbP, absorbSpark;
        private ParticleSystem inhaleFx;
        /// <summary>吸火進度 0..1（長按 E）。</summary>
        public float AbsorbProgress => absorbP;
        private float holdDist, holdYaw;
        private Quaternion holdRel;
        private Vector3 holdPrev;
        private bool grabHintShown;
        /// <summary>抓著的箱子（主角面向它）。</summary>
        public Transform HeldBox => held != null ? held.T : null;
        static string BoxName(PetRuins.Pushable p) => p.Name == "FirewoodBundle" ? "柴綑" : "木箱";

        private bool CanGrab(PetRuins.Pushable p, Vector3 pp)
        {
            if (p.Gone) return false;
            if (p == ruin.Crate && CrateReady && !MidFound) return false;   // 已經墊好了，別再搶「叫它下來」
            var c = p.T.position; var h = p.Size * 0.5f;
            if (pp.y > c.y + h.y - 0.05f) return false;   // 站在上面
            float ox = Mathf.Max(0f, Mathf.Abs(pp.x - c.x) - h.x), oz = Mathf.Max(0f, Mathf.Abs(pp.z - c.z) - h.z);
            return Mathf.Sqrt(ox * ox + oz * oz) < Player.Controller.radius + 0.4f;
        }

        private void GrabBox(PetRuins.Pushable p)
        {
            held = p;
            holdPrev = Player.transform.position;
            Physics.IgnoreCollision(Player.Controller, p.Col, true);
            // 轉身面對箱子，箱子從此固定在主角正前方
            var to = PetPhys.Flat(p.T.position - holdPrev);
            var dir = to.sqrMagnitude > 1e-4f ? to.normalized : Player.transform.forward;
            // 貼到箱子邊上（使用者 2026-12-11：中間空太多）：主角半徑＋箱子在這個方向的半寬＋一點點
            var h = p.Size * 0.5f;
            // 從箱子中心沿 dir 走到箱面的距離（斜著抓長條的柴綑時，舊算法會多算一大截 → 中間有空隙）
            float dx = Mathf.Abs(Vector3.Dot(dir, p.T.right)), dz = Mathf.Abs(Vector3.Dot(dir, p.T.forward));
            float ext = Mathf.Min(dx > 1e-3f ? h.x / dx : 99f, dz > 1e-3f ? h.z / dz : 99f);
            holdDist = Player.Controller.radius + ext + 0.03f;
            if (holdDist < to.magnitude)
            {
                var np = p.T.position - dir * holdDist; np.y = holdPrev.y;
                holdPrev = np;
            }
            else holdDist = to.magnitude;
            holdYaw = Quaternion.LookRotation(dir).eulerAngles.y;
            Player.Teleport(holdPrev, holdYaw);
            holdRel = Quaternion.Inverse(Quaternion.Euler(0f, holdYaw, 0f)) * p.T.rotation;
            HoldWeight(0f);
            if (!grabHintShown) { grabHintShown = true; Banner("抓住了。往哪走就推（拉）到哪，再按 E 放開", 6f); }
        }

        private void ReleaseBox()
        {
            if (held == null) return;
            Physics.IgnoreCollision(Player.Controller, held.Col, false);
            held = null;
            Player.SpeedScale = RuinSpeed;
            Player.TurnScale = 1f;
        }

        /// <summary>
        /// 抓著的時候（使用者 2026-12-11）：主角跟平常一樣轉向移動方向（轉得慢一點），箱子固定在主角正前方跟著轉。
        /// 箱子轉過去會撞到東西＝主角不准轉；連直走都會撞到＝人和箱子一起停住。
        /// </summary>
        private void StepHold(float dt)
        {
            if (held == null) return;
            HoldWeight(Time.time);
            var pp = Player.transform.position;
            float yaw = Player.transform.eulerAngles.y;
            var delta = pp - holdPrev; delta.y = 0f;
            if (delta.sqrMagnitude > 1e-8f || Mathf.Abs(Mathf.DeltaAngle(yaw, holdYaw)) > 0.01f)
            {
                float y0 = held.T.position.y;
                Vector3 At(float yw) { var q = Quaternion.Euler(0f, yw, 0f); var b = pp + q * Vector3.forward * holdDist; b.y = y0; return b; }
                var np = At(yaw); var nr = Quaternion.Euler(0f, yaw, 0f) * holdRel;
                if (BoxFree(np, nr)) held.T.SetPositionAndRotation(np, nr);
                else
                {
                    np = At(holdYaw); nr = Quaternion.Euler(0f, holdYaw, 0f) * holdRel;
                    if (BoxFree(np, nr)) { held.T.SetPositionAndRotation(np, nr); yaw = holdYaw; Player.Teleport(pp, yaw); }
                    else { yaw = holdYaw; Player.Teleport(new Vector3(holdPrev.x, pp.y, holdPrev.z), yaw); pp = Player.transform.position; }
                }
                Physics.SyncTransforms();
                pushedThisFrame = true;
            }
            holdYaw = yaw;            holdPrev = pp;
            // 柴綑要真的推到窯口才會滑進去（使用者 2026-12-11：不要自動吸附）。
            if (held == ruin.Bundle && BigFound && !WoodIn && feedT < 0f && PetPhys.FlatDist(held.T.position, PetRuins.MouthPos) < 0.45f)
            {
                ReleaseBox();
                StartFeed();
            }
        }
        /// <summary>抓著東西的吃力程度看體型（使用者 2026-12-11：最小的最吃力）。只有小球時一頓一頓地使力。</summary>
        private void HoldWeight(float time)
        {
            int n = Trio.ActiveCount;
            float speed = n >= 3 ? 0.45f : n == 2 ? 0.33f : 0.24f;
            float turn = n >= 3 ? 0.5f : n == 2 ? 0.4f : 0.3f;
            if (n <= 1) speed *= 0.65f + 0.35f * Mathf.Abs(Mathf.Sin(time * 5.5f));
            Player.SpeedScale = RuinPushBase * speed;
            Player.TurnScale = turn;
        }
        private bool BoxFree(Vector3 c, Quaternion r)
        {
            var h = held.Size * 0.5f;
            foreach (var hc in Physics.OverlapBox(c + Vector3.up * 0.03f, new Vector3(h.x * 0.97f, h.y - 0.035f, h.z * 0.97f), r, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hc == held.Col || hc == Player.Controller || hc.name == "Ground" || hc.name == "SafetyFloor" || hc.name == "CellarFloor") continue;
                return false;
            }
            return true;
        }
        // ───────── 情境式小跳：往一個不太高的東西（箱子、台階）走過去被擋住，就自己跳上去 ─────────
        private void StepHop(float dt, bool free)
        {
            var pp = Player.transform.position;
            if (hopT < 1f)
            {
                hopT = Mathf.Min(1f, hopT + dt / 0.32f);
                var p = Vector3.Lerp(hopFrom, hopTo, Mathf.SmoothStep(0f, 1f, hopT)) + Vector3.up * Mathf.Sin(hopT * Mathf.PI) * 0.22f;
                Player.Teleport(p, Player.transform.eulerAngles.y);
                lastPos = p;
                return;
            }
            var mv = lastMoveWorld; mv.y = 0f;
            float expect = PetPlayer.WalkSpeed * Player.SpeedScale * mv.magnitude;
            var mvDir = PetPhys.Flat(lastMoveWorld); mvDir = mvDir.sqrMagnitude > 1e-6f ? mvDir.normalized : Vector3.zero;
            float moved = Mathf.Max(0f, Vector3.Dot(PetPhys.Flat(pp - lastPos), mvDir)) / Mathf.Max(dt, 1e-4f);   // 只算往想走的方向前進多少：斜著擦過箱子邊也算被擋住
            lastPos = pp;
            if (!free || held != null || mv.magnitude < 0.5f || pushedThisFrame || moved > expect * 0.3f || !Player.Controller.isGrounded) { blockedT = 0f; return; }
            blockedT += dt;
            if (blockedT < 0.2f) return;
            blockedT = 0f;
            var cc = Player.Controller;
            var dir = mv.normalized;
            int mask = ~(1 << PetTrio.SelfLayer);
            float r = cc.radius;
            // 落腳點從遠往近找（使用者 2026-12-11：箱子靠著牆時，三顆疊起來比較胖，落在箱子正中間會碰到牆 → 往回挪到站得下的地方）
            // 方向也左右偏著找（斜著走過去時，擋住你的箱子在側邊，正前方可能是更高的牆）
            foreach (float turn in new[] { 0f, 35f, -35f, 70f, -70f })
            foreach (float d in new[] { r + 0.2f, r + 0.12f, r + 0.05f, r * 0.85f, r * 0.65f })
            {
                var probe = pp + Quaternion.Euler(0f, turn, 0f) * dir * d;
                if (!Physics.Raycast(probe + Vector3.up * (HopMax + 0.35f), Vector3.down, out var hit, HopMax + 0.45f, mask, QueryTriggerInteraction.Ignore)) continue;
                float rise = hit.point.y - pp.y;
                if (rise < 0.12f || rise > HopMax || hit.normal.y < 0.8f) continue;
                var land = new Vector3(probe.x, hit.point.y + 0.01f, probe.z);
                cc.enabled = false;
                bool clear = !Physics.CheckCapsule(land + Vector3.up * (r + 0.06f), land + Vector3.up * Mathf.Max(r + 0.06f, cc.height - r), r * 0.9f, mask, QueryTriggerInteraction.Ignore);
                cc.enabled = true;
                if (!clear) continue;
                hopFrom = pp; hopTo = land; hopT = 0f;
                return;
            }
            // 站在墊好的箱子上、往矮牆那邊走：前面可能是比較高的那段牆或一點空隙 → 直接幫你落到最近一個站得上去的矮牆位置
            if (InCellar && ruin.CellarCrate != null && MofuCanClimb() && dir.x > 0.3f)
            {
                var cb = ruin.CellarCrate.Col.bounds;
                bool onCrate = pp.y > cb.max.y - 0.08f && pp.x > cb.min.x - r && pp.x < cb.max.x + r && pp.z > cb.min.z - r && pp.z < cb.max.z + r;
                float z0w = PetRuins.CellarO.z + PetRuins.CellarZ0;
                if (onCrate)
                {
                    var land = new Vector3(PetRuins.GapPos.x, PetRuins.LowWallH + 0.01f, Mathf.Clamp(pp.z, z0w + r + 0.02f, z0w + PetRuins.LowWallLen - r * 0.6f));
                    cc.enabled = false;
                    bool clear = !Physics.CheckCapsule(land + Vector3.up * (r + 0.06f), land + Vector3.up * Mathf.Max(r + 0.06f, cc.height - r), r * 0.85f, mask, QueryTriggerInteraction.Ignore);
                    cc.enabled = true;
                    if (clear) { hopFrom = pp; hopTo = land; hopT = 0f; }
                }
            }
        }

        // ───────── 毛球上樓（使用者 2026-12-11）：從活板門飛出來，先去聞聞木箱、看看桌上的麵包，再飛到窯口（柴推進去的那個拱門）旁邊取暖；到了也不會乾等，會轉圈、繞圈、湊近火 ─────────
        public static readonly Vector3 MofuWarmSpot = new Vector3(1.95f, 0.18f, 1.08f);   // 窯口拱門東側（y＝底下的高度）
        private struct MofuStop { public Vector3 P; public float Pause; public string Say; }
        private readonly List<MofuStop> mofuRoute = new List<MofuStop>();
        private int mofuLeg = -1; private float mofuLegT, mofuPauseT; private Vector3 mofuLegFrom;
        private Vector3 mofuAnimOff; private float mofuSpin, mofuSniff; private Quaternion mofuBodyRot = Quaternion.identity;
        private float mofuIdleT = 2.5f, mofuActT = -1f; private int mofuAct;
        private void StartMofuFlyUp()
        {
            mofuRoute.Clear();
            var cb = ruin.Crate.Col.bounds;
            mofuRoute.Add(new MofuStop { P = new Vector3(cb.center.x, cb.max.y, cb.center.z), Pause = 1.3f, Say = MofuWonder });
            mofuRoute.Add(new MofuStop { P = new Vector3(PetRuins.BreadPos.x + 0.32f, PetRuins.BreadPos.y - 0.02f, PetRuins.BreadPos.z + 0.05f), Pause = 1.6f, Say = MofuHappy });
            mofuRoute.Add(new MofuStop { P = MofuWarmSpot, Pause = 0f, Say = null });
            mofuLegFrom = PetRuins.TrapPos + Vector3.down * 0.5f;
            mofuSpot = mofuLegFrom; mofuPrevSpot = mofuSpot;
            mofuLeg = 0; mofuLegT = 0f; mofuPauseT = -1f;
        }
        private void StepMofuFlyUp(float dt)
        {
            mofuAnimOff = Vector3.zero; mofuSniff = 0f;
            if (Fed || !MofuOut || !MofuFreed) { mofuSpin = 0f; return; }
            if (mofuLeg >= 0 && mofuLeg < mofuRoute.Count)
            {
                var stop = mofuRoute[mofuLeg];
                if (mofuPauseT >= 0f)
                {
                    // 停在那裡東聞西聞：頭往下點、左右晃
                    mofuPauseT += dt;
                    mofuSniff = Mathf.Max(0f, Mathf.Sin(mofuPauseT * 9f)) * 0.8f;
                    mofuAnimOff = new Vector3(Mathf.Sin(mofuPauseT * 4f) * 0.05f, 0f, 0f);
                    if (mofuPauseT >= stop.Pause) { mofuLegFrom = mofuSpot; mofuLeg++; mofuLegT = 0f; mofuPauseT = -1f; }
                    return;
                }
                bool first = mofuLeg == 0;
                float dist = PetPhys.FlatDist(mofuLegFrom, stop.P);
                mofuLegT = Mathf.Min(1f, mofuLegT + dt / Mathf.Max(0.9f, dist / 1.7f + (first ? 0.5f : 0f)));
                float tt = mofuLegT;
                // 第一段先從洞口直直升上來
                float h0 = first ? Mathf.Clamp01(tt / 0.18f) : 1f;
                float th = first ? Mathf.InverseLerp(0.12f, 1f, tt) : tt;
                var p = Vector3.Lerp(mofuLegFrom, stop.P, Mathf.SmoothStep(0f, 1f, th));
                float baseY = first ? Mathf.Lerp(mofuLegFrom.y, Mathf.Lerp(0f, stop.P.y, Mathf.SmoothStep(0f, 1f, th)), h0) : Mathf.Lerp(mofuLegFrom.y, stop.P.y, Mathf.SmoothStep(0f, 1f, th));
                p.y = baseY + Mathf.Sin(Mathf.Clamp01(th) * Mathf.PI) * (0.45f + dist * 0.08f);
                var d = PetPhys.Flat(stop.P - p);
                if (d.sqrMagnitude > 0.004f && th > 0.02f) mofuFace = d.normalized;
                mofuSpot = p;
                if (mofuLegT >= 1f)
                {
                    mofuSpot = stop.P;
                    if (stop.Say != null) Popup(HasBread && stop.Say == MofuHappy ? MofuPuzzled : stop.Say, Pet.transform.position + Vector3.up * 0.55f, new Color(1f, 0.9f, 0.7f), 1f);
                    if (mofuLeg == mofuRoute.Count - 1) { mofuLeg = -1; mofuFace = PetPhys.Flat(PetRuins.FirePos - stop.P).normalized; mofuIdleT = 1.2f; }
                    else mofuPauseT = 0f;
                }
                return;
            }
            if (mofuLeg == -1 && PetPhys.FlatDist(mofuSpot, MofuWarmSpot) < 0.05f) StepMofuWarmIdle(dt);
        }
        /// <summary>在窯口旁邊取暖：隔幾秒做個小動作（原地轉一圈／繞個小圈／湊近火光再縮回來）。</summary>
        private void StepMofuWarmIdle(float dt)
        {
            var toFire = PetPhys.Flat(PetRuins.FirePos - MofuWarmSpot).normalized;
            mofuFace = Vector3.Slerp(mofuFace.sqrMagnitude > 0.01f ? mofuFace : toFire, toFire, dt * 2f);
            if (mofuActT < 0f)
            {
                mofuSpin = Mathf.MoveTowards(mofuSpin, 0f, dt * 400f);
                if ((mofuIdleT -= dt) <= 0f) { mofuAct = Random.Range(0, 3); mofuActT = 0f; }
                return;
            }
            mofuActT += dt;
            float dur = mofuAct == 0 ? 0.9f : mofuAct == 1 ? 1.6f : 1.4f;
            float k = Mathf.Clamp01(mofuActT / dur);
            switch (mofuAct)
            {
                case 0:   // 開心地原地轉一圈、跳高一點
                    mofuSpin = Mathf.SmoothStep(0f, 360f, k);
                    mofuAnimOff = Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.12f;
                    break;
                case 1:   // 繞一個小圈
                    float a = k * Mathf.PI * 2f;
                    var side = Vector3.Cross(Vector3.up, toFire);
                    mofuAnimOff = (side * Mathf.Sin(a) + toFire * (1f - Mathf.Cos(a)) * -0.5f) * 0.24f + Vector3.up * Mathf.Sin(a * 2f) * 0.04f;
                    break;
                default:   // 湊近火光取暖，再縮回來抖一抖
                    float n = Mathf.Sin(k * Mathf.PI);
                    mofuAnimOff = toFire * n * 0.2f;
                    mofuSniff = n * 0.6f;
                    mofuAnimOff += Vector3.up * n * 0.04f;   // 湊過去時微微浮高（原本最後會快速抖一下，看起來像抽搐 → 拿掉）
                    break;
            }
            if (k >= 1f) { mofuActT = -1f; mofuSpin = 0f; mofuIdleT = Random.Range(2.8f, 5.5f); }
        }
        // ───────── 矮牆頭（使用者 2026-12-11）：從另一邊爬上牆頭可以，但沒有箱子墊腳就跳不下來 ─────────
        private Collider wallLip; private float lipMsgT;
        private void StepWallLip(float dt)
        {
            if (wallLip == null) { var go = GameObject.Find("LowWallLip"); if (go == null) return; wallLip = go.GetComponent<Collider>(); }
            wallLip.enabled = !MofuCanClimb();
            lipMsgT -= dt;
            if (!wallLip.enabled || lipMsgT > 0f) return;
            var pp = Player.transform.position;
            float gx = PetRuins.GapPos.x;
            bool onTop = pp.y > PetRuins.LowWallH - 0.12f && pp.x > gx - 0.25f && pp.x < gx + 0.3f && pp.z < PetRuins.CellarO.z + PetRuins.CellarZ0 + PetRuins.LowWallLen + 0.1f;
            if (onTop && lastMoveWorld.x < -0.3f)
            {
                lipMsgT = 6f;
                Banner("太高了，跳不下去……得找些墊腳的東西。", 5f);
            }
        }

        // ───────── 主線的每一步 ─────────
        private void SipEmber()
        {
            EmberTaken = true;
            Trio.SetHeat(2, 0.35f);
            Reach(RuinStage.Ember);
            Trio.PuffT = PetTrio.PuffDur;
            PuffSparks(10);
            afterPuff = () =>
            {
                Banner("這點火……似乎藏著什麼力量。", 6f);
            };
        }

        private void RescueMid()
        {
            MidFound = true;
            // 跳到木箱上、再跳到地上，然後像 Q 呼喚一樣自己走過來疊上（使用者 2026-12-11：瞬間合體太快）
            var cp = ruin.Crate.T.position;
            var crateTop = new Vector3(cp.x, cp.y + PetRuins.CrateSize / 2f, cp.z);
            var toMe = PetPhys.Flat(Player.transform.position - cp); toMe = toMe.sqrMagnitude > 1e-4f ? toMe.normalized : Vector3.right;
            var floor = PetRuins.OnGround(cp + toMe * (PetRuins.CrateSize / 2f + PetTrio.Radius(1) + 0.12f));
            Trio.HopThenCall(midLost, crateTop, floor);
            fuseG = midLost;
            midLost = null;
            Reach(RuinStage.MidFound);
            fuseMsg = "好熟悉的感覺……"; fuseWait = 0.35f;
        }

        // ───────── 重新疊在一起（使用者 2026-12-11）：三顆本來是一體，分開後忘了，可是身體記得 ─────────
        // 木箱墊好放開 → 架上那顆冒「？」→ 自己跳下來疊上；磚堆推開 → 最大那顆冒「♥」→ 疊上去。疊好以後才出字幕。
        private float midCueT = -1f, bigCueT = -1f, fuseWait;
        private string fuseMsg;
        private PetTrio.Group fuseG;   // 正在走回來的那一疊：疊上去（不在 Groups 裡了）才出字幕
        private void StepFuse(float dt)
        {
            if (!MidFound && midLost != null && CrateReady && held == null && midCueT < 0f)
            {
                midCueT = 0f;
                Popup("？", midLost.Root.position + Vector3.up * (PetTrio.Radius(1) + 0.3f), new Color(1f, 0.92f, 0.8f), 1f);
            }
            if (midCueT >= 0f && !MidFound) { midCueT += dt; if (midCueT > 1.1f) RescueMid(); }
            if (bigCueT >= 0f && bigLost != null && clearT >= 1f)
            {
                float was = bigCueT; bigCueT += dt;
                if (was < 0.45f && bigCueT >= 0.45f) Popup("♥", bigLost.Root.position + Vector3.up * (PetTrio.Radius(0) + 0.35f), new Color(1f, 0.55f, 0.6f), 1.2f);   // 磚停穩再等一下
                if (bigCueT > 1.55f) FuseBig();
            }
            if (fuseG != null && Trio.Groups.Contains(fuseG))
            {
                if (!fuseG.Called && !Trio.Hopping) { fuseG.Called = true; fuseG.Stuck = 0f; }   // 卡住放棄了就再叫一次
                return;
            }
            fuseG = null;
            if (fuseMsg != null && !Trio.Busy) { fuseWait -= dt; if (fuseWait <= 0f) { Banner(fuseMsg, 6f); fuseMsg = null; } }
        }
        private void FuseBig()
        {
            bigCueT = -1f;
            Trio.HopThenCall(bigLost, bigLost.Root.position + PetPhys.Flat(Player.transform.position - bigLost.Root.position).normalized * 0.25f);   // 從碎磚裡跳出來一下，再走過來
            fuseG = bigLost;
            bigLost = null;
            fuseMsg = "原來我們……有三個？"; fuseWait = 0.3f;
        }

        private void ClearBricks()
        {
            BigFound = true;
            clearT = 0.001f;
            ruin.BrickCol.enabled = false;
            Trio.Stomp();
            Trio.Found(bigLost);
            Reach(RuinStage.BigFound);
            bigCueT = 0f;   // 碎磚滾完（clearT 跑完）才冒愛心，再停一下疊上去（StepFuse → FuseBig）
        }

        // ───────── 餵柴（使用者 2026-12-11：不要直接吸進去）：把柴綑轉直，對準窯口，一下、兩下、三下推進去 ─────────
        private float feedT = -1f;
        private Vector3 feedP0; private Quaternion feedR0;
        private const float FeedDur = 2.6f;
        private void StartFeed()
        {
            feedT = 0f;
            feedP0 = ruin.Bundle.T.position; feedR0 = ruin.Bundle.T.rotation;
            ruin.Bundle.Col.enabled = false;
            Banner("轉個方向……一、二、三，推！", 4f);
        }
        private void StepFeed(float dt)
        {
            if (feedT < 0f) return;
            feedT += dt / FeedDur;
            var bt = ruin.Bundle.T;
            float y = feedP0.y;
            float mx = PetRuins.MouthPos.x;
            const float zFront = 1.12f;
            // 柴綑長邊轉成朝窯裡（窯口只有 0.5 寬）
            var rIn = Quaternion.Euler(0f, 90f, 0f);
            float ext = PetRuins.BundleSize.x * 0.5f;
            float z; float shove = 0f;
            if (feedT < 0.22f)
            {
                float a = Mathf.SmoothStep(0f, 1f, feedT / 0.22f);
                var p = Vector3.Lerp(feedP0, new Vector3(mx, y, zFront), a);
                bt.SetPositionAndRotation(p, Quaternion.Slerp(feedR0, rIn, a));
                z = p.z;
                shove = 0.3f * Mathf.Sin(a * Mathf.PI);
            }
            else
            {
                // 三下：每一下先往後縮、再用力頂，柴綑往前一截
                float u = Mathf.Clamp01((feedT - 0.22f) / 0.78f) * 3f;
                int i = Mathf.Min(2, Mathf.FloorToInt(u));
                float c = u - i;
                float[] stops = { zFront, 1.5f, 1.9f, 2.3f };
                float push = c < 0.35f ? 0f : Mathf.SmoothStep(0f, 1f, (c - 0.35f) / 0.4f);
                z = Mathf.Lerp(stops[i], stops[i + 1], push);
                shove = c < 0.35f ? -0.35f * Mathf.Sin(c / 0.35f * Mathf.PI * 0.5f) : Mathf.Sin(Mathf.Clamp01((c - 0.35f) / 0.65f) * Mathf.PI);
                var jig = Quaternion.Euler(0f, Mathf.Sin(u * 9f) * 3f * (1f - push), 0f);
                bt.SetPositionAndRotation(new Vector3(mx + Mathf.Sin(u * 5f) * 0.02f, y, z), rIn * jig);
                if (i == 2 && push > 0.6f && !WoodIn) PushWoodIn();   // 碰到餘燼就冒火
            }
            // 主角跟在柴綑後面頂，但進不了窯牆
            var pp = Player.transform.position;
            float pz = Mathf.Min(z - ext - Player.Controller.radius - 0.02f, PetRuins.MouthWallFront - Player.Controller.radius - 0.03f);
            var want = new Vector3(mx, pp.y, pz);
            Player.Teleport(Vector3.Lerp(pp, want, 1f - Mathf.Exp(-12f * dt)), 0f);
            Trio.Shove = shove;
            if (feedT >= 1f) { feedT = -1f; Trio.Shove = 0f; }
        }

        private void PushWoodIn()
        {
            WoodIn = true;
            ruin.Bundle.Gone = true;
            ruin.Bundle.Col.enabled = false;
            bundleT = 0.001f;
            fireTarget = 0.4f;
            ruin.FireFx.gameObject.SetActive(true);
            darkTarget = PetRuins.DarkSmall;
            Reach(RuinStage.WoodIn);
            Banner("劈啪……燒起來了。", 5f);
        }

        private void Pump()
        {
            if (pumpCd > 0f) return;
            pumpCd = 0.65f; pumpT = 0.001f;
            Trio.Stomp();
            Noise("呼~", PetRuins.PedalPos + new Vector3(0.6f, 0.9f, 0.6f));
            if (!WoodIn) { Banner("窯裡什麼都沒有……吹了也沒用。", 5f); return; }
            if (Pumps >= 3) return;
            Pumps++;
            fireTarget = 0.4f + 0.6f * Pumps / 3f;
            if (Pumps >= 3)
            {
                darkTarget = PetRuins.DarkLit;
                Reach(RuinStage.Roaring);
                Banner("火燒得更旺了……整間工坊都亮了起來。", 6f);
            }
            else Banner("火又竄高了一點……", 3f);
        }

        /// <summary>按下 E：開始吸（之後要一直按住）。</summary>
        private void StartAbsorb(bool ember)
        {
            absorbing = true; absorbEmber = ember;
            if (!absorbHintShown) { absorbHintShown = true; Banner(ember ? "按住 E，慢慢吸" : "按住 E，慢慢把火吸進來", 4f); }
        }

        /// <summary>
        /// 長按吸火（使用者 2026-12-11：要有吸入的動畫，不是直接變亮）：三顆往窯口湊、一口一口吸，
        /// 火星從窯口飛進身體，窯火一點一點變小，從最下面那顆開始亮起來。放開＝停在那裡，下次接著吸。
        /// </summary>
        private void StepAbsorb(float dt, bool held)
        {
            if (afterPuff != null && Trio.PuffT <= 0f) { var a = afterPuff; afterPuff = null; a(); }
            if (!absorbing) { Trio.InhaleLean = Mathf.MoveTowards(Trio.InhaleLean, 0f, dt * 3f); return; }
            if (!held || (!absorbEmber && !Trio.AllTogether)) { absorbing = false; return; }
            var pp = Player.transform.position;
            // 轉向窯口
            var to = PetPhys.Flat(PetRuins.FirePos - pp);
            if (to.sqrMagnitude > 0.01f)
            {
                float want = Quaternion.LookRotation(to).eulerAngles.y;
                Player.Teleport(pp, Mathf.MoveTowardsAngle(Player.transform.eulerAngles.y, want, 360f * dt));
            }
            Trio.InhaleLean = Mathf.MoveTowards(Trio.InhaleLean, 1f, dt * 3f);
            if (Trio.InhaleLean < 0.6f) return;   // 先湊過去才開始吸
            Trio.InhaleClock += dt;
            // 一口一口：吸氣那段進度走得快，換氣那段幾乎不動
            float cyc = Mathf.Repeat(Trio.InhaleClock * 1.15f, 1f);
            float rate = cyc < 0.7f ? 1.25f : 0.15f;
            float prog;
            if (absorbEmber)
            {
                // 小球吸餘燼：一小口，比較短；餘燼一點一點暗下去
                emberP = Mathf.Min(1f, emberP + dt / 1.5f * rate);
                Trio.SetHeat(2, 0.35f * emberP);
                prog = emberP;
            }
            else
            {
                absorbP = Mathf.Min(1f, absorbP + dt / 2.6f * rate);
                fireTarget = Mathf.Lerp(1f, 0.2f, absorbP);
                for (int i = 0; i < 3; i++) Trio.SetHeat(i, Mathf.Clamp01((absorbP - i * 0.22f) / 0.56f));
                prog = absorbP;
            }
            // 火星飛進身體
            if (inhaleFx == null && ruin.MoteMat != null)
            {
                inhaleFx = PetRuins.Motes(ruin.Root, "InhaleSparks", ruin.MoteMat, PetRuins.FirePos, 0.1f, 300);
                var em = inhaleFx.emission; em.rateOverTime = 0f;
            }
            if (inhaleFx != null && cyc < 0.7f)
            {
                absorbSpark += dt * (absorbEmber ? 35f : 90f);
                while (absorbSpark >= 1f)
                {
                    absorbSpark -= 1f;
                    var from = absorbEmber
                        ? PetRuins.FirePos + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(0.03f, 0.1f), Random.Range(-0.08f, 0.08f))   // 從灰燼裡飄出來
                        : new Vector3(Random.Range(1.2f, 1.6f), Random.Range(0.1f, 0.45f), 1.45f);   // 從窯口噴出來（窯前牆 z=1.5）
                    var dest = pp + Vector3.up * Random.Range(0.25f, Trio.Height * 0.9f) + Random.insideUnitSphere * 0.08f;
                    float life = Random.Range(0.35f, 0.6f);
                    inhaleFx.Emit(new ParticleSystem.EmitParams
                    {
                        position = from, velocity = (dest - from) / life, startLifetime = life,
                        startSize = absorbEmber ? Random.Range(0.05f, 0.1f) : Random.Range(0.09f, 0.17f),
                        startColor = Color.Lerp(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.95f, 0.6f), Random.value),
                    }, 1);
                }
            }
            if (prog >= 1f) { absorbing = false; if (absorbEmber) SipEmber(); else Absorb(); }
        }

        private void Absorb()
        {
            FireAbsorbed = true;
            Trio.Ignite();
            Trio.PuffT = PetTrio.PuffDur;
            PuffSparks(26);
            Reach(RuinStage.Absorbed);
            afterPuff = () =>   // 等吐完那口氣、互看完再說
            {
                Banner("身體裡……暖暖的。花紋一條一條亮了起來。", 7f);
            };
        }

        /// <summary>吐一口：一小團火星從頭頂往上冒。</summary>
        private void PuffSparks(int count)
        {
            if (inhaleFx == null) return;
            var top = Player.transform.position + Vector3.up * (Trio.Height + 0.05f);
            for (int i = 0; i < count; i++)
                inhaleFx.Emit(new ParticleSystem.EmitParams
                {
                    position = top, velocity = Player.transform.forward * 0.4f + Vector3.up * Random.Range(0.4f, 0.9f) + Random.insideUnitSphere * 0.35f,
                    startLifetime = Random.Range(0.6f, 1.1f), startSize = Random.Range(0.07f, 0.13f),
                    startColor = new Color(1f, 0.8f, 0.45f),
                }, 1);
        }
        private void OpenHatch()
        {
            HatchOpen = true; hatchT = 0.001f;
            ruin.HatchHole.gameObject.SetActive(true);
            Banner("黑漆漆的……聲音是從下面傳來的。", 6f);
        }

        private void GoDown()
        {
            if (!FireAbsorbed) { Banner("太黑了，什麼都看不見……身體裡要先有火才行。", 6f); return; }
            if (!Trio.AllTogether) { Banner("大家要一起下去才行。", 5f); return; }
            Transit(EnterCellar);
        }

        private void EnterCellar()
        {
            InCellar = true;
            Player.Teleport(PetRuins.CellarArrive, 90f);
            lastPos = Player.transform.position;
            Rig.Anchor = PetRuins.CellarO + new Vector3(0f, 0.4f, 0f);
            Rig.Snap();
            foreach (var l in FindObjectsOfType<Light>()) if (l.type == LightType.Directional) l.intensity = 0f;
            RenderSettings.ambientSkyColor = new Color(0.03f, 0.03f, 0.045f);
            RenderSettings.ambientEquatorColor = new Color(0.025f, 0.025f, 0.03f);
            RenderSettings.ambientGroundColor = new Color(0.02f, 0.02f, 0.02f);
            if (!MofuFreed) Banner("好暗……只能靠身上這點光了。", 5f);
        }

        private void ExitCellar()
        {
            InCellar = false;
            Player.Teleport(PetRuins.OnGround(PetRuins.TrapPos + new Vector3(0.75f, 0f, 0.1f)), 90f);
            lastPos = Player.transform.position;
            Rig.Anchor = HallAnchor;
            Rig.Snap();
            foreach (var l in FindObjectsOfType<Light>()) if (l.type == LightType.Directional) { l.intensity = moonInt; l.color = moonCol; }
            RenderSettings.ambientSkyColor = ambSky; RenderSettings.ambientEquatorColor = ambEq; RenderSettings.ambientGroundColor = ambGround;
            // 救出來的毛球跟著上來（使用者 2026-12-11）：從活板門口飛出來，飛到窯口旁邊取暖，在那裡等你拿吃的
            if (MofuFreed && !Fed && PetRuins.InCellar(mofuSpot)) StartMofuFlyUp();
        }

        // ───────── 地窖：毛球怕黑，只跟著光走（使用者 2026-12-11） ─────────
        public bool MofuOut { get; private set; }
        private bool mofuMoving, mofuScared, wetShown;
        private Vector3 mofuFace, lastDry;
        private float scaredPopT;
        private struct Lamp { public Vector3 P; public float R; }
        private readonly List<Lamp> lamps = new List<Lamp>();
        public const float MofuSpeed = 2.65f;   // 比你走路快一點點：只要牠在光裡，就跟得上
        // 毛球的尋路格子（0.15 m 一格；櫃子、木箱、缸、水都不能走，缸縫可以）
        private const float MC = 0.15f;
        private bool[,] mofuBlock, mofuClimb;   // mofuClimb：矮牆、磚台這種「毛球爬得上去」的格子
        private int mgw, mgh;
        private readonly List<Vector3> mofuPath = new List<Vector3>();
        private float mofuRepath;
        private Vector3 mofuPathTo;

        // ───── 毛球體型（使用者 2026-12-11：一開始小隻，吃了麵包才長大一點；之後跟著冒險再長）─────
        public const float MofuSmall = 0.2f, MofuFedSize = 0.3f;   // 使用者 2026-12-11：一開始更小隻，吃完才長到之前那麼大
        private Vector3 mofuPrevSpot;
        private Transform mofuT; private Vector3 mofuBase; private Renderer[] mofuRends; private float mofuSize, mofuBottom0;
        private float MofuBottom()
        {
            float y = float.MaxValue;
            foreach (var r in mofuRends) if (r.enabled && !(r is ParticleSystemRenderer)) y = Mathf.Min(y, r.bounds.min.y);
            return y;
        }
        /// <summary>換大小，同時挪模型讓腳底維持在原本的高度（縮小時不會飄起來、變大時不會陷進地裡）。</summary>
        private void ApplyMofuSize()
        {
            var rot = Pet.Body.localRotation; var sc = Pet.Body.localScale;
            Pet.Body.localRotation = Quaternion.identity; Pet.Body.localScale = Vector3.one;
            mofuT.localScale = mofuBase * mofuSize;
            float b = MofuBottom() - Pet.transform.position.y;
            mofuT.localPosition += Vector3.up * ((mofuBottom0 - b) / Mathf.Max(0.01f, Pet.Body.lossyScale.y));
            Pet.Body.localRotation = rot; Pet.Body.localScale = sc;
        }
        /// <summary>不管現在什麼姿勢，把毛球放到地面上（地窖裡的姿勢用）。</summary>
        private void GroundMofu(float groundY)
        {
            if (mofuRends == null) return;
            // 用「站直、沒縮放」時的腳底來算（使用者 2026-12-11：轉身、前傾時外框跟著變，每一格位置上下跳，看起來像在抽搐）
            var rot = Pet.Body.localRotation; var sc = Pet.Body.localScale;
            Pet.Body.localRotation = Quaternion.identity; Pet.Body.localScale = Vector3.one;
            float b = MofuBottom();
            Pet.Body.localRotation = rot; Pet.Body.localScale = sc;
            if (b < float.MaxValue) Pet.transform.position += Vector3.up * (groundY - b);
        }

        private void CoaxMofu()
        {
            MofuOut = true;
            mofuSpot = new Vector3(mofuSpot.x, 0f, mofuSpot.z);
            Banner("是一隻毛球……牠在發抖。", 8f);
            Popup(MofuShy, Pet.transform.position + Vector3.up * 0.6f, new Color(1f, 0.92f, 0.8f), 0.9f);
        }

        /// <summary>每一疊都是一盞燈（越多顆照得越遠），加上活板門透下來的那塊月光。</summary>
        private void GatherLamps()
        {
            lamps.Clear();
            lamps.Add(new Lamp { P = PetRuins.MoonSpot, R = PetRuins.MoonSpotR });
            foreach (var g in Trio.Groups)
                if (!g.Lost && g.M.Count > 0) lamps.Add(new Lamp { P = g.Root.position, R = 0.85f + 0.25f * g.M.Count });
        }
        private bool InLamp(Vector3 p, float margin = 0f) { foreach (var l in lamps) if (PetPhys.FlatDist(p, l.P) <= l.R + margin) return true; return false; }

        private Vector2Int MCell(Vector3 p) { var l = p - PetRuins.CellarO; return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt((l.x - PetRuins.CellarX0) / MC), 0, mgw - 1), Mathf.Clamp(Mathf.RoundToInt((l.z - PetRuins.CellarZ0) / MC), 0, mgh - 1)); }
        private Vector3 MPos(int i, int j) => PetRuins.CellarO + new Vector3(PetRuins.CellarX0 + i * MC, 0f, PetRuins.CellarZ0 + j * MC);
        private void BuildMofuGrid()
        {
            mgw = Mathf.RoundToInt((PetRuins.CellarX1 - PetRuins.CellarX0) / MC) + 1;
            mgh = Mathf.RoundToInt((PetRuins.CellarZ1 - PetRuins.CellarZ0) / MC) + 1;
            mofuBlock = new bool[mgw, mgh]; mofuClimb = new bool[mgw, mgh];
            Physics.SyncTransforms();
            for (int i = 0; i < mgw; i++)
                for (int j = 0; j < mgh; j++)
                {
                    var p = MPos(i, j);
                    bool bad = PetRuins.InWater(p + Vector3.up * 0.02f), climb = !bad;
                    if (!bad)
                        foreach (var h in Physics.OverlapBox(p + Vector3.up * 0.3f, new Vector3(0.13f, 0.22f, 0.13f), Quaternion.identity, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore))
                            if (!(h is CharacterController) && h.name != "GapGate" && h.name != "CellarCrate")
                            {
                                bad = true;
                                if (h.name != "CellarBlocksLow" && h.name != "EastHeapHi" && h.name != "EastHeapLo" && h.name != "LowWallLip") climb = false;
                            }
                    mofuBlock[i, j] = bad; mofuClimb[i, j] = bad && climb;
                }
        }
        /// <summary>A*（八方向）：從 from 走到 to 附近；to 走不到就走到最接近的格子。</summary>
        /// <summary>窯裡面（四面牆圍起來的地方）。</summary>
        private static bool InKilnRoom(Vector3 p) => p.x > PetRuins.KilnX0 + PetRuins.KilnWall - 0.05f && p.x < PetRuins.KilnX1 - PetRuins.KilnWall + 0.05f && p.z > PetRuins.MouthWallFront + PetRuins.KilnWall - 0.05f;
        private static bool AcrossKiln(Vector3 a, Vector3 b) => !PetRuins.InCellar(a) && !PetRuins.InCellar(b) && InKilnRoom(a) != InKilnRoom(b);
        /// <summary>
        /// 樓上繞路（使用者 2026-12-11：叫回來時要能擠過煙道）：窯裡 ↔ 煙道外的小角落 ↔ 窯西邊那條走道 ↔ 大廳，一區一區走過去。
        /// 0＝窯裡、1＝煙道外的角落、2＝西邊走道、3＝大廳。
        /// </summary>
        private static int KilnZone(Vector3 p)
        {
            if (InKilnRoom(p)) return 0;
            if (p.z > 2.25f && p.x > -1.0f && p.x < 0.6f) return 1;
            if (p.x < -0.95f && p.z > 0.95f) return 2;
            return 3;
        }
        private static Vector3 KilnSteer(Vector3 from, Vector3 to)
        {
            int zf = KilnZone(from), zt = KilnZone(to);
            if (zf == zt) return to;
            var f = PetRuins.FluePos;
            var outer = new Vector3(f.x - 0.6f, 0f, f.z); var inner = new Vector3(f.x + 0.6f, 0f, f.z);
            var laneTop = new Vector3(-1.25f, 0f, 2.6f); var laneBot = new Vector3(-1.25f, 0f, 0.85f);
            if (zf < zt)   // 往外走
            {
                if (zf == 0) return Mathf.Abs(from.z - f.z) < 0.25f && from.x < inner.x + 0.15f ? outer : inner;
                if (zf == 1) return laneTop;
                return laneBot;
            }
            // 往裡走
            if (zf == 3) return laneBot;
            if (zf == 2) return from.z > 2.3f ? outer : laneTop;
            return Mathf.Abs(from.z - f.z) < 0.25f && from.x > outer.x - 0.15f ? inner : outer;
        }        /// <summary>兩點在隔間牆的兩邊（地窖裡）：要鑽縫。</summary>
        private static bool AcrossPartition(Vector3 a, Vector3 b)
        {
            if (!PetRuins.InCellar(a) || !PetRuins.InCellar(b)) return false;
            float gx = PetRuins.GapPos.x;
            return (a.x - gx) * (b.x - gx) < 0f && Mathf.Abs(a.x - gx) > 0.3f;
        }
        private void MofuFindPath(Vector3 from, Vector3 to) => CellarPath(from, to, mofuPath, MofuCanClimb());
        /// <summary>箱子推到矮牆邊了：毛球可以踩箱子翻牆（另一邊有磚台）。</summary>
        private bool MofuCanClimb()
        {
            if (ruin.CellarCrate == null) return false;
            var l = ruin.CellarCrate.T.position - PetRuins.CellarO;
            float wallX = PetRuins.GapPos.x - PetRuins.CellarO.x - 0.16f;
            // 使用者 2026-12-11：箱子很難推得剛剛好 → 判定放寬半個身位（離牆遠一點、偏北一點都算墊好了）
            return l.x > wallX - PetRuins.CrateSize / 2f - 0.3f && l.z < PetRuins.CellarZ0 + PetRuins.LowWallLen + 0.15f;
        }
        private readonly List<Vector3> steerPath = new List<Vector3>();
        /// <summary>給被呼喚的那幾疊繞路：回路上第三格左右（太近會一直轉向）。</summary>
        private Vector3 CellarSteer(Vector3 from, Vector3 to)
        {
            CellarPath(from, to, steerPath);
            if (steerPath.Count == 0) return to;
            if (PetPhys.FlatDist(steerPath[0], from) > MC * 1.6f) return steerPath[0];   // 第一點是「先離開高處」的那一步：別跳過它
            return steerPath[Mathf.Min(2, steerPath.Count - 1)];
        }
        private void CellarPath(Vector3 from, Vector3 to, List<Vector3> mofuPath, bool climb = false)
        {
            // 推得動的箱子：毛球可以踩上去，被呼喚的那幾疊不會跳 → 照箱子現在的位置當障礙
            Bounds crateB = default; bool crateBlocks = !climb && ruin.CellarCrate != null;
            if (crateBlocks) { crateB = ruin.CellarCrate.Col.bounds; crateB.Expand(new Vector3(0.24f, 0f, 0.24f)); }
            bool Blocked(int i, int j)
            {
                if (mofuBlock[i, j] && !(climb && mofuClimb[i, j])) return true;
                if (crateBlocks) { var cp = MPos(i, j); if (cp.x > crateB.min.x && cp.x < crateB.max.x && cp.z > crateB.min.z && cp.z < crateB.max.z) return true; }
                return false;
            }
            mofuPath.Clear();
            if (mofuBlock == null) BuildMofuGrid();
            var s = MCell(from); var g = MCell(to);
            // 起點在擋路的格子上（站在磚台、牆頭、箱子上解散）：先找附近一格走得到的地方，偏向目標那一邊；之後靠重力自己掉下去
            if (Blocked(s.x, s.y))
            {
                float bestScore = float.MaxValue; var esc = s;
                for (int di = -5; di <= 5; di++)
                    for (int dj = -5; dj <= 5; dj++)
                    {
                        int ei = s.x + di, ej = s.y + dj;
                        if (ei < 0 || ej < 0 || ei >= mgw || ej >= mgh || Blocked(ei, ej)) continue;
                        var ep = MPos(ei, ej);
                        float score = PetPhys.FlatDist(ep, from) + 0.35f * PetPhys.FlatDist(ep, to);
                        if (score < bestScore) { bestScore = score; esc = new Vector2Int(ei, ej); }
                    }
                if (esc != s) { mofuPath.Add(MPos(esc.x, esc.y)); s = esc; }
            }
            int n = mgw * mgh;
            var cost = new float[n]; var prev = new int[n]; var closed = new bool[n];
            for (int k = 0; k < n; k++) { cost[k] = float.MaxValue; prev[k] = -1; }
            int Id(int i, int j) => j * mgw + i;
            var open = new List<int> { Id(s.x, s.y) }; cost[Id(s.x, s.y)] = 0f;
            int best = Id(s.x, s.y); float bestH = Vector2Int.Distance(s, g);
            while (open.Count > 0)
            {
                int bi = 0; float bf = float.MaxValue;
                for (int k = 0; k < open.Count; k++) { int id = open[k]; float f = cost[id] + Vector2.Distance(new Vector2(id % mgw, id / mgw), g); if (f < bf) { bf = f; bi = k; } }
                int cur = open[bi]; open.RemoveAt(bi);
                if (closed[cur]) continue;
                closed[cur] = true;
                int ci = cur % mgw, cj = cur / mgw;
                float hh = Vector2.Distance(new Vector2(ci, cj), g);
                if (hh < bestH) { bestH = hh; best = cur; }
                if (ci == g.x && cj == g.y) break;
                for (int di = -1; di <= 1; di++)
                    for (int dj = -1; dj <= 1; dj++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ni = ci + di, nj = cj + dj;
                        if (ni < 0 || nj < 0 || ni >= mgw || nj >= mgh || Blocked(ni, nj)) continue;
                        if (di != 0 && dj != 0 && (Blocked(ci + di, cj) || Blocked(ci, cj + dj))) continue;   // 斜走不切牆角
                        int nid = Id(ni, nj);
                        float nc = cost[cur] + (di != 0 && dj != 0 ? 1.414f : 1f);
                        if (nc < cost[nid]) { cost[nid] = nc; prev[nid] = cur; open.Add(nid); }
                    }
            }
            var rev = new List<Vector3>();
            for (int k = best; k >= 0 && k != Id(s.x, s.y); k = prev[k]) rev.Add(MPos(k % mgw, k / mgw));
            for (int k = rev.Count - 1; k >= 0; k--) mofuPath.Add(rev[k]);
        }

        /// <summary>毛球朝你（現在操控的那一疊）走過去；路上每一步都得在光裡，走到光的邊緣就停下來發抖。</summary>
        private void StepMofuFollow(float dt)
        {
            if (!MofuOut || Fed) return;
            GatherLamps();
            var m = mofuSpot;
            var leader = Trio.Active.Root.position;
            mofuMoving = false;
            mofuScared = !InLamp(m, 0.4f);   // 光的邊緣還敢待著；真的離太遠才縮成一團
            float near = 0.55f + 0.1f * Trio.ActiveCount;
            if (PetPhys.FlatDist(m, leader) > near && !mofuScared)
            {
                mofuRepath -= dt;
                if (mofuRepath <= 0f || PetPhys.FlatDist(mofuPathTo, leader) > 0.25f || mofuPath.Count == 0)
                {
                    MofuFindPath(m, leader); mofuPathTo = leader; mofuRepath = 0.25f;
                }
                float budget = MofuSpeed * dt;
                while (budget > 0f && mofuPath.Count > 0)
                {
                    var wp = mofuPath[0];
                    if (PetPhys.FlatDist(wp, leader) < near) { mofuPath.Clear(); break; }
                    var to = PetPhys.Flat(wp - m);
                    float d = to.magnitude;
                    var next = d <= budget ? new Vector3(wp.x, m.y, wp.z) : m + to / d * budget;
                    if (!InLamp(next) && !(PetPhys.FlatDist(next, leader) < PetPhys.FlatDist(m, leader))) break;   // 前面是暗的就不走；朝你靠近的那一步可以   // 前面是暗的：不敢再走
                    budget -= Mathf.Min(d, budget);
                    if (d > 0.001f) mofuFace = to;
                    m = next; mofuMoving = true;
                    if (d <= MofuSpeed * dt + 1e-4f && PetPhys.FlatDist(m, wp) < 0.01f) mofuPath.RemoveAt(0);
                }
            }
            else if (PetPhys.FlatDist(m, leader) <= near) { var f = PetPhys.Flat(leader - m); if (f.sqrMagnitude > 0.01f) mofuFace = f; }
            if (mofuScared)
            {
                scaredPopT -= dt;
                if (scaredPopT <= 0f) { scaredPopT = ScaredRepeatSeconds; Popup(MofuScared, Pet.transform.position + Vector3.up * 0.7f, new Color(1f, 0.92f, 0.8f), 0.8f); }
            }
            // 腳下的高度：地板、箱子、矮牆頂、磚台（翻牆時一跳一跳地上下）
            float gy = 0f;
            foreach (var hit in Physics.RaycastAll(new Vector3(m.x, 1.5f, m.z), Vector3.down, 1.7f, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore))
                if (!(hit.collider is CharacterController) && hit.collider.name != "GapGate" && hit.point.y < 1.0f) gy = Mathf.Max(gy, hit.point.y);
            m.y = Mathf.Lerp(mofuSpot.y, gy, 1f - Mathf.Exp(-12f * dt));
            mofuSpot = m;
            if (!MofuFreed && PetPhys.FlatDist(m, PetRuins.MoonSpot) < PetRuins.MoonSpotR) MofuReachedLadder();   // 一踏進月光就安心了
        }
        private void MofuReachedLadder()
        {
            MofuFreed = true;
            mofuMoving = false; mofuScared = false;
            Pet.Body.localScale = Vector3.one;
            Reach(RuinStage.MofuFreed);
            Popup(MofuRelieved, Pet.transform.position + Vector3.up * 0.7f, new Color(1f, 0.85f, 0.6f), 1.2f);
        }

        /// <summary>陶土碰到水會軟掉：一踩進水灘就縮回岸上。</summary>
        private void StepWater()
        {
            var pp = Player.transform.position;
            if (!PetRuins.InWater(pp)) { lastDry = pp; return; }
            if (lastDry == Vector3.zero || !PetRuins.InCellar(lastDry)) lastDry = PetRuins.CellarArrive;
            Player.Teleport(lastDry, Player.transform.eulerAngles.y);
            Trio.Stomp();
            Noise(ClayWet, pp + Vector3.up * (Trio.Height + 0.3f));
            if (!wetShown) { wetShown = true; Banner("陶土碰到水會軟掉……還是繞過去吧。", 5f); }
        }
        private Vector3? lookQuietAt, quietAt;
        private string quietKeep;
        private const float QuietLeave = 0.7f;
        private void TakeBread()
        {
            lookQuietAt = Player.transform.position;
            HasBread = true;
            breadBall = Trio.Active.M[Trio.Active.M.Count - 1];
            Reach(RuinStage.HasBread);
            Banner(MofuFreed ? "一塊麵包……有點硬了。牠應該會喜歡吧。" : "一塊麵包……有點硬了。", 5f);
        }

        private void FeedPet()
        {
            Fed = true;
            ruin.Bread.gameObject.SetActive(false);
            Pet.Body.localRotation = Quaternion.identity;
            Pet.PopTo(Pet.transform.position + Vector3.up * 0.3f);
            Popup(MofuLove, Pet.transform.position + Vector3.up * 1.0f, new Color(1f, 0.55f, 0.6f), 1.6f);
            Reach(RuinStage.Fed);
            Banner("吃得好香……牠好像想跟著我們。", 7f);
        }

        /// <summary>弱提示：只在「現在做了會有進展」的東西旁邊飄灰塵。</summary>
        private void StepHints()
        {
            void Set(Hint h, bool on, Vector3 pos)
            {
                if (!hints.TryGetValue(h, out var ps)) return;
                if (on) { ps.transform.position = pos; if (!ps.isEmitting) ps.Play(); }
                else if (ps.isEmitting) ps.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            bool up = !InCellar;
            int n = Trio.ActiveCount;
            Set(Hint.Ember, up && !EmberTaken, PetRuins.FirePos + Vector3.up * 0.2f);
            Set(Hint.Flue, up && EmberTaken && !MidFound && Player.transform.position.x > 0.4f && Player.transform.position.z > 1.8f && Player.transform.position.x < 2.4f, PetRuins.FluePos + Vector3.up * 0.2f);
            Set(Hint.Crate, up && !MidFound && !CrateReady && EmberTaken, ruin.Crate.T.position + Vector3.up * 0.3f);
            Set(Hint.Mid, up && !MidFound && CrateReady, PetRuins.MidShelf + Vector3.up * 0.3f);
            Set(Hint.Bricks, up && !BigFound && n >= 2, PetRuins.BrickPos + Vector3.up * 0.5f);
            Set(Hint.Bundle, up && BigFound && !WoodIn, ruin.Bundle.T.position + Vector3.up * 0.25f);
            Set(Hint.Pedal, up && WoodIn && !Roaring && n == 3, PetRuins.PedalPos + Vector3.up * 0.25f);
            Set(Hint.Absorb, up && Roaring && !FireAbsorbed, PetRuins.MouthPos + Vector3.up * 0.5f);
            Set(Hint.Hatch, up && FireAbsorbed && !MofuFreed, PetRuins.TrapPos + Vector3.up * 0.25f);
            Set(Hint.Gap, InCellar && !MofuOut, PetRuins.GapPos + Vector3.up * 0.3f);
            Set(Hint.Bread, MofuFreed && !HasBread && !Fed && up, PetRuins.BreadPos + Vector3.up * 0.2f);
            Set(Hint.Mofu, HasBread && MofuFreed && !Fed && InCellar == PetRuins.InCellar(mofuSpot), Pet.transform.position + Vector3.up * 0.3f);
            Set(Hint.Exit, up && Fed && FireAbsorbed, PetRuins.ExitPos + new Vector3(-1f, 0.8f, 0f));
        }

        private static bool Near(Vector3 target, Vector3 pp, float extra = 0f) => PetPhys.FlatDist(target, pp) < (RuinReach + extra) * 0.5f &&   // 使用者 2026-12-11：範圍減半，要走到旁邊才出現
 Mathf.Abs(target.y - pp.y) < 2f;

        private void StepFire(float dt)
        {
            // 餘燼：一點紅光一明一暗（柴燒起來之後就看不到了）。
            if (ruin.Ember.gameObject.activeSelf)
            {
                float k = EmberTaken ? 0.6f : 1f - 0.4f * emberP;
                ruin.EmberLight.intensity = (0.75f + 0.25f * Mathf.Sin(Clock * 2.3f) + 0.1f * Mathf.Sin(Clock * 7.1f)) * k * 0.55f;
                if (WoodIn && fireLevel > 0.3f) ruin.Ember.gameObject.SetActive(false);
            }
            fireLevel = Mathf.MoveTowards(fireLevel, fireTarget, dt * 0.5f);
            if (!ruin.FireFx.gameObject.activeSelf) return;
            float lv = fireLevel;
            for (int i = 0; i < ruin.Flames.Length; i++)
            {
                float t = Clock * (5f + i * 1.3f) + i * 2.1f;
                bool inner = i >= 3;
                float h = (inner ? 0.5f : 0.75f) * (0.35f + 1.25f * lv) * (0.85f + 0.2f * Mathf.Sin(t) + 0.1f * Mathf.Sin(t * 2.7f));
                float w = (inner ? 0.24f : 0.36f) * (0.6f + 0.6f * lv);
                var off = new Vector3(Mathf.Cos(i * 2.1f), 0f, Mathf.Sin(i * 2.1f)) * (inner ? 0.06f : 0.18f);
                ruin.Flames[i].position = PetRuins.FirePos + off + Vector3.up * 0.1f;
                ruin.Flames[i].localScale = new Vector3(w, h, w);
            }
            float boost = pumpT > 0f ? Mathf.Sin(pumpT / 0.55f * Mathf.PI) * 0.8f : 0f;
            ruin.FireLight.intensity = (0.6f + 2.4f * lv + boost) * (1f + 0.08f * Mathf.Sin(Clock * 11f) + 0.06f * Mathf.Sin(Clock * 4.3f));
            ruin.FireLight.range = 4f + 6f * lv;
            if (ruin.Embers != null) { var em = ruin.Embers.emission; em.rateOverTime = 4f + 20f * lv + boost * 30f; }
        }

        /// <summary>碎磚滾開、柴綑滑進窯口、活板門打開、風箱和踏板。</summary>
        private void StepProps(float dt)
        {
            if (clearT > 0f && clearT < 1f)
            {
                clearT = Mathf.Min(1f, clearT + dt / 0.8f);
                float k = Mathf.SmoothStep(0f, 1f, clearT);
                for (int i = 0; i < ruin.Bricks.Length; i++)
                {
                    var from = ruin.BrickFrom[i];
                    var away = from - PetRuins.BrickPos; away.y = 0f;
                    var dir = (away + new Vector3(0f, 0f, -0.35f)).normalized;
                    var to = new Vector3(from.x, 0.07f, from.z) + dir * (0.35f + (i % 4) * 0.12f);
                    ruin.Bricks[i].position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.18f;
                    ruin.Bricks[i].rotation = Quaternion.Euler(k * (90f + i * 30f), i * 37f, k * (i % 2 == 0 ? 90f : -90f));
                }
            }
            if (bundleT > 0f && bundleT < 1f)
            {
                // 柴綑已經被推到餘燼上：火從底下燒起來，柴綑慢慢被火蓋過（不再縮小飛進去）
                bundleT = Mathf.Min(1f, bundleT + dt / 1.2f);
                var t = ruin.Bundle.T;
                t.position += Vector3.down * dt * 0.05f;
                if (bundleT >= 1f) t.gameObject.SetActive(false);
            }
            if (hatchT > 0f && hatchT < 1f)
            {
                hatchT = Mathf.Min(1f, hatchT + dt / 0.6f);
                ruin.Hatch.rotation = Quaternion.Euler(-105f * Mathf.SmoothStep(0f, 1f, hatchT), 0f, 0f);
            }
            pumpCd = Mathf.Max(0f, pumpCd - dt);
            if (pumpT > 0f)
            {
                pumpT += dt;
                float s = Mathf.Sin(Mathf.Clamp01(pumpT / 0.55f) * Mathf.PI);
                ruin.BellowsTop.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-14f, -3f, s));
                ruin.Pedal.position = PetRuins.PedalPos + Vector3.up * (0.1f - 0.05f * s);
                if (pumpT >= 0.55f) pumpT = 0f;
            }
        }

        /// <summary>走出廢墟：轉到外面（部落邊緣還沒做，暫時接小區域樣品）。</summary>
        public void GoOutside()
        {
            // 使用者 2026-12-12：走出工坊就是赤土高原；工坊不刪掉，只是先收起來，從山洞口按 E 回來時一切都還在。
            Workshop = this;
            gameObject.SetActive(false);
            CreateRedEarth(true);
        }

        /// <summary>收起來的工坊（走到外面時）。</summary>
        public static PetGame Workshop { get; private set; }

        /// <summary>從高原的山洞口回到工坊：站在東牆缺口裡面，面向大廳。</summary>
        public void ReenterFromOutside()
        {
            Workshop = null;
            Stage = RuinStage.Fed;
            transitT = -1f; transitDo = null;
            var cam = Rig.Camera;
            if (cam != null)
            {
                cam.fieldOfView = WorkshopFov; cam.nearClipPlane = 1f; cam.farClipPlane = 250f;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            }
            TunnelCamBase(WorkshopFov, 1f);
            tunW = 0f; crawlK = 0f; mofuTunK = 0f;
            rollOutT = -1f;   // 再走進洞裡會再播一次鑽出去的過場
            RenderSettings.fog = false;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambSky; RenderSettings.ambientEquatorColor = ambEq; RenderSettings.ambientGroundColor = ambGround;
            foreach (var l in FindObjectsOfType<Light>())
                if (l.type == LightType.Directional) { l.color = moonCol; l.intensity = moonInt; l.shadows = LightShadows.Soft; l.shadowStrength = 1f; l.transform.rotation = PetRuins.MoonRotation; }
            Shader.SetGlobalVector("_PetVoid", Vector4.zero);
            Player.Teleport(PetRuins.OnGround(new Vector3(4.0f, 0f, PetRuins.ExitPos.z), 0.05f), 270f);
            Pet.PopTo(Player.transform.position + new Vector3(0.7f, 0.5f, -0.6f));
            Rig.Snap(); Rig.Follow(0f);
            Fade = 1f;
            quietAt = Player.transform.position; quietKeep = "-";
        }

        /// <summary>在山洞通道裡（東牆缺口外面）。</summary>
        private bool InTunnel => !InCellar && Player != null && Player.transform.position.x > PetRuins.ExitPos.x - 0.25f && Player.transform.position.x < 30f;

        /// <summary>左上角的目標（使用者 2026-12-11：沒有文字引導很難知道要做什麼）。用自言自語的口氣。</summary>
        public string Objective()
        {
            if (Trio == null || Stage == RuinStage.Leaving) return null;
            var pp = Player.transform.position;
            bool inKiln = InKilnRoom(pp) && !InCellar;
            if (!EmberTaken) return "好冷……灰燼深處好像還有一點紅光";
            if (inKiln && !MidFound) return "窯口被堵住了。找找別的出口";
            if (!MidFound) return CrateReady ? "牠探出頭了……" : "架子上……好像有誰在動。";
            if (!BigFound) return "窯口的磚堆底下好像有誰在動。兩個一起推推看";
            if (!WoodIn) return "窯裡只剩餘燼了。把柴綑推進窯口";
            if (!Roaring) return Trio.AllTogether ? "火太小了。疊在一起去踩窯邊的風箱" : "火太小了。先疊在一起，再去踩風箱";
            if (!FireAbsorbed) return "火燒旺了。三個一起到窯口，把火吸進身體";
            if (!MofuFreed && InCellar && MofuOut) return "帶牠到梯子下的月光裡。牠只敢走在光裡，走太快會跟丟";
            if (!MofuFreed) return InCellar ? "陶缸後面有東西在發抖。縫隙這麼窄，得再小一點……" : "地板下面有聲音。打開活板門下去看看";
            if (InCellar && !Trio.AllTogether) return "把大家叫回來，再爬上去";
            if (InCellar) return "爬上去吧";
            if (!HasBread && !Fed) return "牠餓壞了。桌上好像有吃的";
            if (!Fed) return "把麵包拿給牠";
            return Trio.AllTogether ? "從東牆的缺口出去" : "先把大家叫回來";
        }

        private GUIStyle sSubtitle, sSubtitleL;

        public const float RuinPopLife = 2.0f;
        /// <summary>說話者頭頂上方一小段（主角＝整疊的高度、毛球＝模型的頂）。</summary>
        private Vector3 PopHead(Transform t)
        {
            if (t == Player.transform) return t.position + Vector3.up * (Trio.Height + 0.3f);
            if (t == Pet.transform && mofuRends != null)
            {
                float top = float.MinValue; foreach (var r in mofuRends) if (r.enabled && !(r is ParticleSystemRenderer)) top = Mathf.Max(top, r.bounds.max.y);
                if (top > float.MinValue) return new Vector3(t.position.x, top + 0.2f, t.position.z);
            }
            return t.position + Vector3.up * 0.6f;
        }
        /// <summary>左上角的方位標（使用者 2026-12-11：方便描述位置）：北＝窯那邊、東＝出口那邊。跟著鏡頭轉。</summary>
        private void DrawCompass(Camera cam)
        {
            var f = PetPhys.Flat(cam.transform.forward); var rgt = PetPhys.Flat(cam.transform.right);
            if (f.sqrMagnitude < 1e-4f) return;
            f.Normalize(); rgt.Normalize();
            var ctr = new Vector2(52f, 92f);
            GUI.color = new Color(0f, 0f, 0f, 0.28f);
            GUI.DrawTexture(new Rect(ctr.x - 36f, ctr.y - 36f, 72f, 72f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            int old = sText.fontSize; var oa = sText.alignment;
            sText.fontSize = 13; sText.alignment = TextAnchor.MiddleCenter;
            foreach (var (d, name, col) in new[] { (Vector3.forward, "北", new Color(1f, 0.55f, 0.45f)), (Vector3.right, "東", Color.white), (Vector3.back, "南", Color.white), (Vector3.left, "西", Color.white) })
            {
                var s = new Vector2(Vector3.Dot(d, rgt), -Vector3.Dot(d, f)) * 25f;
                Shadow(new Rect(ctr.x + s.x - 12f, ctr.y + s.y - 10f, 24f, 20f), name, col, sText);
            }
            Shadow(new Rect(ctr.x - 6f, ctr.y - 9f, 12f, 18f), "·", new Color(1f, 1f, 1f, 0.8f), sText);
            sText.fontSize = old; sText.alignment = oa;
        }
        private void DrawBubble(Camera cam, Pop p)
        {
            var at = p.Follow != null ? PopHead(p.Follow) : p.Pos;
            if (!ToScreen(cam, at, out var tip)) return;
            float age = p.Age;
            float pop = age < 0.12f ? Mathf.Lerp(0.3f, 1.15f, age / 0.12f) : age < 0.22f ? Mathf.Lerp(1.15f, 1f, (age - 0.12f) / 0.1f) : 1f;
            float a = Mathf.Clamp01((RuinPopLife - age) / 0.45f);
            if (a <= 0f) return;
            if (p.Noise) { DrawNoise(cam, p, a); return; }
            bool emote = p.Text.Length <= 5 || p.Text.StartsWith("(");   // 顏文字也用圓泡泡、大字
            int old = sWorld.fontSize; var oldStyle = sWorld.fontStyle;
            sWorld.fontSize = emote ? 17 : 13; sWorld.fontStyle = emote ? FontStyle.Bold : FontStyle.Normal;
            var size = sWorld.CalcSize(new GUIContent(p.Text));
            float h = emote ? 28f : 24f, w = emote ? Mathf.Max(h, size.x + 12f) : size.x + 20f;
            var oldM = GUI.matrix;
            GUIUtility.ScaleAroundPivot(new Vector2(pop, pop), tip);
            var box = new Rect(tip.x - w / 2f, tip.y - h - 6f, w, h);
            var fill = new Color(1f, 0.96f, 0.88f, 0.88f * a);
            // 尖角：一個轉 45° 的小方塊，壓在泡泡下緣
            var m2 = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(tip.x, tip.y - 7f));
            GUI.DrawTexture(new Rect(tip.x - 4.5f, tip.y - 11.5f, 9f, 9f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, 1.5f);
            GUI.matrix = m2;
            GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, fill, 0f, h / 2f);
            var ink = p.Text.Contains("♥") ? new Color(0.9f, 0.35f, 0.42f, a) : new Color(0.32f, 0.22f, 0.15f, a);
            var oc = sWorld.normal.textColor; sWorld.normal.textColor = ink;
            GUI.Label(new Rect(box.x, box.y - 1f, box.width, box.height), p.Text, sWorld);
            sWorld.normal.textColor = oc; sWorld.fontSize = old; sWorld.fontStyle = oldStyle;
            GUI.matrix = oldM;
        }
        private void DrawNoise(Camera cam, Pop p, float a)
        {
            if (!ToScreen(cam, p.Pos, out var sp)) return;
            float fadeIn = Mathf.Clamp01(p.Age / 0.2f);
            // 微微發抖：左右小幅抖動＋慢慢晃
            sp += new Vector2(Mathf.Sin(p.Age * 47f) * 1.6f + Mathf.Sin(p.Age * 3f) * 3f, Mathf.Sin(p.Age * 39f) * 1.0f);
            int old = sWorld.fontSize; var oldStyle = sWorld.fontStyle;
            sWorld.fontSize = 16; sWorld.fontStyle = FontStyle.Normal;
            Shadow(new Rect(sp.x - 60f, sp.y - 12f, 120f, 24f), p.Text, new Color(1f, 0.95f, 0.85f, 0.7f * a * fadeIn), sWorld);
            sWorld.fontSize = old; sWorld.fontStyle = oldStyle;
        }
        private const float SubtitleTop = .72f;
        private void DrawRuinsHud(Camera cam, float W, float H)
        {
            // 表情泡泡（使用者 2026-12-11：飄字效果不好 → 改成一般遊戲的做法）：
            // 說話者頭上一個奶油色圓角泡泡＋往下的小尖角；短的符號（？ ♪ ♥ ……）用圓泡泡、字大一點，句子用長條泡泡。
            // 彈出來（放大到 1.15 再回 1）、停一下、原地淡出。
            foreach (var p in pops) DrawBubble(cam, p);            DrawCompass(cam);
            // 文案（使用者 2026-12-11）：像對話字幕一樣放在畫面中下，白字、小一點、不要黑底；出現和消失時淡入淡出。
            if (BannerText != null)
            {
                if (sSubtitle == null) sSubtitle = new GUIStyle(sCenter) { fontSize = 17, fontStyle = FontStyle.Normal, wordWrap = true };
                float a = Mathf.Clamp01(bannerLeft / 0.5f);
                // 打字時字不要跟著置中亂跳：用整句的寬度定好起點，靠左一個字一個字長出來
                if (sSubtitleL == null) sSubtitleL = new GUIStyle(sSubtitle) { alignment = TextAnchor.MiddleLeft, wordWrap = false };
                float fw = Mathf.Min(760f, sSubtitleL.CalcSize(new GUIContent(BannerText)).x);
                var r = new Rect(W / 2f - fw / 2f, H * SubtitleTop, 760f, 52f);
                Shadow(r, BannerTyped, new Color(1f, 1f, 1f, a), sSubtitleL);
            }
            // 互動提示（使用者 2026-12-11）：交互物旁邊一個小標籤「[E] 抓住木箱」，不用底下的大框。
            if (!string.IsNullOrEmpty(Prompt) && promptAt.HasValue && ToScreen(cam, promptAt.Value, out var ps))
            {
                // 只留 E（使用者 2026-12-11）：同一個東西只有一種互動，看到 E 就知道能按；方塊縮小 15%。
                // 要「按住」的互動：E 底下多一條細細的進度條，還沒按時是空的，提示這要按住。
                bool key = Prompt.StartsWith("E ");
                const float s = 15f;
                float x = ps.x - s / 2f, y = ps.y - s / 2f;
                if (key)
                {
                    float alpha = Mathf.SmoothStep(0f, 1f, workshopKeyTime / WorkshopKeyFadeSeconds);
                    y += 4f * (1f - alpha);
                    var originalColour = GUI.color;
                    GUI.color = new Color(.95f, .93f, .88f, .95f * alpha);
                    GUI.DrawTexture(new Rect(x, y, s, s), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, Color.white, 0f, 3f);
                    GUI.color = new Color(0.15f, 0.12f, 0.1f, alpha);
                    int oc = sCenter.fontSize; sCenter.fontSize = 11;
                    GUI.Label(new Rect(x, y, s, s), "E", sCenter);
                    sCenter.fontSize = oc;
                    if (Prompt.Contains("按住"))
                    {
                        float prog = !EmberTaken ? emberP : absorbP;
                        GUI.color = new Color(0f, 0f, 0f, 0.45f * alpha);
                        GUI.DrawTexture(new Rect(x - 2f, y + s + 3f, s + 4f, 3f), Texture2D.whiteTexture);
                        GUI.color = new Color(1f, 0.72f, 0.35f, alpha);
                        GUI.DrawTexture(new Rect(x - 2f, y + s + 3f, (s + 4f) * Mathf.Clamp01(prog), 3f), Texture2D.whiteTexture);
                    }
                    GUI.color = originalColour;
                }
                else Shadow(new Rect(ps.x - 150f, ps.y - 12f, 300f, 24f), Prompt, Color.white, sWorld);
            }
            DrawWorkshopGuide(W, H);
            DrawThirdPersonNote(W);
            if (Fade > 0.001f)
            {
                GUI.color = new Color(0f, 0f, 0f, Fade);
                GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
    }
}
