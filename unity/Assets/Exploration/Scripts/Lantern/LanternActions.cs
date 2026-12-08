using System.Collections.Generic;
using Shepherd.Battle.UI.Arena;
using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 一個影格的動作輸入（情境操作，不用切模式）：
    /// Primary＝左鍵（射擊；抓著東西時是丟出），Interact＝E（抓取／放下、按住復原、閱讀），Deploy＝Q（擬態錨定）。
    /// </summary>
    public struct LanternActionInput
    {
        public bool Primary;
        public bool Interact;
        public bool Deploy;

        public static LanternActionInput None => new LanternActionInput();
    }

    /// <summary>
    /// 右手穩定器與情境互動（灰盒原型）：
    /// - 左鍵射擊：按住蓄力、放開射出；每發消耗穩定器能量（輕射 10、滿蓄力 20），停手後慢慢回復。
    ///   子彈沿準心那條線飛（畫面上從裝置射出、很快匯到準心線），只有準心很接近敵人時才有輕微瞄準輔助。
    /// - E：對著可以搬的東西＝抓起（抓著時左鍵丟出、再按 E 放下）；按住 E 對著倒下的東西＝復原；對著筆記＝閱讀。
    /// - Q：擬態錨定——在準心處展開一個暫時的穩定場（場內是真實、擋光球、失序體變慢），兩次，會充能。
    /// </summary>
    public sealed class LanternActions
    {
        public const float ChargeSeconds = 1.1f;
        public const float Reach = 6.5f;
        public const float MaxEnergy = 100f;
        public const float EnergyRegen = 8f;
        public const float AssistAngle = 4f;

        private sealed class Shot
        {
            public Transform T;
            public Vector3 Origin, Dir, Offset;
            public float Dist, Speed, Charge, Life;
            public Transform Homing;
        }

        public sealed class Shield
        {
            public Vector3 Center;
            public float Radius, Life;
            public Transform Visual;
        }

        public const float ShieldRadius = 2.3f;
        public const float ShieldSeconds = 8f;
        public const int ShieldCharges = 2;
        public const float ShieldRecharge = 14f;

        public float Energy { get; private set; } = MaxEnergy;
        public float Charge { get; private set; }
        public float ThrowCharge { get; private set; }
        public LanternTetherable Held { get; private set; }
        public LanternRestorable Restoring { get; private set; }
        /// <summary>玩家的手最高能伸到哪裡（世界 y）；null＝不限制。記憶年齡的身體大小會影響（設計總綱 §11）。</summary>
        public System.Func<float> ReachTop;
        /// <summary>這件東西現在搆得到嗎（只看高度）。</summary>
        public bool CanReach(LanternRestorable r) => r == null || ReachTop == null || float.IsNegativeInfinity(r.ReachY) || ReachTop() >= r.ReachY;
        public const string TooHighPrompt = "（太高了，手搆不到。要是有東西可以墊腳……）";
        public Component Aimed { get; private set; }
        public int ShotsFired { get; private set; }
        public int Impacts { get; private set; }
        public int TargetHits { get; private set; }
        public int EnemyHits { get; private set; }
        public int Restored { get; private set; }
        public int Placed { get; private set; }
        public Vector3 LastImpact { get; private set; }
        public Vector3 HoldPoint { get; private set; }
        public string Prompt { get; private set; } = "";
        public LanternReadable LastRead { get; private set; }
        public int ShieldChargesLeft { get; private set; } = ShieldCharges;
        public float ShieldRechargeTimer { get; private set; }
        public readonly List<Shield> Shields = new List<Shield>();

        public System.Func<IEnumerable<Component>> Targets;
        public LanternAudio Audio;
        public ParticleSystem Particles => burst;
        /// <summary>閱讀時呼叫（舊介面，保留）。</summary>
        public System.Action<LanternReadable> OnRead;
        /// <summary>E 拿起可以近看的東西時呼叫（QA 進入近看畫面）。</summary>
        public System.Action<LanternInspectable> OnInspect;
        public int Toggled { get; private set; }
        /// <summary>近看中：不處理射擊與互動。</summary>
        public bool Suspended;

        private readonly Camera cam;
        private readonly LanternRig rig;
        private readonly LanternGraybox world;
        private readonly List<Shot> shots = new List<Shot>();
        private readonly LineRenderer beam;
        private readonly ParticleSystem burst;
        private readonly Material shotMat, shieldMat;
        private readonly Light holdLight;
        private bool primaryWas, interactWas, deployWas;
        private float holdDistance = 2f;
        private float time, sinceShot = 99f;
        private readonly int mask;

        public LanternActions(Camera cam, LanternRig rig, LanternGraybox world)
        {
            this.cam = cam;
            this.rig = rig;
            this.world = world;
            mask = ~(1 << LanternRig.ViewLayer);

            var bg = new GameObject("StabilizerBeam");
            bg.transform.SetParent(world.Root, false);
            beam = bg.AddComponent<LineRenderer>();
            beam.sharedMaterial = LanternReveal.Additive;
            beam.positionCount = 16;
            beam.widthMultiplier = 0.018f;
            beam.numCapVertices = 2;
            beam.enabled = false;
            beam.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var pg = new GameObject("GlitchBurst");
            pg.transform.SetParent(world.Root, false);
            burst = pg.AddComponent<ParticleSystem>();
            burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = burst.main;
            main.playOnAwake = false;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.7f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.015f, 0.06f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.55f), new Color(0.6f, 0.95f, 1f));
            main.gravityModifier = -0.05f;
            main.maxParticles = 800;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = burst.emission;
            em.rateOverTime = 0f;
            var shape = burst.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.1f;
            var pr = burst.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = LanternReveal.Additive;
            pr.renderMode = ParticleSystemRenderMode.Stretch;
            pr.lengthScale = 2.5f;

            shotMat = ArenaArt.Mat(new Color(1f, 0.9f, 0.7f), 0.2f, new Color(5f, 3.8f, 2.2f));
            shotMat.name = "StabilizerShot";
            shieldMat = new Material(LanternReveal.Additive) { name = "MimicAnchorDome", hideFlags = HideFlags.DontSave };
            shieldMat.SetColor("_BaseColor", new Color(0.55f, 0.85f, 1f, 0.12f));

            var hl = new GameObject("TetherGlow");
            hl.transform.SetParent(world.Root, false);
            holdLight = hl.AddComponent<Light>();
            holdLight.type = LightType.Point;
            holdLight.range = 1.6f;
            holdLight.intensity = 0f;
            holdLight.shadows = LightShadows.None;

            if (world.Target != null) world.Target.Glitch = burst;
        }

        public void Destroy()
        {
            foreach (var s in shots) if (s.T != null) ArenaArt.Kill(s.T.gameObject);
            shots.Clear();
            foreach (var s in Shields) if (s.Visual != null) ArenaArt.Kill(s.Visual.gameObject);
            Shields.Clear();
            ArenaArt.Kill(shotMat);
            ArenaArt.Kill(shieldMat);
        }

        /// <summary>打開的電燈開關數（射擊或按 E）。</summary>
        public int SwitchesHit { get; private set; }
        /// <summary>正在推的門的進度（畫面上的小條）；沒在推時是 -1。</summary>
        public float StruggleProgress { get; private set; } = -1f;

        /// <summary>剛剛在推這扇門，而且人還在門前（2.2 m 內）、大致面向它。</summary>
        private bool StillPushing(LanternStruggle s)
        {
            if (!s.Pushing) return false;
            var col = s.GetComponent<Collider>();
            var c = col != null ? col.bounds.center : s.transform.position;
            var v = c - cam.transform.position;
            return v.magnitude < 2.2f && Vector3.Dot(cam.transform.forward, v.normalized) > 0.45f;
        }
        public int StrugglesOpened { get; private set; }

        public void AddEnergy(float v) => Energy = Mathf.Min(MaxEnergy, Energy + v);
        public static float ShotCost(float charge) => 10f + 10f * Mathf.Clamp01(charge);

        // ---------------- 瞄準 ----------------

        private Ray AimRay => new Ray(cam.transform.position, cam.transform.forward);

        /// <summary>玩家自己的身體（瞄準、視線都要略過；幼年低頭看地上時，視線會穿過自己的身體）。</summary>
        public Collider Self;

        private bool CastSkipSelf(Vector3 from, Vector3 dir, float radius, float dist, out RaycastHit best)
        {
            var hits = radius > 0f ? Physics.SphereCastAll(from, radius, dir, dist, mask, QueryTriggerInteraction.Ignore)
                                   : Physics.RaycastAll(from, dir, dist, mask, QueryTriggerInteraction.Ignore);
            best = default(RaycastHit);
            float bd = float.MaxValue;
            foreach (var h in hits)
            {
                if (h.collider == null || (Self != null && h.collider == Self)) continue;
                if (radius > 0f && h.distance <= 0f && h.point == Vector3.zero) continue;   // 一開始就重疊的（和單次 SphereCast 一樣不算）
                if (h.distance < bd) { bd = h.distance; best = h; }
            }
            return bd < float.MaxValue;
        }

        private bool LineOfSight(Vector3 to, Component target)
        {
            if (SeeTo(to, target)) return true;
            // 寬容（§16.2）：高櫃頂上只露出上緣的東西、打開的抽屜裡被面板擋住一點的東西，看得到上緣也算看得到。
            var col = target != null ? target.GetComponentInChildren<Collider>() : null;
            if (col != null && (target is LanternPickup || target is LanternInspectable))
                return SeeTo(col.bounds.center + Vector3.up * col.bounds.extents.y * 0.85f, target);
            return false;
        }

        private bool SeeTo(Vector3 to, Component target)
        {
            var from = cam.transform.position;
            var d = to - from;
            RaycastHit hit;
            if (!CastSkipSelf(from, d.normalized, 0f, d.magnitude, out hit)) return true;
            if (hit.collider == null || target == null) return false;
            if (hit.collider.GetComponentInParent(target.GetType()) == target) return true;
            // 擋住的是裝著它的那個（已打開的）容器本身：算看得到。
            var inside = target is LanternInspectable ins ? ins.Inside : target is LanternPickup pk ? pk.Inside : null;
            if (inside == null || !inside.IsOpen) return false;
            // 擋住的是打開的容器本身，或裝著那個蓋子的盒身（鐵盒：蓋子掀開了，盒身的碰撞不算擋住）。
            return hit.collider.GetComponentInParent<LanternToggle>() == inside || inside.transform.IsChildOf(hit.collider.transform);
        }

        /// <summary>準星直接對到的東西：只接受指定的元件種類（不會把牆的 Transform 當成目標）。</summary>
        private static readonly System.Type[] TargetTypes = { typeof(LanternTarget), typeof(LanternEnemy), typeof(LanternBoss), typeof(LanternPhrase), typeof(LanternSwitch) };
        private static readonly System.Type[] InteractTypes = { typeof(LanternTetherable), typeof(LanternRestorable), typeof(LanternStruggle), typeof(LanternToggle), typeof(LanternPickup), typeof(LanternInspectable), typeof(LanternSwitch), typeof(LanternUsable) };

        private static Component Pick(Collider col, System.Type[] types)
        {
            // 從撞到的那個物件往上找，最近的那一層先算（抽屜裡的信封：先是信封，不是抽屜）。
            for (var tr = col.transform; tr != null; tr = tr.parent)
                foreach (var t in types)
                {
                    var c = tr.GetComponent(t);
                    if (c == null) continue;
                    if (c is LanternStruggle && ((LanternStruggle)c).Done) continue;
                    if (!Available(c)) continue;
                    return c;
                }
            return null;
        }

        /// <summary>現在碰不碰得到：裝在容器裡（冰箱、抽屜、鐵盒）要容器打開；拿在手上的不算。</summary>
        public static bool Available(Component c)
        {
            LanternToggle inside = c is LanternToggle tg ? tg.Inside : c is LanternInspectable ins ? ins.Inside : c is LanternPickup pk ? pk.Inside : null;
            if (inside != null && !inside.IsOpen) return false;
            if (c is LanternPickup p && p.Held) return false;
            return true;
        }

        /// <summary>手搆得到這個高度嗎（世界座標 y；負無限＝不限）。跟著記憶年齡的身高走。</summary>
        public bool CanReachY(float y) => ReachTop == null || float.IsNegativeInfinity(y) || ReachTop() >= y;

        /// <summary>E 互動要走到多近（量到物件最近的表面）：一般 2.2 m；用提燈抓東西可以遠一點。</summary>
        public const float InteractReach = 2.2f, TetherReach = 4.0f;

        public static float ReachOf(Component c) => c is LanternTetherable ? TetherReach : InteractReach;
        /// <summary>提燈放下時沒有光束可以牽引：要走到旁邊用手拿（和一般互動一樣近）。</summary>
        private float ReachNow(Component c) => c is LanternTetherable && !HandsOnly ? TetherReach : InteractReach;
        /// <summary>提燈放在別處（例如縫紉機桌上）：改用手抱著搬，沒有光束（使用者 2026-11-17）。</summary>
        public bool HandsOnly => rig != null && rig.PlacedAt.HasValue;
        /// <summary>手上抱著東西（例如那件外套）時不能再抓別的東西。</summary>
        public System.Func<bool> GrabBlocked;
        /// <summary>牽引或復原的光束現在有沒有畫出來。</summary>
        public bool BeamVisible => beam != null && beam.enabled;

        /// <summary>眼睛到物件最近表面的距離（大東西像門、櫃子，量到最近的那一面）。</summary>
        private float SurfaceDistance(Component c)
        {
            var col = c.GetComponent<Collider>() ?? c.GetComponentInChildren<Collider>();
            var eye = cam.transform.position;
            if (col != null && col.enabled) return Vector3.Distance(col.ClosestPoint(eye), eye);
            return Vector3.Distance(Center(c), eye);
        }

        private Component FindAimedOf(IEnumerable<Component> candidates, System.Type[] types, float maxAngle, float range, System.Func<Component, float> reachOf = null)
        {
            RaycastHit hit;
            float wallDist = range;
            var ar = AimRay;
            // 先用細的射線：正對著的東西優先（例如高櫃頂上的鐵盒，不會被下面那扇門的上緣搶走）；細射線沒對到可以互動的東西才用粗一點的。
            bool any = CastSkipSelf(ar.origin, ar.direction, 0f, range, out hit) && Pick(hit.collider, types) != null;
            if (!any)
            {
                // 細射線被邊緣擋住（例如高櫃頂的前緣），但準心幾乎正對著某個看得到的東西：先給它（不讓旁邊那扇門的上緣搶走）。
                Component precise = null;
                float pa = 1.5f;
                foreach (var c in candidates)
                {
                    if (c == null || !c.gameObject.activeInHierarchy) continue;
                    var cd = Center(c) - ar.origin;
                    if (cd.magnitude > range || (reachOf != null && SurfaceDistance(c) > reachOf(c))) continue;
                    float a = Vector3.Angle(ar.direction, cd);
                    if (a < pa && LineOfSight(Center(c), c)) { pa = a; precise = c; }
                }
                if (precise != null) return precise;
                any = CastSkipSelf(ar.origin, ar.direction, 0.1f, range, out hit);
            }
            if (any)
            {
                var direct = Pick(hit.collider, types);
                // 對著打開的容器（抽屜、冰箱、鐵盒）而裡面的東西也在準心附近：先給裡面的東西（不然一直選到抽屜本身）。
                // 拿得起來的盒子（鐵盒）本身有打開的蓋子：正對著裡面的東西時也先給裡面的東西。
                var box = direct as LanternToggle;
                if (box == null && direct is LanternPickup dp) foreach (var lid in dp.GetComponentsInChildren<LanternToggle>()) if (lid.IsOpen) { box = lid; break; }
                if (box != null && box.IsOpen)
                {
                    Component inner = null;
                    float ia = Mathf.Min(maxAngle, 3f);   // 只在幾乎正對著裡面的東西時才讓給它；對著抽屜面板／把手還是開關抽屜
                    foreach (var c in candidates)
                    {
                        var cin = c is LanternInspectable ins ? ins.Inside : c is LanternPickup pk ? pk.Inside : null;
                        if (cin != box || !c.gameObject.activeInHierarchy) continue;
                        if (reachOf != null && SurfaceDistance(c) > reachOf(c)) continue;
                        float a = Vector3.Angle(cam.transform.forward, Center(c) - cam.transform.position);
                        if (a < ia && LineOfSight(Center(c), c)) { ia = a; inner = c; }
                    }
                    if (inner != null) return inner;
                }
                if (direct != null && (!(direct is LanternRestorable) || !((LanternRestorable)direct).Done) && (reachOf == null || hit.distance <= reachOf(direct))) return direct;
                wallDist = hit.distance + 0.5f;
            }
            Component best = null;
            float bestAngle = maxAngle;
            foreach (var c in candidates)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                var center = Center(c);
                var d = center - cam.transform.position;
                if (d.magnitude > range || d.magnitude > wallDist + 1.5f) continue;
                if (reachOf != null && SurfaceDistance(c) > reachOf(c)) continue;
                float a = Vector3.Angle(cam.transform.forward, d);
                if (a < bestAngle && LineOfSight(center, c)) { bestAngle = a; best = c; }
            }
            return best;
        }

        // ---------------- 試玩回饋：互動容錯與靠近提示（只有 GuidanceAssist 開著才有；正式關卡預設關） ----------------

        /// <summary>QA 旗標：準心容錯放寬（錐角 7°→11°、滑開 16° 內還黏著剛剛那個東西），並計算 <see cref="Near"/>。</summary>
        public bool GuidanceAssist;
        public const float AssistCone = 11f, StickyAngle = 16f, NearAngle = 40f, NearExtra = 0.6f;
        /// <summary>沒對準任何東西、但手邊（搆得到＋0.6 m、視線前方 40° 內、看得到）有可以互動的東西：給準心一點點變化，不標出是哪個。</summary>
        public Component Near { get; private set; }
        private Component lastAimed;

        private bool IsInteractable(Component c) { foreach (var x in Interactables()) if (ReferenceEquals(x, c)) return true; return false; }

        private bool StillAimable(Component c)
        {
            if (c == null || !c.gameObject.activeInHierarchy || !IsInteractable(c)) return false;
            if (SurfaceDistance(c) > ReachNow(c)) return false;
            var center = Center(c);
            return Vector3.Angle(cam.transform.forward, center - cam.transform.position) < StickyAngle && LineOfSight(center, c);
        }

        private Component FindNear()
        {
            Component best = null; float bestD = float.MaxValue;
            foreach (var c in Interactables())
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                float d = SurfaceDistance(c);
                if (d > ReachNow(c) + NearExtra || d >= bestD) continue;
                var center = Center(c);
                if (Vector3.Angle(cam.transform.forward, center - cam.transform.position) > NearAngle || !LineOfSight(center, c)) continue;
                bestD = d; best = c;
            }
            return best;
        }

        private T FindAimed<T>(IEnumerable<T> candidates, float maxAngle, float range) where T : Component
        {
            RaycastHit hit;
            if (Physics.SphereCast(AimRay, 0.1f, out hit, range, mask, QueryTriggerInteraction.Ignore))
            {
                var direct = hit.collider.GetComponentInParent<T>();
                if (direct != null && typeof(T) != typeof(Component)) return direct;
            }
            T best = null;
            float bestAngle = maxAngle;
            foreach (var c in candidates)
            {
                if (c == null || !c.gameObject.activeInHierarchy) continue;
                var center = Center(c);
                var d = center - cam.transform.position;
                if (d.magnitude > range) continue;
                float a = Vector3.Angle(cam.transform.forward, d);
                if (a < bestAngle && LineOfSight(center, c)) { bestAngle = a; best = c; }
            }
            return best;
        }

        private static Vector3 Center(Component c)
        {
            var col = c.GetComponentInChildren<Collider>();
            return col != null ? col.bounds.center : c.transform.position;
        }

        private IEnumerable<Component> AimTargets()
        {
            if (world.Target != null) yield return world.Target;
            if (Targets != null) foreach (var c in Targets()) if (c != null) yield return c;
        }

        private IEnumerable<Component> Interactables()
        {
            foreach (var t in world.Tetherables) if (t != null) yield return t;
            foreach (var r in world.Restorables) if (r != null && !r.Done) yield return r;
            foreach (var t in world.Toggles) if (t != null && Available(t)) yield return t;
            foreach (var p in world.Pickups) if (p != null && Available(p)) yield return p;
            foreach (var i in world.Inspectables) if (i != null && Available(i)) yield return i;
            foreach (var s in world.Switches) if (s != null && !s.On) yield return s;
            foreach (var s in world.Struggles) if (s != null && !s.Done) yield return s;
            foreach (var u in world.Usables) if (u != null && u.gameObject.activeInHierarchy) yield return u;
        }

        // ---------------- 每個影格 ----------------

        public void Step(float dt, LanternActionInput inp)
        {
            time += dt;
            sinceShot += dt;
            bool pDown = inp.Primary && !primaryWas, pUp = !inp.Primary && primaryWas;
            bool eDown = inp.Interact && !interactWas;
            bool qDown = inp.Deploy && !deployWas;
            primaryWas = inp.Primary;
            interactWas = inp.Interact;
            deployWas = inp.Deploy;
            Physics.SyncTransforms();
            if (sinceShot > 1.2f) Energy = Mathf.Min(MaxEnergy, Energy + EnergyRegen * dt);

            bool active = false;
            Aimed = null;
            Near = null;
            StruggleProgress = -1f;
            if (Carrying == null) { Carrying = null; if (rig != null) rig.HoldingItem = false; }   // 房子重建時手上的東西被清掉
            if (Carrying != null) Carrying.SetVisible(!Suspended || ShowCarriedWhileSuspended);   // 近看時手上那個先藏起來（眼前是它的複製品）
            if (Suspended) { Prompt = ""; Charge = 0f; beam.enabled = false; holdLight.intensity = 0f; Restoring = null; }
            else if (Held != null)
            {
                active = StepHeld(dt, inp, pUp, eDown);
            }
            else if (Carrying != null)
            {
                StepCarrying(eDown);
            }
            else
            {
                // 射擊（不用切模式）。
                if (inp.Primary && Energy >= ShotCost(0f)) Charge = Mathf.Min(1f, Charge + dt / ChargeSeconds);
                if (pUp && Charge > 0f)
                {
                    float c = Charge;
                    while (c > 0f && ShotCost(c) > Energy) c -= 0.1f;
                    if (c > 0f || Energy >= ShotCost(0f)) Fire(Mathf.Max(0f, c));
                    Charge = 0f;
                }
                if (pDown && Energy < ShotCost(0f)) Audio?.Play(LanternAudio.Toggle, 0.5f);

                // E 情境互動。
                var aimed = FindAimedOf(Interactables(), InteractTypes, GuidanceAssist ? AssistCone : 7f, Reach, ReachNow);
                // 試玩回饋（2026-12-08）：準心稍微滑開一點還算對著剛剛那個東西（不用很精準地停在上面）。
                if (GuidanceAssist && aimed == null && lastAimed != null && StillAimable(lastAimed)) aimed = lastAimed;
                lastAimed = aimed;
                Near = GuidanceAssist && aimed == null ? FindNear() : null;
                Aimed = aimed;
                active = StepInteract(dt, inp, eDown, aimed);
                // 做事的時候右手才伸出來：蓄力、抓著東西、復原中、對著東西按 E。
                if (Charge > 0f || Held != null || Restoring != null || (inp.Interact && aimed != null)) rig.PokeDevice(0.9f);
            }
            if (Restoring == null)
                foreach (var r in world.Restorables) if (r != null) r.Step(dt, false);
            // 推門（對抗）：對著它連續快按 E。已經在推的時候，準星稍微偏掉（門板一動、角度一變）也還算在推，
            // 只要人還站在門前、大致面向門（2026-12-08：舊版角度一偏提示就一直閃）。
            foreach (var s in world.Struggles)
            {
                if (s == null) continue;
                bool mine = !Suspended && Held == null && (ReferenceEquals(Aimed, s) || StillPushing(s));
                if (mine && Aimed == null) { Prompt = s.Prompt; StruggleProgress = s.Progress; }
                if (s.Step(dt, mine && inp.Interact, mine && eDown)) { StrugglesOpened++; Audio?.Play(LanternAudio.RestoreDone, 0.7f); }
                if (mine && eDown && !s.Done) rig.Shake(0.012f);
            }

            if (qDown) DeployShield();
            StepShields(dt);
            StepShots(dt);
            StepThrown(dt);
            foreach (var s in world.Spots) if (s != null && s.Check()) { Placed++; Burst(s.transform.position + Vector3.up * 0.4f, 40); Audio?.Play(LanternAudio.Placed, 0.9f); }
            foreach (var b in world.Blockers) if (b != null) b.Refresh();
            // 抓著對的東西時，該放的位置會發光；生活互動的動畫；掉出世界的東西回到原位。
            foreach (var s in world.Spots) if (s != null) { s.Highlight = Held != null && s.Expected == Held; s.UpdateHighlight(time); }
            foreach (var tg in world.Toggles) if (tg != null) tg.Step(dt, time);
            foreach (var t in world.Tetherables)
                if (t != null && t.transform.position.y < -3f)
                {
                    if (Held == t) DropHeld(false);
                    t.Body.velocity = Vector3.zero;
                    t.Body.angularVelocity = Vector3.zero;
                    t.Body.position = t.HomePosition + Vector3.up * 0.05f;
                    t.Body.rotation = t.HomeRotation;
                    t.transform.SetPositionAndRotation(t.Body.position, t.Body.rotation);
                }
            if (world.Target != null) world.Target.Step(dt, time);
            rig.SetDevice(Held != null ? 1 : Restoring != null ? 2 : 0, Held != null ? ThrowCharge : Charge, active);
            if (Audio != null)
            {
                LanternAudio.Loop(Audio.Charge, Charge > 0.01f || ThrowCharge > 0.01f, 0.8f + Mathf.Max(Charge, ThrowCharge) * 1.1f, 0.35f, dt);
                LanternAudio.Loop(Audio.Tether, Held != null, 1f + Mathf.Sin(time * 3f) * 0.03f, 0.3f, dt);
                LanternAudio.Loop(Audio.Restore, Restoring != null, 0.9f + (Restoring != null ? Restoring.Progress * 0.5f : 0f), 0.35f, dt);
            }
            if (Held == null && Restoring == null && string.IsNullOrEmpty(Prompt))
                Prompt = Energy < ShotCost(0f) ? "穩定器能量不足…" : "";
        }

        private bool StepInteract(float dt, LanternActionInput inp, bool eDown, Component aimed)
        {
            Prompt = "";
            // 持續復原：按住 E 期間只要大致對著同一件東西就繼續。
            LanternRestorable target = null;
            if (Restoring != null && inp.Interact && !Restoring.Done)
            {
                var d = Center(Restoring) - cam.transform.position;
                // 站得近時，東西在歸位途中會移動，所以角度放寬；距離量到表面。
                if (Vector3.Angle(cam.transform.forward, d) < 45f && SurfaceDistance(Restoring) < InteractReach + 1.5f) target = Restoring;
            }
            // 點一下就完成的（電箱拉桿）：按下去那一格開始，之後自己跑完，不用按著、也沒有光束。
            if (eDown && aimed is LanternRestorable tapR && tapR.TapToUse && !tapR.Done && CanReach(tapR)) { tapR.AutoRun = true; Audio?.Play(LanternAudio.Toggle, 0.6f); }
            if (target == null && inp.Interact) target = aimed as LanternRestorable;
            if (target != null && (target.TapToUse || !CanReach(target))) target = null;   // 點一下的另外處理；太高：搆不到
            Restoring = target;
            bool casting = target != null;
            if (casting)
            {
                foreach (var r in world.Restorables)
                {
                    if (r == null) continue;
                    if (r.Step(dt, r == target))
                    {
                        Restored++;
                        Burst(Center(r), 80);
                        Audio?.Play(LanternAudio.RestoreDone, 0.9f);
                        Restoring = null;
                    }
                }
                if (Restoring != null)
                {
                    DrawBeam(Center(Restoring), new Color(0.6f, 1f, 0.7f, 0.85f));
                    holdLight.transform.position = Center(Restoring);
                    holdLight.color = new Color(0.7f, 1f, 0.8f);
                    holdLight.intensity = 0.7f;
                    Prompt = "復原中… " + Mathf.RoundToInt(Restoring.Progress * 100f) + "%";
                    if (Random.value < 0.5f) Burst(Center(Restoring) + Random.insideUnitSphere * 0.4f, 2);
                    return true;
                }
            }
            beam.enabled = false;
            holdLight.intensity = 0f;

            var tether = aimed as LanternTetherable;
            var rest = aimed as LanternRestorable;
            var toggle = aimed as LanternToggle;
            var insp = aimed as LanternInspectable;
            var sw = aimed as LanternSwitch;
            var st = aimed as LanternStruggle;
            var us = aimed as LanternUsable;
            var pk = aimed as LanternPickup;
            if (toggle != null && !CanReachY(toggle.ReachY)) Prompt = TooHighPrompt;
            else if (insp != null && !CanReachY(insp.ReachY)) Prompt = TooHighPrompt;
            else if (pk != null)
            {
                if (GrabBlocked != null && GrabBlocked()) Prompt = "（手上抱著東西）";
                else if (!CanReachY(pk.AtHome ? pk.ReachY : float.NegativeInfinity)) Prompt = TooHighPrompt;   // 搆不到的高處只算原處；拿下來放在別處就不限
                else
                {
                    Prompt = "E 拿起" + pk.Label;
                    if (eDown) TakePickup(pk);
                }
            }
            else if (tether != null)
            {
                if (GrabBlocked != null && GrabBlocked()) Prompt = "（手上抱著東西）";
                else
                {
                    Prompt = (HandsOnly ? "E 用手拿起" : "E 抓起") + tether.Label;
                    if (eDown) Grab(tether);
                }
            }
            else if (rest != null) Prompt = !CanReach(rest) ? TooHighPrompt : rest.TapToUse ? (rest.AutoRun ? "" : "E " + rest.Label) : "按住 E " + (rest == world.FuseBox ? "推回" : "復原") + rest.Label;
            else if (toggle != null)
            {
                Prompt = toggle.Prompt;
                if (eDown)
                {
                    toggle.ToggleFrom(cam.transform.position);
                    Toggled++;
                    world.Events.Mark((toggle.IsOpen ? "opened:" : "closed:") + (string.IsNullOrEmpty(toggle.EventId) ? toggle.name : toggle.EventId));
                    Audio?.Play(LanternAudio.Toggle, 0.6f);
                }
            }
            else if (us != null)
            {
                Prompt = us.Prompt;
                if (eDown) us.Use();
            }
            else if (st != null)
            {
                Prompt = st.Prompt;
                StruggleProgress = st.Progress;
            }
            else if (sw != null)
            {
                Prompt = "E 打開" + sw.Label + "（也可以從遠處射擊開關）";
                if (eDown && sw.Hit()) { SwitchesHit++; Audio?.Play(LanternAudio.Toggle, 0.8f); }
            }
            else if (insp != null)
            {
                Prompt = "E 拿起來看：" + insp.Title;
                if (eDown) { insp.Opened++; OnInspect?.Invoke(insp); Audio?.Play(LanternAudio.Grab, 0.5f); }
            }
            return false;
        }

        // ---------------- 射擊 ----------------

        public void Fire(float charge)
        {
            charge = Mathf.Clamp01(charge);
            Energy = Mathf.Max(0f, Energy - ShotCost(charge));
            sinceShot = 0f;
            var origin = cam.transform.position;
            var dir = cam.transform.forward;
            Transform homing = null;
            var t = FindAimedOf(AimTargets(), TargetTypes, AssistAngle, 25f);
            if (t != null) { dir = (Center(t) - origin).normalized; homing = t.transform; }
            var muzzle = rig.Muzzle != null ? rig.Muzzle.position : origin;
            var go = ArenaArt.Prim(PrimitiveType.Sphere, world.Root, muzzle, Vector3.one * (0.07f + 0.08f * charge), shotMat, null, "StabilizerShot", false, false);
            var l = go.gameObject.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.85f, 0.6f);
            l.range = 2f + 2f * charge;
            l.intensity = 1.5f;
            l.shadows = LightShadows.None;
            shots.Add(new Shot { T = go, Origin = origin, Dir = dir, Offset = muzzle - origin, Speed = 16f + 8f * charge, Charge = charge, Life = 2.5f, Homing = homing });
            ShotsFired++;
            rig.Recoil();
            Audio?.Play(LanternAudio.Shot, 0.8f);
        }

        private void StepShots(float dt)
        {
            for (int i = shots.Count - 1; i >= 0; i--)
            {
                var s = shots[i];
                s.Life -= dt;
                if (s.Homing != null && s.Homing.gameObject.activeInHierarchy)
                {
                    var p0 = s.Origin + s.Dir * s.Dist;
                    var hc = s.Homing.GetComponentInChildren<Collider>();
                    var want = ((hc != null ? hc.bounds.center : s.Homing.position + Vector3.up * 1.0f) - p0).normalized;
                    s.Dir = Vector3.RotateTowards(s.Dir, want, Mathf.Deg2Rad * 60f * dt, 0f);
                    s.Origin = p0 - s.Dir * s.Dist;
                }
                float step = s.Speed * dt;
                var from = s.Origin + s.Dir * s.Dist;
                RaycastHit hit;
                if (Physics.SphereCast(from, 0.05f, s.Dir, out hit, step, mask, QueryTriggerInteraction.Ignore))
                {
                    Impact(hit.point + hit.normal * 0.05f, hit.collider, s.Charge);
                    ArenaArt.Kill(s.T.gameObject);
                    shots.RemoveAt(i);
                    continue;
                }
                s.Dist += step;
                // 畫面上：從裝置出發，很快匯到準心那條線上。
                s.T.position = s.Origin + s.Dir * s.Dist + s.Offset * Mathf.Exp(-s.Dist * 4f);
                if (s.Life <= 0f) { ArenaArt.Kill(s.T.gameObject); shots.RemoveAt(i); }
            }
        }

        private void Impact(Vector3 p, Collider c, float charge)
        {
            Impacts++;
            LastImpact = p;
            LanternReveal.AddBubble(p, 0.7f + 0.7f * charge, 3f + 2f * charge);
            Burst(p, Mathf.RoundToInt(20 + 40 * charge));
            Audio?.Play(LanternAudio.Impact, 0.7f);
            if (c == null) return;
            var target = c.GetComponentInParent<LanternTarget>();
            if (target != null) { target.Hit(charge); TargetHits++; }
            var enemy = c.GetComponentInParent<LanternEnemy>();
            if (enemy != null && enemy.Alive) { enemy.Hit(charge, false); EnemyHits++; }
            var boss = c.GetComponentInParent<LanternBoss>();
            if (boss != null && boss.Alive) { boss.Hit(charge, false); EnemyHits++; }
            var phrase = c.GetComponentInParent<LanternPhrase>();
            if (phrase != null) phrase.Shatter();
            var sw = c.GetComponentInParent<LanternSwitch>();
            if (sw != null && sw.Hit()) { SwitchesHit++; Burst(p, 60); Audio?.Play(LanternAudio.Toggle, 0.9f); }
        }

        private void Burst(Vector3 p, int count)
        {
            var ep = new ParticleSystem.EmitParams { position = p, applyShapeToPosition = true };
            burst.Emit(ep, count);
        }

        // ---------------- 牽引 ----------------

        private bool StepHeld(float dt, LanternActionInput inp, bool pUp, bool eDown)
        {
            if (eDown) { DropHeld(false); return false; }
            if (inp.Primary) ThrowCharge = Mathf.Min(1f, ThrowCharge + dt / ChargeSeconds);
            if (pUp) { Throw(ThrowCharge); ThrowCharge = 0f; return false; }
            var rb = Held.Body;
            bool hands = HandsOnly;
            // 用手抱著：貼近身體、低一點、不晃；用提燈牽引：在前面浮著、輕輕晃。
            var flat = cam.transform.forward; flat.y = 0f; flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : cam.transform.forward;
            var target = hands
                ? cam.transform.position + flat * 0.7f + Vector3.down * 0.45f
                : cam.transform.position + cam.transform.forward * holdDistance + Vector3.down * 0.2f + Vector3.up * Mathf.Sin(time * 2.2f) * 0.03f;
            target.y = Mathf.Max(target.y, cam.transform.position.y - (hands ? 0.6f : 0.55f));
            HoldPoint = target;
            var desired = Vector3.ClampMagnitude((target - rb.position) * 9f, 9f);
            rb.velocity = Vector3.Lerp(rb.velocity, desired, 1f - Mathf.Exp(-10f * dt));
            rb.angularVelocity *= Mathf.Exp(-4f * dt);
            var upright = Quaternion.Euler(0f, rb.rotation.eulerAngles.y, 0f);
            rb.MoveRotation(Quaternion.Slerp(rb.rotation, upright, 1f - Mathf.Exp(-3f * dt)));
            if (Vector3.Distance(rb.position, target) > 3.5f) { DropHeld(false); return false; }
            if (hands) { beam.enabled = false; holdLight.intensity = 0f; }
            else
            {
                DrawBeam(Center(Held), new Color(0.5f, 0.85f, 1f, 0.85f));
                holdLight.transform.position = Center(Held);
                holdLight.color = new Color(0.6f, 0.9f, 1f);
                holdLight.intensity = 0.6f;
            }
            Prompt = hands ? "用手抱著（提燈放在別處）｜E 放下" : ThrowCharge > 0f ? "蓄力中… 放開左鍵丟出" : "左鍵 丟出（按住蓄力）｜E 放下";
            foreach (var s in world.Spots) if (s != null && !s.Solved && s.Expected == Held && !string.IsNullOrEmpty(s.Hint)) Prompt += "｜好像該放回" + s.Hint + "（會發光）";
            return true;
        }

        // ---------------- 一隻手拿的小東西（LanternPickup） ----------------

        /// <summary>手上拿著的小東西（null＝沒有）。</summary>
        public LanternPickup Carrying { get; private set; }
        /// <summary>玩家親手把東西放回原處時（傳送、重新開始的自動歸位不算）：廚房杯子的記憶事件用。</summary>
        public System.Action<LanternPickup> OnPutBack;

        public void TakePickup(LanternPickup p)
        {
            if (p == null || Carrying != null) return;
            p.PickUp(rig != null && rig.ItemAnchor != null ? rig.ItemAnchor : cam.transform, LanternRig.ViewLayer);
            Carrying = p;
            if (rig != null) rig.HoldingItem = true;
            world.Events.Mark("taken:" + p.Id);
            Audio?.Play(LanternAudio.Grab, 0.5f);
            var insp = p.InspectOnPickup ? p.GetComponent<LanternInspectable>() : null;
            if (insp != null) { insp.Opened++; OnInspect?.Invoke(insp); }
        }

        /// <summary>放回原處（傳送、重新開始時也用這個）。</summary>
        public void ReturnCarried()
        {
            if (Carrying == null) { Carrying = null; return; }
            var p = Carrying;
            Carrying = null;
            if (rig != null) rig.HoldingItem = false;
            p.ReturnHome();
            world.Events.Mark("returned:" + p.Id);
        }

        /// <summary>把手上的東西放在指定的點（放置點用：例如擺在餐桌的座位上）。</summary>
        public void PlaceCarried(Vector3 surface, float yaw)
        {
            var p = Carrying;
            if (p == null) return;
            Carrying = null;
            if (rig != null) rig.HoldingItem = false;
            p.PutDown(surface, yaw);
            world.Events.Mark("putdown:" + p.Id);
            Audio?.Play(LanternAudio.Placed, 0.5f);
        }

        /// <summary>手上的東西用掉了（鑰匙插進鎖裡）：收起來，不能再拿。</summary>
        public void ConsumeCarried()
        {
            var p = Carrying;
            if (p == null) return;
            Carrying = null;
            if (rig != null) rig.HoldingItem = false;
            p.ReturnHome();
            p.gameObject.SetActive(false);
            world.Events.Mark("used:" + p.Id);
        }

        /// <summary>暫停互動時手上的東西照樣看得到（例如踮腳把杯子放上架子的那幾秒）。</summary>
        public bool ShowCarriedWhileSuspended;

        private void StepCarrying(bool eDown)
        {
            var p = Carrying;
            var eye = cam.transform.position;
            var fwd = cam.transform.forward;
            // 準心對著放置點（座位、架子上的位置、鑰匙孔）而且這樣東西適用：交給放置點處理。
            LanternPlaceSlot slot = null; string slotPrompt = null; float bestOff = float.MaxValue;
            foreach (var s in world.Slots)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                var to = s.transform.position - eye;
                float along = Vector3.Dot(to, fwd);
                if (along < 0.1f || along > InteractReach + 0.4f) continue;
                float off = Vector3.Cross(fwd, to).magnitude;
                if (off > s.Radius + along * 0.04f || off >= bestOff) continue;
                var pr = s.PromptFor(p);
                if (string.IsNullOrEmpty(pr)) continue;
                bestOff = off; slot = s; slotPrompt = pr;
            }
            if (slot != null)
            {
                Prompt = slotPrompt;
                if (eDown) slot.Place(p);
                return;
            }
            // 準心對著原處：放回去（容器要開著、手要搆得到）。
            if (p.HomeKnown && (p.Inside == null || p.Inside.IsOpen) && CanReachY(p.ReachY))
            {
                var to = p.HomeCenter - eye;
                float along = Vector3.Dot(to, fwd);
                float off = Vector3.Cross(fwd, to).magnitude;
                if (along > 0.1f && along < InteractReach + 0.4f && off < 0.25f + along * 0.08f)
                {
                    Prompt = "E 把" + p.Label + "放回原處";
                    if (eDown) { ReturnCarried(); Audio?.Play(LanternAudio.Placed, 0.5f); OnPutBack?.Invoke(p); }
                    return;
                }
            }
            RaycastHit hit;
            if (CastSkipSelf(eye, fwd, 0f, InteractReach + 0.3f, out hit) && hit.normal.y > 0.65f)
            {
                if (p.Fits(hit.point, mask, hit.collider))
                {
                    Prompt = "E 放下" + p.Label;
                    if (eDown)
                    {
                        Carrying = null;
                        if (rig != null) rig.HoldingItem = false;
                        p.PutDown(hit.point, Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg);
                        world.Events.Mark("putdown:" + p.Id);
                        Audio?.Play(LanternAudio.Drop, 0.4f);
                    }
                }
                else Prompt = "（這裡放不下" + p.Label + "）";
            }
            else Prompt = "（拿著" + p.Label + "：對著平的地方按 E 放下，或放回原處）";
        }

        public void Grab(LanternTetherable t)
        {
            Audio?.Play(LanternAudio.Grab, 0.6f);
            Held = t;
            t.Held = true;
            t.Body.useGravity = false;
            Charge = 0f;
            holdDistance = t.HoldDistance > 0f ? t.HoldDistance : Mathf.Clamp(Vector3.Distance(cam.transform.position, Center(t)), 1.5f, 2.6f);
        }

        public void DropHeld(bool keepVelocity)
        {
            if (Held == null) return;
            if (!keepVelocity) Audio?.Play(LanternAudio.Drop, 0.6f);
            Held.Held = false;
            Held.Body.useGravity = true;
            if (!keepVelocity) Held.Body.velocity *= 0.3f;
            Held = null;
            beam.enabled = false;
            holdLight.intensity = 0f;
        }

        private void Throw(float charge)
        {
            if (Held == null) return;
            var t = Held;
            var dir = cam.transform.forward;
            var target = FindAimedOf(AimTargets(), TargetTypes, 12f, 20f);
            if (target != null) dir = (Center(target) - Center(t)).normalized;
            DropHeld(true);
            t.Body.velocity = dir * (6f + 9f * charge) + Vector3.up * 0.8f;
            t.ThrownTimer = 1.6f;
            rig.Recoil();
            Audio?.Play(LanternAudio.Throw, 0.8f);
        }

        private void StepThrown(float dt)
        {
            foreach (var t in world.Tetherables)
            {
                if (t == null || t.ThrownTimer <= 0f) continue;
                t.ThrownTimer -= dt;
                if (t.Body.velocity.magnitude <= 2f) continue;
                var p = Center(t);
                foreach (var c in AimTargets())
                {
                    var col = c.GetComponent<Collider>();
                    if (col == null || Vector3.Distance(col.ClosestPoint(p), p) > 0.5f) continue;
                    var lt = c as LanternTarget;
                    var le = c as LanternEnemy;
                    var lb = c as LanternBoss;
                    if (lt != null) { lt.Hit(0.7f); TargetHits++; }
                    else if (le != null && le.Alive) { le.Hit(0.7f, true); EnemyHits++; }
                    else if (lb != null && lb.Alive) { lb.Hit(0.7f, true); EnemyHits++; }
                    else continue;
                    t.ThrownTimer = 0f;
                    LanternReveal.AddBubble(p, 1f, 3f);
                    Burst(p, 40);
                    Audio?.Play(LanternAudio.Impact, 0.8f);
                    break;
                }
            }
        }

        // ---------------- 擬態錨定 ----------------

        public bool DeployShield()
        {
            if (ShieldChargesLeft <= 0) { Audio?.Play(LanternAudio.Toggle, 0.5f); return false; }
            var at = cam.transform.position + cam.transform.forward * 3f;
            RaycastHit hit;
            if (Physics.Raycast(AimRay, out hit, 6f, mask, QueryTriggerInteraction.Ignore)) at = hit.point;
            if (Physics.Raycast(at + Vector3.up * 0.5f, Vector3.down, out hit, 6f, mask, QueryTriggerInteraction.Ignore)) at = hit.point;
            ShieldChargesLeft--;
            if (ShieldRechargeTimer <= 0f) ShieldRechargeTimer = ShieldRecharge;
            var v = ArenaArt.Prim(PrimitiveType.Sphere, world.Root, at, Vector3.one * ShieldRadius * 2f, shieldMat, null, "MimicAnchor", false, false);
            Shields.Add(new Shield { Center = at, Radius = ShieldRadius, Life = ShieldSeconds, Visual = v });
            LanternReveal.AddBubble(at + Vector3.up * 0.8f, ShieldRadius + 0.3f, ShieldSeconds);
            Burst(at + Vector3.up * 0.5f, 60);
            Audio?.Play(LanternAudio.RestoreDone, 0.6f);
            return true;
        }

        /// <summary>這個點是否在某個擬態錨定的穩定場內。</summary>
        public bool InShield(Vector3 p)
        {
            foreach (var s in Shields) if (Vector3.Distance(new Vector3(p.x, s.Center.y, p.z), s.Center) < s.Radius && Mathf.Abs(p.y - s.Center.y) < 3f) return true;
            return false;
        }

        /// <summary>失序體貼著穩定場時會侵蝕它（縮短時間）。</summary>
        public void Erode(Vector3 p, float seconds)
        {
            foreach (var s in Shields)
                if (Vector3.Distance(new Vector3(p.x, s.Center.y, p.z), s.Center) < s.Radius + 0.6f) s.Life -= seconds;
        }

        private void StepShields(float dt)
        {
            if (ShieldChargesLeft < ShieldCharges)
            {
                ShieldRechargeTimer -= dt;
                if (ShieldRechargeTimer <= 0f)
                {
                    ShieldChargesLeft++;
                    ShieldRechargeTimer = ShieldChargesLeft < ShieldCharges ? ShieldRecharge : 0f;
                }
            }
            for (int i = Shields.Count - 1; i >= 0; i--)
            {
                var s = Shields[i];
                s.Life -= dt;
                if (s.Visual != null)
                {
                    float k = Mathf.Clamp01(s.Life / 0.6f) * Mathf.Clamp01((ShieldSeconds - s.Life) / 0.3f + 0.2f);
                    s.Visual.localScale = Vector3.one * s.Radius * 2f * Mathf.Max(0.05f, k) * (1f + Mathf.Sin(time * 3f) * 0.01f);
                }
                if (s.Life <= 0f)
                {
                    if (s.Visual != null) ArenaArt.Kill(s.Visual.gameObject);
                    Shields.RemoveAt(i);
                }
            }
        }

        // ---------------- 光線 ----------------

        private void DrawBeam(Vector3 to, Color c)
        {
            var from = rig.BeamOrigin;
            beam.enabled = true;
            beam.startColor = c;
            beam.endColor = new Color(c.r, c.g, c.b, c.a * 0.6f);
            var mid = (from + to) * 0.5f + Vector3.down * (0.12f + Mathf.Sin(time * 3f) * 0.03f);
            int n = beam.positionCount;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)(n - 1);
                var p = (1 - k) * (1 - k) * from + 2 * (1 - k) * k * mid + k * k * to;
                p += cam.transform.right * Mathf.Sin(k * 9f + time * 7f) * 0.012f * Mathf.Sin(k * Mathf.PI);
                beam.SetPosition(i, p);
            }
        }
    }
}
