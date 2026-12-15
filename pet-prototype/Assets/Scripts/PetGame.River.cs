using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 乾河道異域（使用者 2026-12-12，第一章第 3 段）：在赤土高原（工坊出來那張圖）的乾河道上。場景在 PetRiver.cs。
    /// 整條乾河道是灰的（失序＝沒有顏色）。從斷橋旁的溝口走進上游的深溝，天就暗下來；只有球自己發的光照到的地方是現實
    /// （跟工坊山洞同一套光）。點亮的火把、燒著的火堆會一直照著（永久的現實）。
    /// 珠子放回瀑布腳下 → 顏色回來、瀑布流下來、整條河有水 → 陶土怕水，過不了河 → 把沖上東岸的漂流木送到斷橋，修好橋。
    /// </summary>
    public sealed partial class PetGame
    {
        public bool RiverOn { get; private set; }
        public bool RiverCleared { get; private set; }
        public bool BeadCarried { get; private set; }
        public bool SluiceOpen { get; private set; }
        /// <summary>修好的橋有幾段（0～4）。</summary>
        public int BridgeBuilt { get; private set; }
        public bool LogCarried => logCarried >= 0;
        /// <summary>0＝在深溝外 → 1＝在深溝裡（暗）。</summary>
        public float RiverDarkK => riverDarkW;
        private float riverVoidR, riverClearT = -1f, slabY = 1.3f, wetCool, riverDarkW, riverBasePitch;
        private float ledgeView;
        private int logCarried = -1;
        private Vector3 riverSafe;
        private bool sluiceLatched;
        private bool toldPlate, toldWet, toldStones, toldBead, toldDark, toldEnter, toldLogs, toldNoCross, toldPuddle, toldBank;
        private readonly List<PetFireSpot> riverFires = new List<PetFireSpot>();
        private readonly List<Transform> streams = new List<Transform>();
        private readonly Vector4[] riverLights = new Vector4[3];
        private readonly Vector4[] riverFixes = new Vector4[4];
        private readonly Vector4[] riverSegs = new Vector4[6];
        private static readonly int LightsId = Shader.PropertyToID("_PetLights"), FixesId = Shader.PropertyToID("_PetFix"), SegId = Shader.PropertyToID("_PetVoidSeg"), SegRId = Shader.PropertyToID("_PetVoidSegR");
        private static readonly Color RiverDark = new Color(0.26f, 0.29f, 0.43f);
        private const float StreamY = -1.0f;   // 修好以後下游淺河的水面

        /// <summary>一顆球的光照到多遠：跟 PetTrio 點光源的範圍一樣（火越多越亮；0 份只剩火星、沒有光）。</summary>
        private float BallLightRange(int i)
        {
            float big = Mathf.Clamp01((Trio.HeatOf(i) - 0.45f) / 0.4f);
            return big < 0.01f ? 0f : (1.0f + 1.8f * big) * Trio.LightRangeScale * 0.95f;
        }

        /// <summary>赤土高原建好之後：深溝裡的火堆、火把，下游的水（先藏起來），打開灰色的河。</summary>
        private void SetupRiver()
        {
            var map = transform.Find("Map");
            if (map == null || PetRiver.Root == null) return;
            RiverOn = true;
            riverFires.Clear();
            Vector3 F(Vector3 l) => PetRiver.W(new Vector3(l.x, PetRiver.FloorAt(l.x), l.z));
            // 吸火的火堆在岸上（使用者 2026-12-13：下河道之前就要吸完火）；溝裡只有要點的火把
            riverFires.Add(PetFire.Torch(map, F(PetRiver.Torch1), false));
            riverFires.Add(PetFire.Torch(map, F(PetRiver.Torch2), false));
            // 光收小：照到哪裡，哪裡就是現實（溝只有 4 m 寬）
            foreach (var s in riverFires) { s.BaseRange = s.Source ? 2.4f : 2.6f; if (s.Light != null) s.Light.range = s.BaseRange; fires.Add(s); }
            // 下游的淺河：河水回來以後才出現
            streams.Clear();
            var pts = PetRedEarth.RiverPts;
            var mat = PetCozy.NewMaterial("RiverStream");
            for (int i = 2; i + 1 < pts.Length; i++)
            {
                var a = new Vector3(pts[i].x, 0f, pts[i].y); var b = new Vector3(pts[i + 1].x, 0f, pts[i + 1].y);
                var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
                PetGlade.AddBox(v, c, tr, Vector3.zero, new Vector3(2.8f, 0.06f, Vector3.Distance(a, b) + 1.4f), Quaternion.identity, i % 2 == 0 ? new Color(0.3f, 0.55f, 0.78f) : new Color(0.33f, 0.58f, 0.8f));
                var go = PetGlade.MeshObject(map, "Stream" + i, v, c, tr, mat);
                go.transform.SetPositionAndRotation((a + b) / 2f + Vector3.up * (StreamY - 0.8f), Quaternion.LookRotation(b - a));
                go.SetActive(false);
                streams.Add(go.transform);
            }
            for (int i = 0; i < 6; i++)
            {
                if (i + 1 < pts.Length) riverSegs[i] = new Vector4(pts[i].x, pts[i].y, pts[i + 1].x, pts[i + 1].y);
                else riverSegs[i] = Vector4.zero;
            }
            riverVoidR = PetRiver.VoidR;
            riverBasePitch = Rig.Pitch;
            riverSafe = F(new Vector3(PetRiver.Checkpoints[0], 0f, 0f));
            ApplyRiverShader();
        }

        /// <summary>這個位置現在是不是「現實」（被球的光、火堆、點亮的火把照到，或異域已經消散）。</summary>
        public bool RiverLit(Vector3 p, float margin = 0.25f)
        {
            if (riverVoidR < 0.5f) return true;
            foreach (var L in riverLights) if (L.w > 0.01f && PetPhys.FlatDist(p, new Vector3(L.x, 0f, L.z)) < L.w - margin) return true;
            foreach (var F in riverFixes) if (F.w > 0.01f && PetPhys.FlatDist(p, new Vector3(F.x, 0f, F.z)) < F.w - margin) return true;
            return false;
        }

        private void ApplyRiverShader()
        {
            for (int k = 0; k < 3; k++) riverLights[k] = Vector4.zero;
            if (Trio != null)
                for (int i = 0; i < 3; i++)   // 每一顆球自己就是一盞燈
                {
                    var p = Trio.BallTransform(i).position;
                    riverLights[i] = new Vector4(p.x, p.y, p.z, BallLightRange(i));
                }
            int f = 0;
            for (int i = 0; i < 4; i++) riverFixes[i] = Vector4.zero;
            foreach (var s in riverFires)
                if (s.Lit && f < 4) riverFixes[f++] = new Vector4(s.Pos.x, 0f, s.Pos.z, s.BaseRange * 0.92f);
            Shader.SetGlobalVectorArray(LightsId, riverLights);
            Shader.SetGlobalVectorArray(FixesId, riverFixes);
            Shader.SetGlobalVectorArray(SegId, riverSegs);
            Shader.SetGlobalFloat(SegRId, riverVoidR);
            Shader.SetGlobalFloat("_PetRiverFade", riverVoidR / PetRiver.VoidR);
        }

        /// <summary>離開赤土高原時關掉（不然工坊也會有一條灰帶子）。</summary>
        private static void ClearRiverShader()
        {
            Shader.SetGlobalFloat(SegRId, 0f);
            Shader.SetGlobalFloat("_PetRiverFade", 0f);
            Shader.SetGlobalVectorArray(LightsId, new Vector4[3]);
            Shader.SetGlobalVectorArray(FixesId, new Vector4[4]);
        }

        private static float SegDist2(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t);
        }
        /// <summary>在下游的淺河裡（河水回來以後＝水裡）。</summary>
        private static bool InStream(Vector3 p)
        {
            if (PetRiver.InTrench(p, 0.4f)) return false;
            var pts = PetRedEarth.RiverPts; var q = new Vector2(p.x, p.z);
            float d = float.MaxValue;
            for (int i = 2; i + 1 < pts.Length; i++) d = Mathf.Min(d, SegDist2(q, pts[i], pts[i + 1]));
            float g = PetRedEarth.Height(p.x, p.z);
            return d < 2.6f && g < -0.55f && p.y < StreamY + 0.25f;
        }

        /// <summary>每一幀：天色、光、只在光裡的東西、水閘、水、掉下去、河水回來。</summary>
        private void StepRiver(float dt)
        {
            if (!RiverOn || Trio == null) return;
            ApplyRiverShader();
            var pp = Player.transform.position;
            var lp = PetRiver.Lc(pp);
            bool inTrench = PetRiver.InTrench(pp, 0.3f);

            // 走進深溝：天暗下來（比外面的傍晚更暗），光變回工坊山洞那樣小；鏡頭稍微抬高看進溝裡
            float want = 0f;
            if (!RiverCleared && lp.x > -1f && lp.x < PetRiver.Length + 0.5f && Mathf.Abs(lp.z) < PetRiver.HalfW + 0.6f && lp.y < PetRiver.RimY - 0.4f)
                want = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.5f, PetRiver.PoolA, lp.x));
            riverDarkW = Mathf.MoveTowards(riverDarkW, want, dt * 0.8f);
            if (riverDarkW > 0.001f)
            {
                float k = PaintedPreview ? Mathf.SmoothStep(0, 1, riverDarkW) : riverDarkW;
                RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, RiverDark, k);
                RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, RiverDark, k);
                RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, RiverDark, k);
                RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, RiverDark, k * 0.7f);
                if (sunLight != null) sunLight.intensity = Mathf.Lerp(sunLight.intensity, 0.22f, k);
            }
            if (lowT >= 1.5f) Trio.LightRangeScale = Mathf.Lerp(2.2f, 1f, riverDarkW);
            Rig.Pitch = Mathf.Lerp(riverBasePitch, Mathf.Max(riverBasePitch, 62f), riverDarkW);
            if (PaintedPreview)
            {
                // Keep the foreground cliff out of the shot until the party leaves the falls.
                float upstream = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(PetRiver.PoolA - 2, PetRiver.LedgeA, lp.x));
                float bank = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5f, 1.9f, Mathf.Abs(lp.z)));
                ledgeView = Mathf.MoveTowards(ledgeView, upstream * bank, dt * .9f);
                Rig.Pitch = Mathf.Max(Rig.Pitch, Mathf.Lerp(riverBasePitch, 69f, ledgeView));
            }
            if (!toldBank && !RiverCleared && PetPhys.FlatDist(pp, PetMural.Hearth) < 1.65f) { toldBank = true; Banner("要去河道的話，可以先在壁畫前的營火補滿火。", 6f); }
            if (!toldEnter && want > 0.5f) { toldEnter = true; Banner("河道裡……顏色都不見了。光照到的地方，才是原來的樣子。", 7f); }

            // 現實的東西：光照到才踩得到
            foreach (var p in PetRiver.Planks) SetFoothold(p);
            foreach (var p in PetRiver.Stones) SetFoothold(p);
            foreach (var p in PetRiver.Water) Toggle(p.Col, !RiverCleared && RiverLit(p.At, -0.5f));   // 水比較早出現（免得從石頭邊緣掉下去）

            // 舊水壩：踏板被一顆有光的球踩著，閘門就降下去
            bool OnPlate(Vector3 plateL)
            {
                var plate = PetRiver.W(plateL);
                if (!RiverLit(plate, 0.1f)) return false;
                foreach (var g in Trio.Groups)
                {
                    if (g.M.Count == 0) continue;
                    var gl = PetRiver.Lc(g.Active ? pp : g.Root.position);
                    if (PetPhys.FlatDist(gl, plateL) < 0.8f && gl.y > -0.4f && gl.y < 0.8f) return true;
                }
                return false;
            }
            bool inDoor = false;
            foreach (var g in Trio.Groups)
            {
                if (g.M.Count == 0) continue;
                var gl = PetRiver.Lc(g.Active ? pp : g.Root.position);
                if (Mathf.Abs(gl.x - PetRiver.DoorX) < 0.9f && Mathf.Abs(gl.z) < PetRiver.DoorHalf + 0.3f && gl.y < 2f) inDoor = true;
            }
            bool near = OnPlate(PetRiver.PlateA), far = OnPlate(PetRiver.PlateB);
            if (!sluiceLatched && near && far)
            {
                sluiceLatched = true;
                Banner("閘門鎖住了！按 Q 叫回同伴，點亮兩岸的火把。", 6f);
            }
            PetRiver.PlateSignals[0].SetActive(near || sluiceLatched);
            PetRiver.PlateSignals[1].SetActive(far || sluiceLatched);
            bool pressed = near || far || sluiceLatched;
            SluiceOpen = pressed || RiverCleared || (SluiceOpen && inDoor);
            slabY = Mathf.MoveTowards(slabY, SluiceOpen ? -1.35f : 1.3f, dt * (SluiceOpen ? 4f : 2.5f));
            if (PetRiver.Slab != null && Mathf.Abs(PetRiver.Slab.localPosition.y - slabY) > 1e-4f) { PetRiver.Slab.localPosition = new Vector3(PetRiver.DoorX, slabY, 0f); Physics.SyncTransforms(); }
            Toggle(PetRiver.SlabCol, slabY > -1.15f);   // 完全降下去就不擋路
            if (!toldPlate && inTrench && PetPhys.FlatDist(lp, PetRiver.PlateA) < 3f && RiverLit(PetRiver.W(PetRiver.PlateA)))
            { toldPlate = true; Banner("踩住亮起的踏板，按 F 分球。讓同伴留守，另一顆去踩閘後的踏板。", 8f); }
            if (!toldStones && inTrench && lp.x > PetRiver.PoolA - 1.6f && lp.x < PetRiver.PoolA) { toldStones = true; Banner("瀑布下面的深潭……光照到的地方有水，水裡有石頭。", 6f); }
            if (!toldDark && inTrench && lp.x > 2f && Trio.GroupFire(Trio.Active) == 0) { toldDark = true; Banner("身上沒有火，就沒有光……什麼都看不到。", 5f); }

            // 陶土怕水：踩到水就退回剛剛站的地方
            wetCool = Mathf.Max(0f, wetCool - dt);
            bool wet;
            if (!RiverCleared) wet = inTrench && lp.x > PetRiver.PoolA + 0.1f && lp.x < PetRiver.PoolB - 0.1f && lp.y < -0.2f && lp.y > -1.2f;
            else wet = (inTrench && lp.x < PetRiver.LedgeB && lp.y < PetRiver.FloodY - 0.05f && riverClearT > 3f) || (riverClearT > 3f && InStream(pp));
            bool puddle = !RiverCleared && PetRiver.InPuddle(pp);
            if (puddle && wetCool <= 0f && !toldPuddle) { toldPuddle = true; Banner("小水坑……陶土碰到水會軟掉，繞過去。", 5f); }
            wet |= puddle;
            if (Player.Controller.isGrounded && !wet && (!inTrench || lp.y > -0.5f)) riverSafe = pp;
            if (wet && wetCool <= 0f)
            {
                wetCool = 0.6f;
                Player.Teleport(riverSafe + Vector3.up * 0.05f, Player.transform.eulerAngles.y);
                Noise("嘶~", riverSafe + Vector3.up * (Trio.Height + 0.3f));
                if (RiverCleared && !toldNoCross) { toldNoCross = true; Banner("河水回來了……可是陶土過不了河。斷掉的橋要修好才行。", 6f); }
                else if (!RiverCleared && !puddle && !toldWet) { toldWet = true; Banner("陶土碰到水會軟掉……踩著石頭走。", 5f); }
            }

            // 掉進深坑：回到最近的地方
            var sl = PetRiver.Lc(riverSafe);
            float cp = PetRiver.Checkpoints[0];
            if (PetRiver.InTrench(riverSafe, 0.3f)) foreach (var c in PetRiver.Checkpoints) if (sl.x >= c - 0.5f) cp = c;
            var back = PetRiver.W(new Vector3(cp, PetRiver.FloorAt(cp) + 0.05f, 0f));
            if (inTrench && lp.y < -3f) { Player.Teleport(back, PetRiver.Yaw + 90f); riverSafe = back; Fade = 1f; }
            foreach (var g in Trio.Groups)
                if (!g.Active && g.M.Count > 0 && PetRiver.InTrench(g.Root.position, 0.3f) && PetRiver.Lc(g.Root.position).y < -3f)
                    PlaceGroup(g, back + PetRiver.W(new Vector3(-0.6f, 0f, 0.8f)) - PetRiver.Origin);

            // 頭上帶著的東西
            var head = pp + Vector3.up * (Trio.Height + 0.45f + 0.06f * Mathf.Sin(Clock * 3f));
            if (BeadCarried && PetRiver.Bead != null) PetRiver.Bead.position = Vector3.Lerp(PetRiver.Bead.position, head, dt * 10f);
            if (logCarried >= 0) { var lg = PetRiver.Logs[logCarried]; lg.position = Vector3.Lerp(lg.position, head + Vector3.up * 0.05f, dt * 10f); lg.rotation = Quaternion.Slerp(lg.rotation, Quaternion.Euler(0f, Player.transform.eulerAngles.y + 90f, 0f), dt * 8f); }

            // 河水回來：顏色、瀑布、水、出口的石階、漂流木
            if (riverClearT >= 0f)
            {
                float was = riverClearT; riverClearT += dt;
                riverVoidR = Mathf.Lerp(PetRiver.VoidR, 0f, Mathf.SmoothStep(0f, 1f, riverClearT / 4f));
                float fk = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((riverClearT - 0.4f) / 3f));
                if (PetRiver.Flood != null) { PetRiver.Flood.SetActive(true); PetRiver.Flood.transform.localPosition = new Vector3(0f, Mathf.Lerp(PetRiver.DeepY, PetRiver.FloodY, fk), 0f); }
                if (riverClearT > .3f)
                {
                    PetRiver.FrozenFalls.SetActive(false);
                    PetRiver.Falls.SetActive(true);
                }
                float level = Mathf.Lerp(StreamY - 0.8f, StreamY, fk);
                if (PaintedPreview)
                {
                    // Rise as one sheet. Retire the lit stepping pool before the new surface crosses it.
                    float localLevel = Mathf.Lerp(PetRiver.DeepY, PetRiver.FloodY, fk);
                    level = PetRiver.Origin.y + localLevel;
                    if (localLevel >= PetRiver.WaterY - .015f && PetRiver.PoolSurface)
                        PetRiver.PoolSurface.SetActive(false);
                }
                foreach (var s in streams) { s.gameObject.SetActive(true); var q = s.position; q.y = level; s.position = q; }
                if (was < 2.6f && riverClearT >= 2.6f)
                {
                    if (PetRiver.PuddleRoot != null) PetRiver.PuddleRoot.SetActive(false);   // 水坑被河水蓋過去
                    if (PetRiver.ExitStairs != null) PetRiver.ExitStairs.SetActive(true);
                    Toggle(PetRiver.FenceExit, false);
                    Physics.SyncTransforms();
                }
                if (was < 4.5f && riverClearT >= 4.5f) Banner("……拿回了藍色。", 6f);
                if (was < 5f && riverClearT >= 5f)
                {
                    // Two spans settle with the current. Only the nearest bank logs need hauling.
                    foreach (int i in new[] { 0, 3 }) PetRiver.Logs[i].gameObject.SetActive(true);
                    while (BridgeBuilt < 2) PetRiver.BridgeParts[BridgeBuilt++].SetActive(true);
                }
                if (was < 10.5f && riverClearT >= 10.5f && !toldLogs) { toldLogs = true; Banner("水漲起來，岸邊的石階露出來了。河水好像把上游的木頭沖到東岸……", 7f); }
            }
        }

        private static void PlaceGroup(PetTrio.Group g, Vector3 at)
        {
            if (g.CC != null) g.CC.enabled = false;
            g.Root.position = at;
            if (g.CC != null) g.CC.enabled = true;
        }

        /// <summary>E 的提示：珠子、石堆、漂流木、修橋。回傳 true＝這一幀的提示已經用掉。</summary>
        private bool StepRiverActs(PetInput input, bool free)
        {
            if (!RiverOn || Trio == null) return false;
            free = free && !FireActing;
            var pp = Player.transform.position;
            var bead = PetRiver.W(PetRiver.BeadPos);
            if (!RiverCleared && PetPhys.FlatDist(pp, bead) < 1f && Mathf.Abs(pp.y - bead.y) < .6f && (!sluiceLatched || !riverFires[0].Lit || !riverFires[1].Lit))
            {
                if (free && input.Grab)
                    Banner(!sluiceLatched ? "兩塊踏板需要同時亮起，才能鎖住水閘。" : "水壩兩側的火把都亮起，才能取出珠子。", 5f);
                Prompt = "E 查看封印"; promptAt = bead + Vector3.up*.7f;
                return true;
            }
            if (!BeadCarried && !RiverCleared && PetPhys.FlatDist(pp, bead) < 1.0f && Mathf.Abs(pp.y - bead.y) < 0.6f && RiverLit(bead))
            {
                if (!toldBead) { toldBead = true; Banner("石頭上有一串藍色的珠子……在光外面就看不到了。", 6f); }
                Prompt = "E 撿起來"; promptAt = bead + Vector3.up * 0.7f;
                if (free && input.Grab) { BeadCarried = true; Banner("瀑布腳下那堆石頭……好像是放它的地方。", 5f); }
                return true;
            }
            var cairn = PetRiver.W(PetRiver.CairnPos);
            if (BeadCarried && PetPhys.FlatDist(pp, cairn) < 1.4f)
            {
                Prompt = "E 放回去"; promptAt = cairn + Vector3.up * 1.2f;
                if (free && input.Grab)
                {
                    BeadCarried = false; RiverCleared = true; riverClearT = 0f;
                    if (PetRiver.Bead != null)
                    {
                        PetRiver.Bead.position = cairn + Vector3.up * (PaintedPreview ? 1.04f : .9f);
                        // Once placed, the beads are permanent even while the light mask recedes.
                        if (PaintedPreview) PetRiver.Bead.GetComponent<Renderer>().sharedMaterial =
                            PetRiver.Root.Find("Cairn").GetComponent<Renderer>().sharedMaterial;
                    }
                    // 留在溝裡的球都到高台上來（水要漲了）
                    foreach (var g in Trio.Groups)
                        if (!g.Active && g.M.Count > 0 && PetRiver.InTrench(g.Root.position, 0.5f))
                            PlaceGroup(g, PetRiver.W(new Vector3(PetRiver.LedgeB + 0.6f, PetRiver.LedgeY + 0.05f, -0.6f)));
                    Banner("珠子放回去了……瀑布流下來了。", 5f);
                }
                return true;
            }
            // 漂流木 → 斷橋
            if (logCarried < 0 && RiverCleared && BridgeBuilt < 4)
            {
                for (int i = 0; i < PetRiver.Logs.Count; i++)
                {
                    var lg = PetRiver.Logs[i];
                    if (lg == null || !lg.gameObject.activeSelf || PetPhys.FlatDist(pp, lg.position) > 1.2f) continue;
                    Prompt = "E 撿起漂流木"; promptAt = lg.position + Vector3.up * 0.7f;
                    if (free && input.Grab) { logCarried = i; Banner("拿去斷橋那邊。", 4f); }
                    return true;
                }
            }
            if (logCarried >= 0 && (PetPhys.FlatDist(pp, PetRedEarth.BridgeB) < 2.2f || PetPhys.FlatDist(pp, PetRedEarth.BridgeA) < 2.2f))
            {
                var at = PetPhys.FlatDist(pp, PetRedEarth.BridgeB) < 2.2f ? PetRedEarth.BridgeB : PetRedEarth.BridgeA;
                Prompt = "E 放下木頭"; promptAt = PetRedEarth.OnGround(at) + Vector3.up * 1.1f;
                if (free && input.Grab)
                {
                    PetRiver.Logs[logCarried].gameObject.SetActive(false);
                    logCarried = -1;
                    if (BridgeBuilt < PetRiver.BridgeParts.Count) PetRiver.BridgeParts[BridgeBuilt].SetActive(true);
                    BridgeBuilt++;
                    if (BridgeBuilt >= 4)
                    {
                        if (PetRiver.BridgeCol != null) PetRiver.BridgeCol.SetActive(true);
                        var broken = transform.Find("Map/BrokenBridge");
                        if (broken != null) broken.gameObject.SetActive(false);
                        Physics.SyncTransforms();
                        Banner("橋修好了！可以過河了。", 6f);
                    }
                    else Banner("橋多了一段……還要 " + (4 - BridgeBuilt) + " 根木頭。", 4f);
                }
                return true;
            }
            return false;
        }

        private void SetFoothold(PetRiver.Piece p)
        {
            bool solid = RiverCleared || RiverLit(p.At, p.Col.enabled ? -.12f : .05f);
            Toggle(p.Col, solid);
            if (p.Visual.activeSelf != solid) p.Visual.SetActive(solid);
        }

        private static void Toggle(Collider c, bool on) { if (c != null && c.enabled != on) c.enabled = on; }
    }
}
