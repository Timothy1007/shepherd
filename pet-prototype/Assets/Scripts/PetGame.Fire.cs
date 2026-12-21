using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 傳火原型（使用者 2026-12-12）：從山洞出來時身上的火快用光了；天慢慢黑下來。
    /// 燒著的火堆按 E 吸火（裝滿），熄掉的火把按 E 分一份火點亮（自己暗一點），大燈要 3 份。
    /// </summary>
    public sealed partial class PetGame
    {
        private readonly List<PetFireSpot> fires = new List<PetFireSpot>();
        public IReadOnlyList<PetFireSpot> Fires => fires;
        private bool toldAbsorb, toldGive, toldLamp, toldLow, toldBeacon;
        public const float BeaconX = -5.5f, BeaconZ = -0.8f;

        private float nightK, lowT = -1f;
        public float NightK => nightK;
        private const float NightMax = 0.6f;
        private static readonly Color NightSky = new Color(0.2f, 0.23f, 0.36f), NightEq = new Color(0.19f, 0.17f, 0.24f), NightGround = new Color(0.09f, 0.07f, 0.08f);
        private static readonly Color NightFog = new Color(0.17f, 0.16f, 0.24f), DuskFog = new Color(0.93f, 0.76f, 0.6f);

        private void SetupFires()
        {
            var map = transform.Find("Map");
            if (map == null) return;
            Vector3 G(float x, float z) => PetRedEarth.OnGround(new Vector3(x, 0f, z));
            Vector3 West(float x, float z) => PetRedEarth.OnGround(PetRedEarth.Westward(x, z));   // 洞口那組：V4.2 灰盒整組往西
            // 使用者 2026-12-13：點火的東西要多樣、不要太密（一段路 2～3 個，種類不一樣），每一次點火都是一個選擇
            fires.Add(PetFire.Campfire(map, VistaPreview ? West(-22.2f, 6.15f) : G(-19.5f, 7.0f)));                    // 0 洞口外：守群者留下的火堆（第一次學吸火）
            fires.Add(PetFire.Torch(map, VistaPreview ? West(-19.3f,-4.3f) : G(-16.2f, 1.0f), false, true));        // 1 火把：第一次學點火（照路）
            fires.Add(PetFire.Beacon(map, PetRedEarth.WestV42 ? G(PetRedEarth.V42Beacon.x, PetRedEarth.V42Beacon.y) : G(BeaconX, BeaconZ), false));            // 2 半路的烽火石堆：路標，點亮以後可以回來吸火
            fires.Add(PetFire.Torch(map, PetRedEarth.WestV42 ? PetRedEarth.OnGround(PetRedEarth.V42SingerTorch) : G(-2.31f, -9.08f), false, true));               // 3 歌者左側火把
            fires.Add(PetFire.Campfire(map, PetRedEarth.OnGround(PetMural.Hearth)));             // 4 壁畫谷三色坑之間
            var village = PetRedEarth.VillageC - new Vector3(18.4f, 0f, 9.5f);   // 灰盒村口往東南搬，火跟著走
            fires.Add(PetFire.Torch(map, G(15.8f + village.x, 6.2f + village.z), false, true));          // 5 聚落門口的火把
            fires.Add(PetFire.Campfire(map, G(17.8f + village.x, 7.4f + village.z)));                     // 6 聚落裡的爐火（可以再吸）
            // V4.2 灰盒：大燈留在最高層的高台主村（構圖：聚落沿台地向上，大燈在最高層）
            var lamp = PetRedEarth.OnGround(PetRedEarth.WestV42 ? PetRedEarth.V42MainVillage + new Vector3(0f, 0f, -1.5f) : PetRedEarth.VillageC + new Vector3(0.6f, 0f, -4.6f));
            fires.Add(PetFire.GreatLamp(map, lamp, lamp.y + 4.7f, 3));             // 大燈
            if (Trio != null) Trio.InitFire(PetTrio.FireMax, true);   // 隧道裡跟原本一樣亮（使用者 2026-12-12：洞裡不要暗）；出洞後才熄
        }

        /// <summary>天色：出洞後變成比較暗的傍晚（固定，不會再越來越黑）（劇情控制，不是即時晝夜）。cave＝在洞裡的暗。</summary>
        private void StepNight(float dt, float cave)
        {
            if (!PaintedPreview && revealShown && tunW < 0.5f) nightK = Mathf.MoveTowards(nightK, NightMax, dt / 5f);   // 出洞後變暗一點就停（使用者 2026-12-12：不要越走越黑）
            float n = Mathf.SmoothStep(0f, 1f, nightK);
            var dark = new Color(0.05f, 0.04f, 0.05f);
            var hall = cave > 0f ? Workshop : null;
            if (sunLight != null)
            {
                sunLight.intensity = Mathf.Lerp(Mathf.Lerp(sunBase, 0.24f, n), hall != null ? hall.moonInt : 0.03f, cave);
                sunLight.color = Color.Lerp(new Color(1f, 0.9f, 0.78f), new Color(0.58f, 0.66f, 0.92f), n);
                if (hall != null) sunLight.color = Color.Lerp(sunLight.color, hall.moonCol, cave);
            }
            RenderSettings.ambientSkyColor = Color.Lerp(Color.Lerp(ambSkyOut, NightSky, n), hall != null ? hall.ambSky : dark, cave);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.Lerp(ambEqOut, NightEq, n), hall != null ? hall.ambEq : dark, cave);
            RenderSettings.ambientGroundColor = Color.Lerp(Color.Lerp(ambGroundOut, NightGround, n), hall != null ? hall.ambGround : dark, cave);
            RenderSettings.fogColor = Color.Lerp(DuskFog, NightFog, n);
            var cam = Rig.Camera;
            if (cam != null) cam.backgroundColor = Color.Lerp(new Color(0.93f, 0.78f, 0.62f), NightFog, n);
            // 剛出洞：火快熄了的提示
            if (revealShown && lowT < 0f) lowT = 0f;
            if (lowT >= 0f && !toldLow)
            {
                float was = lowT; lowT += dt;
                // 出洞後火用完了：慢慢暗下來，只剩一點火星（之後在火堆吸回來）
                if (was < 1.5f && lowT >= 1.5f && Trio != null) { for (int i = 0; i < 3; i++) Trio.SetFire(i, 0); Trio.LightRangeScale = 2.2f; }
                if (lowT > (VistaPreview ? 2.25f : 6.5f)) { toldLow = true; Banner("身上的火……快熄了。那邊好像有火光。", 6f); }
            }
            foreach (var f in fires) f.Step(Clock, dt);
        }

        // ───────── 吸火／點火的動作（使用者 2026-12-12：要用工坊那個吸的動畫，不要跳數字）─────────
        private bool toldFuse;
        private PetFireSpot fireAct;      // 正在吸／點的那個
        private bool fireGive;            // true＝點火（吐出去），false＝吸火
        private float fireActT, fireUnitP, fireSpark;
        private ParticleSystem fireFx;
        /// <summary>吸火、點火的時候站著不動。</summary>
        public bool FireActLock => fireAct != null || (IsRedEarth && Trio != null && Trio.PuffT > 0f && fireAfterPuff);
        private bool fireAfterPuff;
        public bool FireActing => fireAct != null;
        private const float SpitCharge = 0.55f;   // 吐火球前的蓄力
        private const string HoldIgnite = "E 按住點火";
        private static float ChargeTime(PetFireSpot spot)
        {
            switch (spot.Type)
            {
                case PetFireSpot.Kind.Beacon: return 1.2f;
                case PetFireSpot.Kind.GreatLamp: return 2f;
                default: return SpitCharge;
            }
        }
        private const float SpitReach = 2.2f;     // 吐火球可以從比較遠的地方點（加在點火物的 Reach 上）
        private Transform fireBall;
        private Light fireBallLight;
        private bool fireFlying;
        private float flyT, flyDur;
        private Vector3 flyFrom;

        /// <summary>看得到才能點（使用者 2026-12-13：不能隔著牆、隔著溝的岩壁點火）：嘴到火焰之間不能有東西擋住，高低差也不能太大。</summary>
        private bool CanSeeFire(Vector3 pp, PetFireSpot f)
        {
            int perch = riverFires.IndexOf(f);
            if (perch >= 0 && !OnBrazierShelf(perch, pp)) return false;
            var from = pp + Vector3.up * (Trio.Height * 0.78f);
            var to = f.FlameAt;
            if (Mathf.Abs(to.y - from.y) > (f.Type == PetFireSpot.Kind.GreatLamp ? 5.8f : 2.6f)) return false;
            var dir = to - from; float len = dir.magnitude;
            if (len < 0.01f) return true;
            foreach (var h in Physics.RaycastAll(from, dir / len, len, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore))
            {
                if (h.distance < 0.45f) continue;                                   // 自己的身體
                if (PetPhys.FlatDist(h.collider.bounds.center, f.Pos) < 0.35f) continue;                                // 點火物自己（柱子、石堆）
                if (f.Type == PetFireSpot.Kind.GreatLamp && PetPhys.FlatDist(h.point, f.Pos) < 1.0f) continue;   // 大燈的燈柱
                if (h.collider.transform.IsChildOf(Player.transform)) continue;
                return false;
            }
            return true;
        }

        private void EmitOne(Vector3 pos, Vector3 vel, float life, float size)
        {
            if (fireFx == null) return;
            fireFx.Emit(new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startLifetime = life, startSize = size,
                startColor = Color.Lerp(new Color(1f, 0.55f, 0.18f), new Color(1f, 0.92f, 0.55f), Random.value),
            }, 1);
        }
        /// <summary>蓄力：火星從身體四周聚到嘴邊。</summary>
        private void GatherSparks(float n, Vector3 mouth)
        {
            fireSpark += n;
            while (fireSpark >= 1f)
            {
                fireSpark -= 1f;
                var from = mouth + Random.onUnitSphere * Random.Range(0.35f, 0.6f);
                float life = Random.Range(0.2f, 0.35f);
                EmitOne(from, (mouth - from) / life, life, Random.Range(0.05f, 0.1f));
            }
        }
        /// <summary>火球飛的時候拖著的火星。</summary>
        private void TrailSparks(float n, Vector3 at)
        {
            fireSpark += n;
            while (fireSpark >= 1f) { fireSpark -= 1f; EmitOne(at + Random.insideUnitSphere * 0.06f, Random.insideUnitSphere * 0.4f + Vector3.up * 0.3f, Random.Range(0.25f, 0.45f), Random.Range(0.06f, 0.12f)); }
        }
        /// <summary>打中點火物：一團火星炸開。</summary>
        private void BurstSparks(Vector3 at, int n)
        {
            for (int i = 0; i < n; i++) EmitOne(at, Random.onUnitSphere * Random.Range(1f, 2.4f) + Vector3.up * 0.8f, Random.Range(0.3f, 0.6f), Random.Range(0.08f, 0.15f));
        }

        /// <summary>每幀：吸火要一直按住，一口一口吸進來（一份一份滿）；點火是一口氣吐出去。</summary>
        private void StepFireAnim(float dt, PetInput input)
        {
            if (Trio == null) return;
            if (fireAfterPuff && Trio.PuffT <= 0f) fireAfterPuff = false;
            foreach (var f in fires) if (f != fireAct) f.Dip = Mathf.MoveTowards(f.Dip, 0f, dt * 2f);
            if (fireAct == null) { Trio.InhaleLean = Mathf.MoveTowards(Trio.InhaleLean, 0f, dt * 3f); return; }
            var pp = Player.transform.position;
            var g = Trio.Active;
            if (g == null) { fireAct = null; return; }
            // 轉向火
            var to = PetPhys.Flat(fireAct.Pos - pp);
            if (to.sqrMagnitude > 0.01f)
            {
                float want = Quaternion.LookRotation(to).eulerAngles.y;
                Player.Teleport(pp, Mathf.MoveTowardsAngle(Player.transform.eulerAngles.y, want, 360f * dt));
            }
            if (fireFx == null)
            {
                var sh = Shader.Find("PetProto/CozyMote");
                if (sh != null)
                {
                    fireFx = PetRuins.Motes(transform, "FireSparks", new Material(sh) { name = "FireMote" }, pp, 0.1f, 500);
                    var em = fireFx.emission; em.rateOverTime = 0f;
                }
            }
            if (!fireGive)
            {
                // 吸火：放開＝停在那裡（已經吸進來的份數留著）
                if (!input.GrabHeld) { EndFireAct(false); return; }
                Trio.InhaleLean = Mathf.MoveTowards(Trio.InhaleLean, 1f, dt * 3f);
                if (Trio.InhaleLean < 0.6f) return;   // 先湊過去才開始吸
                Trio.InhaleClock += dt;
                float cyc = Mathf.Repeat(Trio.InhaleClock * 1.15f, 1f);
                bool breathing = cyc < 0.7f;
                fireAct.Dip = Mathf.MoveTowards(fireAct.Dip, breathing ? 1f : 0.3f, dt * 3f);
                fireUnitP += dt * (breathing ? 2.6f : 0.25f);   // 大約一口一份
                if (fireUnitP >= 1f)
                {
                    fireUnitP = 0f;
                    if (!Trio.AddOneFire(g) || Trio.GroupFireRoom(g) <= 0) { EndFireAct(true); return; }
                }
                if (breathing) EmitSparks(dt * 80f, fireAct.FlameAt, pp, false);
            }
            else
            {
                // 點火（使用者 2026-12-13）：小小蓄力（吸一口氣、嘴邊的火球慢慢變大）→ 吐出一顆小火球，拋物線飛到點火物上 → 點亮
                fireActT += dt;
                var mouth = pp + Vector3.up * (Trio.Height * 0.78f) + Player.transform.forward * 0.3f;
                if (fireBall == null) fireBall = PetFire.FireBall(transform, out fireBallLight);
                if (!fireFlying)
                {
                    float duration = ChargeTime(fireAct);
                    if (duration > SpitCharge && !input.GrabHeld)
                    {
                        fireBall.gameObject.SetActive(false);
                        EndFireAct(false);
                        return;
                    }
                    float c = Mathf.Clamp01(fireActT / duration);
                    Trio.InhaleLean = Mathf.MoveTowards(Trio.InhaleLean, 0.8f, dt * 3f);
                    Trio.InhaleClock += dt;
                    fireBall.gameObject.SetActive(true);
                    fireBall.position = mouth;
                    fireBall.localScale = Vector3.one * Mathf.Lerp(0.04f, 0.22f, Mathf.SmoothStep(0f, 1f, c)) * (1f + 0.08f * Mathf.Sin(Clock * 30f));
                    fireBallLight.intensity = 0.4f + 0.8f * c;
                    GatherSparks(dt * 40f * c, mouth);   // 火星從身邊聚到嘴邊
                    if (fireActT >= duration)
                    {
                        if (!Trio.TakeFire(g, fireAct.Cost))
                        {
                            fireBall.gameObject.SetActive(false);
                            EndFireAct(false);
                            return;
                        }
                        fireFlying = true; flyT = 0f; flyFrom = mouth;
                        flyDur = Mathf.Clamp(Vector3.Distance(mouth, fireAct.FlameAt) / 6.5f, 0.4f, 0.95f);
                        Trio.PuffT = PetTrio.PuffDur;   // 呼地吐出去（身體壓扁一下）
                    }
                }
                else
                {
                    Trio.InhaleLean = Mathf.MoveTowards(Trio.InhaleLean, 0f, dt * 4f);
                    flyT += dt;
                    float u = Mathf.Clamp01(flyT / flyDur);
                    var dest = fireAct.FlameAt;
                    float apex = 0.5f + 0.22f * Vector3.Distance(flyFrom, dest);
                    var at = Vector3.Lerp(flyFrom, dest, u) + Vector3.up * (4f * apex * u * (1f - u));
                    fireBall.position = at;
                    fireBall.localScale = Vector3.one * 0.22f * (1f + 0.1f * Mathf.Sin(Clock * 25f));
                    TrailSparks(dt * 60f, at);
                    if (u >= 1f)
                    {
                        fireAct.SetLit(true);
                        BurstSparks(at, 26);
                        if (fireAct.Type == PetFireSpot.Kind.GreatLamp) Banner("大燈亮起來了！", 6f);
                        fireBall.gameObject.SetActive(false);
                        fireFlying = false; fireAct = null;
                    }
                }
            }
        }

        private void EndFireAct(bool puff)
        {
            fireAct = null; fireUnitP = 0f;
            if (puff) { Trio.PuffT = PetTrio.PuffDur; fireAfterPuff = true; }
        }

        private void EmitSparks(float n, Vector3 from0, Vector3 feet, bool outward)
        {
            if (fireFx == null) return;
            fireSpark += n;
            while (fireSpark >= 1f)
            {
                fireSpark -= 1f;
                var body = feet + Vector3.up * Random.Range(0.25f, Trio.Height * 0.9f) + Random.insideUnitSphere * 0.08f;
                var flame = (outward ? fireAct.FlameAt : from0) + Random.insideUnitSphere * 0.15f;
                var from = outward ? body : flame; var dest = outward ? flame : body;
                float life = Random.Range(0.35f, 0.6f);
                fireFx.Emit(new ParticleSystem.EmitParams
                {
                    position = from, velocity = (dest - from) / life, startLifetime = life,
                    startSize = Random.Range(0.09f, 0.17f),
                    startColor = Color.Lerp(new Color(1f, 0.6f, 0.2f), new Color(1f, 0.95f, 0.6f), Random.value),
                }, 1);
            }
        }

        /// <summary>火堆、火把、大燈的 E 提示。回傳 true＝這一幀有火的提示（就不再看別的）。</summary>
        private bool StepFireActs(PetInput input, bool free)
        {
            if (Trio == null || Trio.Active == null || fires.Count == 0) return false;
            if (fireAct != null)
            {
                if (fireGive && !fireFlying && ChargeTime(fireAct) > SpitCharge)
                {
                    Prompt = HoldIgnite;
                    promptAt = fireAct.FlameAt + Vector3.up * .5f;
                }
                if (!fireGive) { Prompt = "E 按住 吸……"; promptAt = fireAct.FlameAt + Vector3.up * 0.7f; }
                return true;
            }
            if (FireActLock) return true;
            var pp = Player.transform.position;
            PetFireSpot best = null; float bd = float.MaxValue;
            var ag = Trio.Active;
            foreach (var f in fires)
            {
                if (f.Source ? Trio.GroupFireRoom(ag) <= 0 : f.Lit) continue;   // 只看還能做事的（吸得進去的火堆、還沒點的火把）
                if (Trio.Active.M.Count < f.MinStack) continue;   // 太高，疊不夠搆不到（提示由各自的關卡給）
                float d = PetPhys.FlatDist(pp, f.Pos) - (f.Type == PetFireSpot.Kind.GreatLamp ? 2f : f.Reach) - (f.Source ? 0f : SpitReach);   // 點火是吐火球，可以站遠一點
                if (d < 0f && d < bd && CanSeeFire(pp, f)) { bd = d; best = f; }
            }
            if (best == null) return false;
            var g = Trio.Active;
            if (best.Source)
            {
                if (!toldAbsorb) { toldAbsorb = true; Banner("燒著的火堆：按住 E，把火吸進身體裡。", 6f); }
                else if (best.Type == PetFireSpot.Kind.Beacon && !toldBeacon) { toldBeacon = true; Banner("點亮的烽火會一直燒著……之後可以回來這裡吸火。", 6f); }
                if (Trio.GroupFireRoom(g) <= 0) return false;
                Prompt = "E 按住 吸火"; promptAt = best.FlameAt + Vector3.up * 0.7f;
                if (free && input.Grab) { fireAct = best; fireGive = false; fireUnitP = 0f; }
                return true;
            }
            if (best.Lit) return false;
            if (best.Type == PetFireSpot.Kind.Beacon) { if (!toldBeacon) { toldBeacon = true; Banner("牧人疊的烽火石堆……點亮了，遠遠就看得到，以後也可以回來吸火。", 6f); } }
            else if (best.Type == PetFireSpot.Kind.Fuse) { if (!toldFuse) { toldFuse = true; Banner("油碗連著一條引線：點一下，火會自己沿著線燒過去。", 6f); } }
            else if (best.Type != PetFireSpot.Kind.GreatLamp && !toldGive) { toldGive = true; Banner("熄掉的燈：按 E 分一份火點亮它（自己會暗一點）。", 6f); }
            if (best.Type == PetFireSpot.Kind.GreatLamp && !toldLamp) { toldLamp = true; Banner("聚落的大燈……要 " + best.Cost + " 份火才點得亮。", 6f); }
            Prompt = ChargeTime(best) > SpitCharge ? HoldIgnite : "E 點火";
            promptAt = best.FlameAt + Vector3.up * 0.5f;
            if (free && input.Grab)
            {
                int have = Trio.GroupFire(g);
                if (have >= best.Cost) { fireAct = best; fireGive = true; fireActT = 0f; }
                else Banner(have == 0 ? "身上沒有火了……先去燒著的火堆吸火。" : "火不夠……要 " + best.Cost + " 份，這一疊只有 " + have + " 份（Q 把大家叫回來一起給）。", 5f);
            }
            return true;
        }
        /// <summary>球狀態面板上每顆球旁邊的火（3 格）。</summary>
        private void DrawFirePips(float x, float y, float s, int ball)
        {
            if (Trio == null || !Trio.FireMode || dotTex == null) return;
            int n = Trio.FireOf(ball);
            const float p = 7f;
            float top = y + s / 2f - (PetTrio.FireMax * (p + 2f)) / 2f;
            for (int k = 0; k < PetTrio.FireMax; k++)
            {
                GUI.color = k < n ? new Color(1f, 0.62f, 0.22f, 1f) : new Color(0.15f, 0.12f, 0.12f, 0.75f);
                GUI.DrawTexture(new Rect(x, top + (PetTrio.FireMax - 1 - k) * (p + 2f), p, p), dotTex);
            }
            GUI.color = Color.white;
        }
    }
}
