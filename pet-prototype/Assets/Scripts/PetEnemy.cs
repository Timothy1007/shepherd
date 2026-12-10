using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    public enum EnemyKind { Charger, Spitter, Grazer }
    public enum EnemyState { Spawning, Idle, Alert, Chase, Windup, Charge, Recover, Return, Stunned, Dead }

    /// <summary>一個聚落：中心、地盤範圍、成員。打到其中一隻、或你走進地盤，整個聚落一起來。</summary>
    public sealed class PetCamp
    {
        public string Name;
        public Vector3 Center;
        public float Radius;
        public readonly List<PetEnemy> Members = new List<PetEnemy>();
        public bool Contains(Vector3 p) => PetPhys.FlatDist(p, Center) < Radius;
        public int AliveCount { get { int n = 0; foreach (var m in Members) if (m.Alive) n++; return n; } }
    }

    /// <summary>
    /// 三種怪：
    /// 衝撞怪：靠近後蓄力（頭上出現紅色「！」）→ 直線衝刺。撞牆會大暈（破綻 3 秒）；衝空也會小暈。閃避中衝過你不會受傷。
    /// 遠程怪：保持距離吐口水，你靠近牠就退；寵物咬牠時牠改吐寵物。
    /// 草食獸（野生）：平常閒晃、你靠近就逃；被打才生氣，追著你頂幾下，一陣子後消氣。
    /// 暈眩＝「破綻」：寵物在破綻中咬的傷害加倍。
    ///
    /// 地盤（大地圖）：聚落的怪平常在家附近晃（Idle）；你走進地盤 → 「？」（Alert）→ 整個聚落開打（Aggro）；
    /// 你跑出地盤夠遠 → 放棄、走回家、回血（Return）。小房間（測試場）出生的怪一律直接開打。
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PetEnemy : MonoBehaviour
    {
        public const float ChargerHp = 60f, SpitterHp = 35f, GrazerHp = 30f;
        public const float ChargerWalk = 2.4f, ChargeTrigger = 8f, WindupTime = 0.75f, ChargeSpeed = 15f, ChargeMaxTime = 0.9f;
        public const float ChargeDamage = 22f, ChargePetDamage = 12f, WallStun = 3f, MissStun = 1.4f, ChargeCooldown = 1.4f;
        public const float SpitterWalk = 2.6f, SpitInterval = 2.3f, SpitWindup = 0.45f, SpitSpeed = 9f, SpitDamage = 10f, SpitPetDamage = 8f;
        public const float GrazerWalk = 1.5f, GrazerFlee = 4.5f, GrazerFleeRange = 4.5f, GrazerAngryTime = 8f, GrazerButt = 8f, GrazerChase = 4f;
        public const float SpawnTime = 0.7f, DeathTime = 0.45f;
        public const float AlertTime = 0.6f, LeashExtra = 8f, LeashDelay = 1.5f, ReturnSpeed = 3.5f, ReturnRegen = 20f, IdleWander = 3f;

        public EnemyKind Kind { get; private set; }
        public EnemyState State { get; private set; }
        public PetHealth Health { get; private set; }
        public PetGame Game { get; private set; }
        public CharacterController Controller { get; private set; }
        public Transform Body { get; private set; }

        /// <summary>變成偏冷的灰（異域裡的失序體沒有顏色）；被打閃白照常。</summary>
        public void MakeColorless()
        {
            var root = Body != null ? Body.gameObject : gameObject;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    var c = PetRoom.GetColor(m);
                    float l = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
                    PetRoom.SetColor(m, new Color(l * 0.85f + 0.1f, l * 0.87f + 0.1f, l * 0.95f + 0.14f, c.a));
                }
            flash = new PetFlash(root);
        }

        /// <summary>家（閒晃中心）、所屬聚落（沒有＝野生或小房間）、地盤半徑。</summary>
        public Vector3 Home { get; private set; }
        public PetCamp Camp { get; private set; }
        public float Territory { get; private set; } = 9999f;
        /// <summary>正在打你（聚落被惹到、草食獸生氣）。</summary>
        public bool Aggro { get; private set; }

        public bool Stunned => State == EnemyState.Stunned;
        /// <summary>正在打你（提燈自動攻擊只鎖定這種；還沒發現你、在家閒晃、溫和的草食怪都不算）。</summary>
        public bool Hostile => Active && (Aggro || (Kind != EnemyKind.Grazer && State != EnemyState.Idle && State != EnemyState.Return && State != EnemyState.Alert));
        public bool Alive => State != EnemyState.Dead;
        /// <summary>可以被打、會攻擊（出生動畫結束、還沒死）。</summary>
        public bool Active => Alive && State != EnemyState.Spawning;
        public bool Gone => State == EnemyState.Dead && stateT > DeathTime;
        public float StunLeft { get; private set; }
        public int StunCount { get; private set; }
        public int WallHits { get; private set; }

        private Transform[] stars;
        private PetFlash flash;
        private Vector3 chargeDir, knock, wanderTarget;
        private float stateT, cooldown, shootTimer, vy, strafeTimer, strafeSign = 1f, time, leashT, wanderT, angryT;
        private bool hitPetThisCharge;
        private Transform spitTarget;

        public static PetEnemy Create(PetGame game, EnemyKind kind, Vector3 pos, bool instant)
        {
            var go = new GameObject(kind.ToString());
            go.transform.SetParent(game.transform, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            var cc = go.AddComponent<CharacterController>();
            var e = go.AddComponent<PetEnemy>();
            e.Game = game; e.Kind = kind; e.Controller = cc; e.Home = pos; e.wanderTarget = pos;
            cc.stepOffset = 0.3f; cc.skinWidth = 0.04f; cc.slopeLimit = 45f;
            var body = new GameObject("Body").transform;
            body.SetParent(go.transform, false);
            e.Body = body;
            if (kind == EnemyKind.Charger)
            {
                cc.radius = 0.6f; cc.height = 1.3f; cc.center = new Vector3(0f, 0.65f, 0f);
                e.Health = new PetHealth(ChargerHp);
                var m = PetRoom.Mat("Charger", new Color(0.78f, 0.27f, 0.22f));
                var horn = PetRoom.Mat("Horn", new Color(0.95f, 0.9f, 0.8f));
                var eye = PetRoom.Mat("ChargerEye", new Color(1f, 0.85f, 0.2f));
                PetRoom.Part(body, PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(1.1f, 0.85f, 1.3f), m);
                PetRoom.Part(body, PrimitiveType.Cube, new Vector3(0f, 0.8f, 0.75f), new Vector3(0.75f, 0.6f, 0.45f), m);
                PetRoom.Part(body, PrimitiveType.Cube, new Vector3(-0.34f, 1.2f, 0.85f), new Vector3(0.14f, 0.14f, 0.5f), horn, new Vector3(-30f, -20f, 0f));
                PetRoom.Part(body, PrimitiveType.Cube, new Vector3(0.34f, 1.2f, 0.85f), new Vector3(0.14f, 0.14f, 0.5f), horn, new Vector3(-30f, 20f, 0f));
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(-0.2f, 0.92f, 0.98f), Vector3.one * 0.14f, eye);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0.2f, 0.92f, 0.98f), Vector3.one * 0.14f, eye);
            }
            else if (kind == EnemyKind.Spitter)
            {
                cc.radius = 0.45f; cc.height = 1.6f; cc.center = new Vector3(0f, 0.8f, 0f);
                e.Health = new PetHealth(SpitterHp);
                var m = PetRoom.Mat("Spitter", new Color(0.52f, 0.33f, 0.72f));
                var mouth = PetRoom.Mat("SpitterMouth", new Color(0.15f, 0.08f, 0.15f));
                var eye = PetRoom.Mat("SpitterEye", new Color(0.7f, 1f, 0.35f));
                PetRoom.Part(body, PrimitiveType.Cylinder, new Vector3(0f, 0.75f, 0f), new Vector3(0.85f, 0.75f, 0.85f), m);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0f, 1.5f, 0f), Vector3.one * 0.88f, m);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0f, 1.05f, 0.4f), new Vector3(0.42f, 0.3f, 0.2f), mouth);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0f, 1.6f, 0.38f), Vector3.one * 0.26f, eye);
            }
            else
            {
                cc.radius = 0.5f; cc.height = 1.0f; cc.center = new Vector3(0f, 0.5f, 0f);
                e.Health = new PetHealth(GrazerHp);
                var m = PetRoom.Mat("Grazer", new Color(0.55f, 0.68f, 0.35f));
                var dark = PetRoom.Mat("GrazerDark", new Color(0.35f, 0.3f, 0.22f));
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0f, 0.55f, 0f), new Vector3(0.95f, 0.7f, 1.25f), m);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0f, 0.75f, 0.62f), new Vector3(0.5f, 0.45f, 0.5f), m);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(-0.12f, 0.85f, 0.85f), Vector3.one * 0.09f, dark);
                PetRoom.Part(body, PrimitiveType.Sphere, new Vector3(0.12f, 0.85f, 0.85f), Vector3.one * 0.09f, dark);
                foreach (var lx in new[] { -0.3f, 0.3f })
                    foreach (var lz in new[] { -0.4f, 0.35f })
                        PetRoom.Part(body, PrimitiveType.Cylinder, new Vector3(lx, 0.15f, lz), new Vector3(0.18f, 0.15f, 0.18f), dark);
            }
            // 暈眩時頭上轉的星星。
            var starMat = PetRoom.Mat("Star", new Color(1f, 0.92f, 0.25f));
            e.stars = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var s = PetRoom.Part(go.transform, PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.2f, starMat).transform;
                s.gameObject.SetActive(false);
                e.stars[i] = s;
            }
            e.flash = new PetFlash(body.gameObject);
            e.shootTimer = 1.6f;
            // 小房間：直接開打。大地圖：用 SetCamp / SetWild 改成閒晃。
            e.Aggro = kind != EnemyKind.Grazer;
            e.State = instant ? (e.Aggro ? EnemyState.Chase : EnemyState.Idle) : EnemyState.Spawning;
            if (!instant) body.localScale = Vector3.one * 0.01f;
            Physics.IgnoreCollision(cc, game.Player.Controller, true);   // 怪不擋玩家（傷害用距離判斷）
            return e;
        }

        /// <summary>變成聚落的一員：平常閒晃，有人進地盤才打。</summary>
        public void SetCamp(PetCamp camp)
        {
            Camp = camp;
            camp.Members.Add(this);
            Territory = camp.Radius;
            Aggro = false;
            if (State == EnemyState.Chase) Set(EnemyState.Idle);
        }

        /// <summary>野生（草食獸）：在家附近大範圍閒晃。</summary>
        public void SetWild(float roam)
        {
            Territory = roam;
            Aggro = false;
            if (State == EnemyState.Chase) Set(EnemyState.Idle);
        }

        private void Set(EnemyState s) { State = s; stateT = 0f; }

        /// <summary>被惹到：開打（聚落的話整群一起）。</summary>
        public void Provoke(bool alertCamp = true)
        {
            if (!Active) return;
            if (Kind == EnemyKind.Grazer)
            {
                if (!Aggro) Game.Popup("生氣了！", transform.position + Vector3.up * 1.6f, new Color(1f, 0.5f, 0.3f));
                Aggro = true;
                angryT = GrazerAngryTime;
                if (State == EnemyState.Idle || State == EnemyState.Return) Set(EnemyState.Chase);
                return;
            }
            leashT = 0f;
            if (!Aggro)
            {
                Aggro = true;
                if (State == EnemyState.Idle || State == EnemyState.Return || State == EnemyState.Alert) Set(EnemyState.Chase);
            }
            if (alertCamp) AlertCamp();
        }

        private void AlertCamp()
        {
            if (Camp == null) return;
            foreach (var m in Camp.Members)
                if (m != this && m.Active && !m.Aggro) m.StartAlert();
        }

        private void StartAlert()
        {
            if (!Active || Aggro || State == EnemyState.Alert || State == EnemyState.Stunned) return;
            Set(EnemyState.Alert);
        }

        /// <summary>暈眩＝破綻。</summary>
        public void Stun(float seconds)
        {
            if (!Active) return;
            if (State != EnemyState.Stunned) StunCount++;
            Set(EnemyState.Stunned);
            StunLeft = Mathf.Max(StunLeft, seconds);
        }

        public const int StaggerHits = 3;
        public const float StaggerWindow = 2f, StaggerStun = 1.5f;
        public int StaggerCount { get; private set; }
        private float staggerTimer;

        /// <summary>
        /// 被玩家的普通攻擊打到：傷害很低，但連打 3 下（2 秒內）會暈＝破綻；
        /// 遠程怪正在準備吐口水時被打會被打斷。
        /// </summary>
        public void Stagger()
        {
            if (!Active) return;
            if (Kind == EnemyKind.Spitter && State == EnemyState.Windup)
            {
                Set(EnemyState.Chase);
                shootTimer = 1.2f;
                Game.Popup("打斷！", transform.position + Vector3.up * 2.3f, new Color(0.8f, 0.95f, 1f));
            }
            if (State == EnemyState.Stunned) return;
            StaggerCount++;
            staggerTimer = StaggerWindow;
            if (StaggerCount >= StaggerHits)
            {
                StaggerCount = 0;
                Stun(StaggerStun);
                Game.Popup("打暈了！破綻", transform.position + Vector3.up * 2.2f, new Color(1f, 0.9f, 0.3f));
            }
        }

        public bool Hurt(float damage, Vector3 from)
        {
            if (!Active) return false;
            Health.Damage(damage);
            var k = transform.position - from; k.y = 0f;
            if (State != EnemyState.Charge && k.sqrMagnitude > 1e-4f) knock = k.normalized * 3f;
            if (Health.Dead)
            {
                Set(EnemyState.Dead);
                Controller.enabled = false;
                foreach (var s in stars) s.gameObject.SetActive(false);
                Game.OnEnemyKilled(this);
                return true;
            }
            Provoke();
            return true;
        }

        public void Step(float dt)
        {
            time += dt;
            stateT += dt;
            cooldown -= dt;
            Health.Tick(dt);
            staggerTimer -= dt;
            if (staggerTimer <= 0f) StaggerCount = 0;
            if (State == EnemyState.Dead)
            {
                float k = Mathf.Clamp01(1f - stateT / DeathTime);
                Body.localScale = new Vector3(1f + (1f - k) * 0.5f, k, 1f + (1f - k) * 0.5f);
                flash.Apply(Color.white, 0.6f);
                return;
            }
            if (State == EnemyState.Spawning)
            {
                float k = Mathf.SmoothStep(0f, 1f, stateT / SpawnTime);
                Body.localScale = Vector3.one * Mathf.Max(0.01f, k);
                if (stateT >= SpawnTime) { Body.localScale = Vector3.one; Set(Aggro ? EnemyState.Chase : EnemyState.Idle); }
                return;
            }

            var move = Vector3.zero;
            if (State == EnemyState.Stunned)
            {
                StunLeft -= dt;
                if (StunLeft <= 0f) { StunLeft = 0f; Set(Aggro ? EnemyState.Chase : EnemyState.Idle); cooldown = 0.8f; }
            }
            else if (State == EnemyState.Idle || State == EnemyState.Alert || State == EnemyState.Return) move = StepPassive(dt);
            else if (Kind == EnemyKind.Grazer) move = StepGrazerAngry(dt);
            else
            {
                if (CheckLeash(dt)) move = Vector3.zero;
                else if (Kind == EnemyKind.Charger) move = StepCharger(dt);
                else move = StepSpitter(dt);
            }

            vy = Controller.isGrounded ? -2f : vy - 25f * dt;
            var flags = Controller.Move((move + knock + Vector3.up * vy) * dt);
            knock = Vector3.MoveTowards(knock, Vector3.zero, 12f * dt);
            if (State == EnemyState.Charge && (flags & CollisionFlags.Sides) != 0)
            {
                WallHits++;
                Stun(WallStun);
                Game.Popup("撞牆！大破綻", transform.position + Vector3.up * 2.2f, new Color(1f, 0.9f, 0.3f), 1.2f);
            }
            else if ((flags & CollisionFlags.Sides) != 0)
            {
                strafeSign = -strafeSign;
                if (State == EnemyState.Idle) wanderT = 0f;   // 撞到東西換個方向晃
            }

            // 外觀。
            bool stunned = State == EnemyState.Stunned;
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].gameObject.SetActive(stunned);
                if (!stunned) continue;
                float a = time * 5f + i * Mathf.PI * 2f / 3f;
                float h = Kind == EnemyKind.Charger ? 1.6f : Kind == EnemyKind.Spitter ? 2.2f : 1.3f;
                stars[i].localPosition = new Vector3(Mathf.Cos(a) * 0.5f, h, Mathf.Sin(a) * 0.5f);
            }
            Body.localRotation = stunned ? Quaternion.Euler(0f, 0f, Mathf.Sin(time * 7f) * 14f) : Quaternion.identity;
            if (State == EnemyState.Windup)
            {
                float shake = Kind == EnemyKind.Charger ? Mathf.Sin(time * 60f) * 0.04f : 0f;
                Body.localPosition = new Vector3(shake, 0f, -0.15f * Mathf.Clamp01(stateT / WindupTime));
                float puff = Kind == EnemyKind.Spitter ? 1f + 0.2f * Mathf.Clamp01(stateT / SpitWindup) : 1f;
                Body.localScale = new Vector3(puff, 1f, puff);
            }
            else if (State == EnemyState.Alert)
            {
                Body.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(stateT * 14f)) * 0.15f, 0f);   // 嚇一跳
                Body.localScale = Vector3.one;
            }
            else { Body.localPosition = Vector3.zero; Body.localScale = Vector3.one; }
            if (Health.Flash > 0f) flash.Apply(Color.white, 0.85f);
            else if (State == EnemyState.Windup) flash.Apply(new Color(1f, 0.2f, 0.1f), 0.25f + 0.3f * Mathf.PingPong(time * 8f, 1f));
            else if (stunned) flash.Apply(new Color(1f, 0.95f, 0.5f), 0.3f);
            else if (Kind == EnemyKind.Grazer && Aggro) flash.Apply(new Color(1f, 0.35f, 0.2f), 0.3f);
            else flash.Apply(Color.white, 0f);
        }

        // ───────── 地盤：閒晃、警戒、回家 ─────────
        private Vector3 StepPassive(float dt)
        {
            var player = Game.Player;
            var pp = player.transform.position;
            switch (State)
            {
                case EnemyState.Alert:
                    Face(PetPhys.Flat(pp - transform.position), dt, 10f);
                    if (stateT >= AlertTime) { Aggro = true; leashT = 0f; Set(EnemyState.Chase); }
                    return Vector3.zero;
                case EnemyState.Return:
                    Health.Heal(ReturnRegen * dt);
                    var toHome = PetPhys.Flat(Home - transform.position);
                    if (toHome.magnitude < 1f) { Set(EnemyState.Idle); return Vector3.zero; }
                    Face(toHome, dt, 6f);
                    // 回家途中你又進地盤：重新警戒。
                    if (Camp != null && !player.Dead && Camp.Contains(pp) && stateT > 1f) { StartAlert(); return Vector3.zero; }
                    return toHome.normalized * ReturnSpeed;
            }

            Health.Heal(ReturnRegen * 0.5f * dt);   // 在家休息：慢慢回血
            // Idle：看到入侵者？
            if (!player.Dead && Kind != EnemyKind.Grazer)
            {
                bool inTerritory = Camp != null ? Camp.Contains(pp) : PetPhys.FlatDist(pp, Home) < Territory;
                if (inTerritory || PetPhys.FlatDist(pp, transform.position) < 3.5f)
                {
                    Game.Popup("？", transform.position + Vector3.up * 2.2f, new Color(1f, 0.85f, 0.3f), 1.4f);
                    StartAlert();
                    AlertCamp();   // 叫醒同伴
                    return Vector3.zero;
                }
            }
            // 草食獸：你靠近就逃。
            if (Kind == EnemyKind.Grazer && !player.Dead)
            {
                var away = PetPhys.Flat(transform.position - pp);
                if (away.magnitude < GrazerFleeRange)
                {
                    Face(away, dt, 10f);
                    wanderT = 0f;
                    return away.normalized * GrazerFlee;
                }
            }
            // 在家附近慢慢晃。
            wanderT -= dt;
            float roam = Kind == EnemyKind.Grazer ? Mathf.Min(Territory, 8f) : IdleWander;
            if (wanderT <= 0f)
            {
                var r = Random.insideUnitCircle * roam;
                wanderTarget = Home + new Vector3(r.x, 0f, r.y);
                wanderT = Random.Range(2.5f, 5f);
            }
            var to = PetPhys.Flat(wanderTarget - transform.position);
            if (to.magnitude < 0.4f || wanderT > 4.2f) return Vector3.zero;   // 偶爾停下來
            Face(to, dt, 4f);
            return to.normalized * (Kind == EnemyKind.Grazer ? GrazerWalk : 1.2f);
        }

        /// <summary>你跑出地盤夠遠（或倒下）一陣子：放棄、回家。</summary>
        private bool CheckLeash(float dt)
        {
            if (Camp == null && Territory > 1000f) return false;   // 小房間：不會放棄
            var pp = Game.Player.transform.position;
            bool far = Game.Player.Dead || PetPhys.FlatDist(pp, Home) > Territory + LeashExtra;
            leashT = far ? leashT + dt : 0f;
            if (leashT < LeashDelay) return false;
            if (State == EnemyState.Windup || State == EnemyState.Charge) return false;
            Aggro = false;
            leashT = 0f;
            Set(EnemyState.Return);
            return true;
        }

        private Vector3 StepGrazerAngry(float dt)
        {
            var player = Game.Player;
            angryT -= dt;
            if (angryT <= 0f || player.Dead || PetPhys.FlatDist(player.transform.position, Home) > Territory + 12f)
            {
                Aggro = false;
                Set(EnemyState.Return);
                Game.Popup("消氣了", transform.position + Vector3.up * 1.5f, new Color(0.8f, 1f, 0.7f), 0.8f);
                return Vector3.zero;
            }
            var toP = PetPhys.Flat(player.transform.position - transform.position);
            Face(toP, dt, 8f);
            if (toP.magnitude < 1.3f)
            {
                if (cooldown <= 0f && player.TryHurt(GrazerButt, transform.position))
                {
                    cooldown = 1.3f;
                    Game.Popup("-" + GrazerButt.ToString("0"), player.transform.position + Vector3.up * 2.2f, new Color(1f, 0.35f, 0.3f));
                }
                return Vector3.zero;
            }
            return toP.normalized * GrazerChase;
        }

        private Vector3 StepCharger(float dt)
        {
            var player = Game.Player;
            var pet = Game.Pet;
            var toP = PetPhys.Flat(player.transform.position - transform.position);
            float d = toP.magnitude;
            switch (State)
            {
                case EnemyState.Chase:
                    if (player.Dead) return Vector3.zero;
                    Face(toP, dt, 6f);
                    if (d < ChargeTrigger && cooldown <= 0f && !PetPhys.LineBlocked(transform.position + Vector3.up, player.transform.position + Vector3.up))
                    {
                        Set(EnemyState.Windup);
                        return Vector3.zero;
                    }
                    return d > 1.6f ? toP.normalized * ChargerWalk : Vector3.zero;
                case EnemyState.Windup:
                    if (stateT < WindupTime - 0.2f) Face(toP, dt, 10f);   // 最後 0.2 秒鎖定方向：看準時機往旁邊閃
                    if (stateT >= WindupTime)
                    {
                        chargeDir = PetPhys.Flat(transform.forward).normalized;
                        hitPetThisCharge = false;
                        Set(EnemyState.Charge);
                    }
                    return Vector3.zero;
                case EnemyState.Charge:
                    if (!player.Dead && d < 1.25f && player.TryHurt(ChargeDamage, transform.position))
                    {
                        Game.Popup("-" + ChargeDamage.ToString("0"), player.transform.position + Vector3.up * 2.2f, new Color(1f, 0.35f, 0.3f));
                        Set(EnemyState.Recover);
                        return Vector3.zero;
                    }
                    if (!hitPetThisCharge && pet.Mode != PetMode.Downed && PetPhys.FlatDist(pet.transform.position, transform.position) < 1.1f)
                    {
                        hitPetThisCharge = true;
                        pet.Hurt(ChargePetDamage, transform.position, this);
                    }
                    if (stateT > ChargeMaxTime)
                    {
                        Stun(MissStun);
                        Game.Popup("衝空了！破綻", transform.position + Vector3.up * 2f, new Color(1f, 0.9f, 0.3f));
                        return Vector3.zero;
                    }
                    return chargeDir * ChargeSpeed;
                case EnemyState.Recover:
                    if (stateT > 0.8f) { Set(EnemyState.Chase); cooldown = ChargeCooldown; }
                    return Vector3.zero;
            }
            return Vector3.zero;
        }

        private Vector3 StepSpitter(float dt)
        {
            var player = Game.Player;
            var pet = Game.Pet;
            // 被寵物咬的時候改吐寵物。
            bool petOnMe = pet.Mode == PetMode.Attack && pet.Target == this && PetPhys.FlatDist(pet.transform.position, transform.position) < 3.5f;
            var target = petOnMe ? pet.transform : player.transform;
            if (!petOnMe && player.Dead) return Vector3.zero;
            var toT = PetPhys.Flat(target.position - transform.position);
            float d = toT.magnitude;
            var dir = d > 1e-3f ? toT / d : transform.forward;
            Face(toT, dt, 8f);
            switch (State)
            {
                case EnemyState.Chase:
                    shootTimer -= dt;
                    strafeTimer -= dt;
                    if (strafeTimer <= 0f) { strafeTimer = Random.Range(1.8f, 3f); strafeSign = Random.value < 0.5f ? -1f : 1f; }
                    if (shootTimer <= 0f && d < 14f && !PetPhys.LineBlocked(transform.position + Vector3.up * 1.1f, target.position + Vector3.up * 0.8f))
                    {
                        spitTarget = target;
                        Set(EnemyState.Windup);
                        return Vector3.zero;
                    }
                    var pd = PetPhys.FlatDist(player.transform.position, transform.position);
                    if (!petOnMe && pd < 5.5f) return -dir * SpitterWalk;                  // 你靠近就退
                    if (d > 10f) return dir * SpitterWalk;
                    return Vector3.Cross(Vector3.up, dir) * (strafeSign * 1.3f);         // 橫著走
                case EnemyState.Windup:
                    if (stateT >= SpitWindup)
                    {
                        var t = spitTarget != null ? spitTarget : target;
                        var aim = t.position + Vector3.up * (t == player.transform ? 1.0f : 0f);
                        Game.SpawnSpit(transform.position + Vector3.up * 1.05f + dir * 0.5f, aim, this);
                        shootTimer = SpitInterval;
                        Set(EnemyState.Chase);
                    }
                    return Vector3.zero;
            }
            return Vector3.zero;
        }

        private void Face(Vector3 dir, float dt, float rate)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 1f - Mathf.Exp(-rate * dt));
        }
    }

    /// <summary>遠程怪吐的口水（直線飛；閃避中會穿過去）。</summary>
    public sealed class PetSpit
    {
        public Transform T;
        public Vector3 Velocity;
        public float Age;
        public PetEnemy Owner;
    }
}
