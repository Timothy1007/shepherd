using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    public enum PetMode { Follow, Attack, Stay, Downed }

    /// <summary>
    /// 寵物「毛球」。
    /// 跟隨：飄在玩家斜後方；被擋住沿玩家走過的路繞；跟丟就噗一下出現在旁邊；閒著會晃、東張西望。
    /// 戰鬥：咬你用滑鼠鎖定的怪、被打會反擊；咬「破綻中」（暈眩）的怪傷害加倍；血量低就躲回玩家身邊回血。
    /// 指令：滑鼠點怪＝咬牠、點壓力板＝站上去、Q＝回來。血量歸零會倒下，玩家走過去按 E 才救得起來。
    /// </summary>
    public sealed class PetCompanion : MonoBehaviour
    {
        public const string Name = "毛球";
        public const float HoverHeight = 0.75f, BodyRadius = 0.32f;
        public const float SideOffset = 1.3f, BackOffset = 0.9f;
        public const float MaxSpeed = 9.5f, Accel = 22f;
        public const float TeleportDistance = 14f, StuckSeconds = 1.8f;
        public const float IdleWanderAfter = 2.5f;
        public const float StartMaxHp = 60f, BiteDamage = 6f, BiteRange = 1.25f, BiteCooldown = 0.7f;
        public const float LeashRange = 14f, AttackSpeed = 9f, RevengeTime = 3f;
        public const float LowHpRatio = 0.25f, RegenNearPlayer = 4f, RegenCalm = 8f, ReviveRatio = 0.5f, RecallTime = 2.5f;

        public PetGame Game;
        public PetPlayer Player;
        public Transform Body;
        public PetHealth Health { get; private set; } = new PetHealth(StartMaxHp);
        public PetMode Mode { get; private set; }
        public PetEnemy Target { get; private set; }
        public PetEnemy Commanded { get; private set; }
        public Vector3 StayPoint { get; private set; }
        public Vector3 Velocity => velocity;
        public int Teleports { get; private set; }
        public int Bites { get; private set; }
        public int StunBites { get; private set; }
        public int Downs { get; private set; }
        public float LastBiteDamage { get; private set; }
        /// <summary>血量低：不主動打，躲回玩家身邊回血。</summary>
        public bool Retreating => Mode != PetMode.Downed && Health.Ratio < LowHpRatio && Commanded == null;
        /// <summary>目前想去的位置（跟隨點或閒晃點）。</summary>
        public Vector3 Slot { get; private set; }
        /// <summary>這一幀正在沿著玩家的腳印追（直接飛會被擋住）。</summary>
        public bool Following { get; private set; }

        private Vector3 velocity;
        private float time, stuckTime, idleTime, bestDist = float.MaxValue, popT = 1f;
        private float side = 1f, recallTimer, biteCd, orbitSign = 1f;
        private Vector3 wanderOffset, flightOffset;
        private bool offsetReady;
        private const float SwitchMargin = .48f; // 穿過玩家中線後留一段距離才換邊。
        private const float OffsetResponse = 4.6f;
        private const float CruiseResponse = 6f;
        private float wanderTimer, blockedTime;
        private readonly List<Vector3> crumbs = new List<Vector3>();
        private PetFlash flash;

        // ───────── 指令 ─────────
        public void CommandAttack(PetEnemy e)
        {
            if (Mode == PetMode.Downed || e == null || !e.Alive) return;
            Commanded = e;
            recallTimer = 0f;
            if (Mode == PetMode.Stay) Mode = PetMode.Follow;
        }

        public void CommandStay(Vector3 point)
        {
            if (Mode == PetMode.Downed) return;
            Commanded = null;
            StayPoint = point;
            Mode = PetMode.Stay;
            stuckTime = 0f;
        }

        public void Recall()
        {
            if (Mode == PetMode.Downed) return;
            Commanded = null;
            recallTimer = RecallTime;
            Mode = PetMode.Follow;
        }

        public void Hurt(float damage, Vector3 from, PetEnemy attacker = null)
        {
            if (Mode == PetMode.Downed || damage <= 0f) return;
            Health.Damage(damage);
            if (attacker != null) { revenge = attacker; revengeTimer = RevengeTime; }
            var k = PetPhys.Flat(transform.position - from);
            if (k.sqrMagnitude > 1e-4f) velocity += k.normalized * 5f;
            Game?.Popup("-" + damage.ToString("0"), transform.position + Vector3.up * 0.9f, new Color(1f, 0.6f, 0.3f), 0.9f);
            if (Health.Dead)
            {
                Mode = PetMode.Downed;
                Target = null; Commanded = null;
                Downs++;
                Game?.Popup(Name + "倒下了！走過去按 E", transform.position + Vector3.up * 1.4f, new Color(1f, 0.5f, 0.4f), 1.2f);
            }
        }

        public void Revive()
        {
            if (Mode != PetMode.Downed) return;
            Health.Current = Health.Max * ReviveRatio;
            Mode = PetMode.Follow;
            popT = 0f;
            transform.position = new Vector3(transform.position.x, Player.transform.position.y + HoverHeight, transform.position.z);
        }

        /// <summary>血量上限提高（大物資箱）。</summary>
        public void GrowMaxHealth(float extra)
        {
            Health.Max += extra;
            Health.Current = Health.Max;
        }

        // ───────── 每幀 ─────────
        public void Step(float dt)
        {
            if (Player == null) return;
            time += dt;
            Health.Tick(dt);
            biteCd -= dt;
            recallTimer -= dt;
            revengeTimer -= dt;
            if (Commanded != null && !Commanded.Active) Commanded = null;

            if (Mode == PetMode.Downed) { StepDowned(dt); return; }

            bool calm = Game == null || !Game.AnyFighting;
            float distToPlayer = PetPhys.FlatDist(transform.position, Player.transform.position);
            if (calm) Health.Heal(RegenCalm * dt);
            else if (Retreating && distToPlayer < 3f) Health.Heal(RegenNearPlayer * dt);

            if (Mode == PetMode.Stay)
            {
                if (Commanded != null) Mode = PetMode.Follow;   // 在壓力板上被叫去打怪
                else { StepStay(dt); Animate(dt); return; }
            }

            Target = PickTarget();
            if (Target != null) { Mode = PetMode.Attack; StepAttack(dt); }
            else { Mode = PetMode.Follow; StepFollow(dt); }
            Animate(dt);
        }

        /// <summary>
        /// 初始的毛球不會自己衝去打怪（使用者 2026-12-09：初始不該這麼強）：
        /// 只咬你用滑鼠鎖定的目標；被打了會反擊打牠的那隻一下子。主動出擊之後靠「學習」解鎖。
        /// </summary>
        private PetEnemy PickTarget()
        {
            if (Game == null) return null;
            var pp = Player.transform.position;
            if (Commanded != null && PetPhys.FlatDist(Commanded.transform.position, pp) < LeashRange + 4f) return Commanded;
            if (recallTimer > 0f || Retreating || Player.Dead) return null;
            if (revenge != null && revenge.Active && revengeTimer > 0f && PetPhys.FlatDist(revenge.transform.position, pp) < LeashRange) return revenge;
            return null;
        }

        private PetEnemy revenge;
        private float revengeTimer;

        private void StepAttack(float dt)
        {
            var tp = Target.transform.position;
            var aim = new Vector3(tp.x, tp.y + HoverHeight + 0.15f, tp.z);
            var flatTo = PetPhys.Flat(aim - transform.position);
            float d = flatTo.magnitude;
            if (d <= BiteRange && biteCd <= 0f) Bite(tp);

            Vector3 desired;
            if (d > BiteRange * 0.85f)
            {
                var to = aim - transform.position;
                desired = to.normalized * Mathf.Min(AttackSpeed, d * 4f + 2f);
            }
            else
            {
                // 在怪旁邊繞一點點，不要黏在同一點。
                var around = Vector3.Cross(Vector3.up, flatTo.sqrMagnitude > 1e-4f ? flatTo.normalized : Vector3.forward) * (orbitSign * 1.5f);
                desired = around + Vector3.up * (aim.y - transform.position.y) * 3f;
            }
            desired = Avoid(desired, d);
            velocity = Vector3.MoveTowards(velocity, desired, Accel * 1.6f * dt);
            transform.position += velocity * dt;
            Face(flatTo, dt);
            stuckTime = 0f; bestDist = float.MaxValue;
            // 被牆擋住咬不到：噗一下到怪旁邊。
            if (NoProgress(2 + Target.GetInstanceID(), d, BiteRange + 0.4f, 1.6f, dt))
            {
                var side = PetPhys.Flat(Player.transform.position - tp);
                PopTo(aim + (side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.back) * 1f);
            }
        }

        private int progGoal;
        private float progBest, progTimer;
        /// <summary>往某個目標前進時，一段時間都沒有變近（被擋住）就回傳 true。</summary>
        private bool NoProgress(int goal, float dist, float closeEnough, float limit, float dt)
        {
            if (goal != progGoal || dist <= closeEnough) { progGoal = goal; progBest = dist; progTimer = 0f; return false; }
            if (dist < progBest - 0.1f) { progBest = dist; progTimer = 0f; return false; }
            progTimer += dt;
            if (progTimer < limit) return false;
            progTimer = 0f; progBest = float.MaxValue;
            return true;
        }

        private void Bite(Vector3 targetPos)
        {
            bool opening = Target.Stunned;
            float dmg = BiteDamage * (opening ? 2f : 1f);
            Target.Hurt(dmg, transform.position);
            Bites++;
            if (opening) StunBites++;
            LastBiteDamage = dmg;
            Game?.Popup(opening ? dmg.ToString("0") + "!!" : dmg.ToString("0"), targetPos + Vector3.up * 1.7f,
                opening ? new Color(1f, 0.9f, 0.3f) : Color.white, opening ? 1.15f : 0.85f);
            biteCd = BiteCooldown;
            var back = PetPhys.Flat(transform.position - targetPos);
            velocity = (back.sqrMagnitude > 1e-4f ? back.normalized : -transform.forward) * 4f + Vector3.up * 1.2f;
            popT = 0.45f;
            if (Random.value < 0.3f) orbitSign = -orbitSign;
        }

        private void StepStay(float dt)
        {
            var point = StayPoint + Vector3.up * Mathf.Sin(time * 2.6f) * 0.05f;
            var to = point - transform.position;
            float speed = Mathf.Min(MaxSpeed, to.magnitude * 3.5f);
            var desired = to.sqrMagnitude > 1e-4f ? to.normalized * speed : Vector3.zero;
            desired = Avoid(desired, to.magnitude);
            velocity = Vector3.MoveTowards(velocity, desired, Accel * dt);
            transform.position += velocity * dt;
            // 被牆擋住、一直沒有變近：直接噗一下過去（指令要可靠）。
            if (NoProgress(1, to.magnitude, 0.6f, 1.5f, dt)) PopTo(point);
            Face(PetPhys.Flat(Player.transform.position - transform.position), dt);
        }

        private void StepDowned(float dt)
        {
            float gy = PetPhys.GroundY(transform.position);
            var p = transform.position;
            p.y = Mathf.MoveTowards(p.y, gy + BodyRadius * 0.8f, 3f * dt);
            transform.position = p;
            velocity = Vector3.zero;
            if (Body != null)
            {
                Body.localRotation = Quaternion.Euler(0f, 0f, 80f);
                float breathe = 1f + Mathf.Sin(time * 3f) * 0.03f;
                Body.localScale = Vector3.one * (BodyRadius * 2f * breathe);
                Flash().Apply(new Color(0.45f, 0.45f, 0.48f), 0.55f);
            }
        }

        private void StepFollow(float dt)
        {
            var p = Player.transform;
            var playerFlatVel = new Vector3(Player.Velocity.x, 0f, Player.Velocity.z);
            bool playerMoving = playerFlatVel.magnitude > 0.6f;
            idleTime = playerMoving ? 0f : idleTime + dt;

            // 跟隨點：玩家的斜後方。玩家往哪邊轉，牠就換到比較近的那一側（不會一直繞大圈）。
            var right = p.right; var fwd = p.forward;
            var toPet = transform.position - p.position; toPet.y = 0f;
            float lateral = Vector3.Dot(toPet, right);
            if (Mathf.Abs(lateral) > SwitchMargin) side = Mathf.Sign(lateral);
            float back = BackOffset + Mathf.Clamp01(playerFlatVel.magnitude / PetPlayer.WalkSpeed) * 0.6f;
            float sideOff = Retreating ? 0.8f : SideOffset;
            var slot = p.position + right * (sideOff * side) - fwd * back;
            if (idleTime > IdleWanderAfter && !Retreating && !(Game && Game.VistaPlaying))
            {
                // 閒著：在玩家附近晃。
                wanderTimer -= dt;
                if (wanderTimer <= 0f)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(1.2f, 2.6f);
                    wanderOffset = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                    wanderTimer = Random.Range(1.5f, 3.2f);
                }
                slot = p.position + wanderOffset;
            }
            // 緩轉相對位置，避免玩家轉身或閒晃目標更換時突然橫切。
            Vector3 offset = slot - p.position;
            if (!offsetReady || Retreating || recallTimer > 0f) flightOffset = offset;
            else
            {
                float blend = 1f - Mathf.Exp(-OffsetResponse * dt);
                float arc = Vector3.SignedAngle(flightOffset, offset, Vector3.up);
                flightOffset = Quaternion.AngleAxis(arc * blend, Vector3.up) * flightOffset.normalized
                    * Mathf.Lerp(flightOffset.magnitude, offset.magnitude, blend);
            }
            offsetReady = true;
            slot = p.position + flightOffset;
            slot.y += HoverHeight + Mathf.Sin(time * 2.6f) * .07f + Mathf.Sin(time * 1.13f) * .035f;
            if (Game != null && Game.Trio != null) slot.y += .32f * Game.Trio.PlayLift;
            Slot = slot;

            // 真的跟丟：太遠，或一直沒有更接近。
            float distToPlayer = Vector3.Distance(PetPhys.Flat(transform.position), PetPhys.Flat(p.position));
            if (distToPlayer < bestDist - 0.05f) { bestDist = distToPlayer; stuckTime = 0f; }
            else if (distToPlayer > 4f) stuckTime += dt;
            if (distToPlayer < 3f) { bestDist = distToPlayer; stuckTime = 0f; }
            if (distToPlayer > TeleportDistance || stuckTime > StuckSeconds)
            {
                PopTo(slot);
                return;
            }

            // 腳印：記下玩家走過的路。直接飛過去會被擋住時，沿著玩家走過的路追（才會從牆的缺口繞過去）。
            var feet = p.position; feet.y += HoverHeight;
            if (crumbs.Count == 0 || Vector3.Distance(crumbs[crumbs.Count - 1], feet) > 0.6f)
            {
                crumbs.Add(feet);
                if (crumbs.Count > 80) crumbs.RemoveAt(0);
            }
            var target = slot;
            Following = false;
            bool blocked = !Clear(transform.position, slot);
            if (blocked)
            {
                for (int i = crumbs.Count - 1; i >= 0; i--)
                    if (Clear(transform.position, crumbs[i])) { target = crumbs[i]; Following = true; break; }
            }

            // 隔牆又沒有可追的腳印時，可能卡在一般距離門檻內。保留短暫沿牆繞行的機會。
            const float strandedRange = 3f;
            blockedTime = blocked && !Following && distToPlayer > strandedRange && !Clear(transform.position, feet)
                ? blockedTime + dt : 0f;
            if (blockedTime > StuckSeconds)
            {
                PopTo(Clear(feet, slot) ? slot : feet);
                return;
            }

            // 往目標飛：離越遠越快；快到了就慢下來。
            var to = target - transform.position;
            if (Following) to = to.normalized * Mathf.Max(to.magnitude, distToPlayer);   // 沿腳印追時不要在半路減速
            bool cruising = !blocked && !Retreating && recallTimer <= 0f;
            const float leadSpeed = 1.5f;
            float speed = Mathf.Min(MaxSpeed, to.magnitude * 3.2f + (!cruising && playerMoving ? leadSpeed : 0f));
            var desired = to.sqrMagnitude > 1e-4f ? to.normalized * speed : Vector3.zero;
            if (cruising)
            {
                // 預留一點前進速度，讓牠能滑行到玩家身旁，收勢時逐漸卸力。
                if (playerMoving) desired += Vector3.ClampMagnitude(playerFlatVel, leadSpeed);
                desired = Vector3.Lerp(velocity, Vector3.ClampMagnitude(desired, MaxSpeed), 1f - Mathf.Exp(-CruiseResponse * dt));
            }
            desired = Avoid(desired, Following ? float.MaxValue : to.magnitude);
            velocity = Vector3.MoveTowards(velocity, desired, Accel * dt);
            transform.position += velocity * dt;

            // 面向：移動中看前進方向；停下來看玩家（偶爾東張西望）。
            var look = velocity.sqrMagnitude > 0.3f ? velocity : (p.position - transform.position);
            if (idleTime > IdleWanderAfter + 1f && velocity.sqrMagnitude < 0.3f)
                look = Quaternion.Euler(0f, Mathf.Sin(time * 0.9f) * 70f, 0f) * look;
            Face(look, dt);
        }

        private void Face(Vector3 look, float dt)
        {
            look.y = 0f;
            if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 1f - Mathf.Exp(-8f * dt));
        }

        private PetFlash Flash() => flash ??= new PetFlash(Body.gameObject);

        private void Animate(float dt)
        {
            if (Body == null) return;
            Body.localRotation = Quaternion.identity;
            popT = Mathf.Min(1f, popT + dt * 4f);
            float s = popT < 1f ? 1f + Mathf.Sin(popT * Mathf.PI) * 0.35f : 1f;
            float squash = 1f + Mathf.Sin(time * (Mode == PetMode.Attack ? 9f : 5.2f)) * 0.04f;
            Body.localScale = new Vector3(s / Mathf.Sqrt(squash), s * squash, s / Mathf.Sqrt(squash)) * (BodyRadius * 2f);
            if (Health.Flash > 0f) Flash().Apply(Color.white, 0.85f);
            else if (Retreating) Flash().Apply(new Color(0.7f, 0.7f, 0.75f), 0.35f + 0.15f * Mathf.Sin(time * 6f));
            else Flash().Apply(Color.white, 0f);
        }

        /// <summary>兩點之間飛得過去（沒有被牆、柱子、箱子擋住；角色不算）。</summary>
        private static bool Clear(Vector3 a, Vector3 b)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.05f) return true;
            foreach (var h in Physics.SphereCastAll(a, BodyRadius * 0.8f, d / len, len, ~0, QueryTriggerInteraction.Ignore))
                if (!PetPhys.IsActor(h.collider) && h.distance > 0f) return false;
            return true;
        }

        /// <summary>被擋住就沿著擋住的面滑過去。</summary>
        private Vector3 Avoid(Vector3 desired, float maxLook = float.MaxValue)
        {
            if (desired.sqrMagnitude < 1e-4f) return desired;
            float look = Mathf.Min(Mathf.Max(0.6f, desired.magnitude * 0.35f), Mathf.Max(0.2f, maxLook));   // 不要看到目標後面的牆
            if (PetPhys.SphereCast(transform.position, BodyRadius * 0.9f, desired.normalized * look, out var hit))
            {
                var n = hit.normal; n.y = 0f;
                if (n.sqrMagnitude < 1e-4f) return desired;
                n.Normalize();
                var slide = desired - Vector3.Dot(desired, n) * n;
                if (slide.sqrMagnitude < 0.04f) slide = Vector3.Cross(Vector3.up, n) * desired.magnitude * side;
                return slide;
            }
            return desired;
        }

        public void PopTo(Vector3 pos)
        {
            transform.position = pos;
            velocity = Vector3.zero;
            stuckTime = 0f;
            bestDist = float.MaxValue;
            popT = 0f;
            Teleports++;
            blockedTime = 0f;
            offsetReady = false;
            crumbs.Clear();
        }
    }
}
