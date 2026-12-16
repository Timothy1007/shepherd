using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    public sealed partial class PetGame
    {
        public bool RiverOn { get; private set; }
        public bool RiverCleared { get; private set; }
        public bool SluiceOpen { get; private set; }
        /// <summary>修好的橋有幾段（0～4）。</summary>
        public int BridgeBuilt { get; private set; }
        public bool LogCarried => logCarried >= 0;
        /// <summary>0＝在深溝外 → 1＝在深溝裡（暗）。</summary>
        public float RiverDarkK => riverDarkW;
        private float riverVoidR, riverClearT = -1f, slabY = 1.3f, wetCool, riverDarkW, riverBasePitch;
        private float baseYaw;
        private int logCarried = -1;
        private Vector3 riverSafe;
        private bool sluiceLatched, firstSpring;
        private bool toldFord, toldPlate, toldDark, toldEnter, toldLogs, toldNoCross, toldPuddle, toldBank;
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
            return big < 0.01f ? 0f : (1.15f + 1.65f * big) * Mathf.Min(1.14f,Trio.LightRangeScale);
        }

        /// <summary>赤土高原建好之後：深溝裡的火堆、火把，下游的水（先藏起來），打開灰色的河。</summary>
        private void SetupRiver()
        {
            var map = transform.Find("Map");
            if (map == null || PetRiver.Root == null) return;
            RiverOn = true;
            riverFires.Clear();
            riverFires.Add(PetFire.Torch(map, PetRiver.W(PetRiver.Route[PetRiver.Low]+new Vector3(.14f,0,.73f)),false));
            riverFires.Add(PetFire.Torch(map, PetRiver.W(PetRiver.Route[PetRiver.High]+new Vector3(.35f,0,-.69f)),false));
            riverFires.Add(PetFire.Campfire(map,PetRiver.W(12.6f,0,1.67f)));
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
            riverBasePitch = Rig.Pitch; baseYaw = Rig.Yaw;
            riverSafe = PetRiver.W(PetRiver.Route[0]);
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
            // Follow the channel heading. Do not rotate the controls on every sideways step.
            float inside=Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.9f,2.5f,lp.x)) *
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(4.15f,2.85f,Mathf.Abs(lp.z))) *
                Mathf.InverseLerp(PetRiver.Length+1,PetRiver.Length,lp.x);
            Rig.RiverView=Mathf.MoveTowards(Rig.RiverView,inside,dt*1.32f);
            float view=Mathf.SmoothStep(0,1,Rig.RiverView);
            Rig.RiverClimb=Mathf.SmoothStep(0,1,Mathf.InverseLerp(PetRiver.PoolA-4,PetRiver.PoolA+1,lp.x));
            float overhead=Mathf.SmoothStep(0,1,Mathf.InverseLerp(5,1.8f,Mathf.Abs(lp.x-PetRiver.DoorX)));
            Rig.Yaw=Mathf.LerpAngle(baseYaw,PetRiver.Yaw+90,view);
            Rig.Pitch=Mathf.Lerp(riverBasePitch,Mathf.Lerp(24,45,overhead)-5*Rig.RiverClimb,view);
            PetRiver.ClearSight(lp.x,view);
            if (!toldBank && !RiverCleared && PetPhys.FlatDist(pp, PetMural.Hearth) < 1.65f) { toldBank = true; Banner("要去河道的話，可以先在壁畫前的營火補滿火。", 6f); }
            if (!toldEnter && want > 0.01f) { toldEnter = true; Banner("河道裡……顏色都不見了。光照到的地方，才是原來的樣子。", 7f); }

            // 舊水壩：雙菱需兩顆，單菱需一顆。壓到底才開閘。
            int PlateLoad(Vector3 plate)
            {
                int weight = 0;
                foreach (var g in Trio.Groups)
                {
                    if (g.M.Count == 0) continue;
                    var gl = PetRiver.Lc(g.Active ? pp : g.Root.position);
                    if (PetPhys.FlatDist(gl, plate) < .69f && gl.y >= -.08f && gl.y <= .27f)
                        weight += g.M.Count;
                }
                return weight;
            }
            bool inDoor = false;
            foreach (var g in Trio.Groups)
            {
                if (g.M.Count == 0) continue;
                var gl = PetRiver.Lc(g.Active ? pp : g.Root.position);
                if (Mathf.Abs(gl.x - PetRiver.DoorX) < 0.9f && Mathf.Abs(gl.z) < PetRiver.DoorHalf + 0.3f && gl.y < 2f) inDoor = true;
            }
            bool near = PetRiver.Presses[0].Step(dt, PlateLoad(PetRiver.PlateA), sluiceLatched);
            bool far = PetRiver.Presses[1].Step(dt, PlateLoad(PetRiver.PlateB), sluiceLatched);
            if (!sluiceLatched && near && far)
            {
                sluiceLatched = true;
                Banner("水閘已鎖住。按 Q 召回同伴，帶著火爬上瀑布。", 6f);
            }
            bool pressed = near || far || sluiceLatched;
            SluiceOpen = pressed || RiverCleared || (SluiceOpen && inDoor);
            slabY = Mathf.MoveTowards(slabY, SluiceOpen ? -1.35f : 1.3f, dt * (SluiceOpen ? 4f : 2.5f));
            if (PetRiver.Slab != null && Mathf.Abs(PetRiver.Slab.localPosition.y - slabY) > 1e-4f) { PetRiver.Slab.localPosition = new Vector3(PetRiver.DoorX, slabY, 0f); Physics.SyncTransforms(); }
            Toggle(PetRiver.SlabCol, slabY > -1.15f);   // 完全降下去就不擋路
            if (!toldPlate && inTrench && PetPhys.FlatDist(lp, PetRiver.PlateA) < 3f && RiverLit(PetRiver.W(PetRiver.PlateA)))
            { toldPlate = true; Banner("雙菱石盤要兩顆球。站上去按 F，讓小球穿過水閘，壓住另一座石盤。", 8f); }
            if (!toldDark && inTrench && lp.x > 2f && Trio.GroupFire(Trio.Active) == 0) { toldDark = true; Banner("帶火落地，石頭才會恢復顏色。水閘旁可以補火。", 5f); }

            int site=PetRiver.Site(lp);
            bool grounded=!InFlight && Player.Controller.isGrounded;
            bool low=riverFires[0].Lit;
            if(low && !firstSpring)
            {
                firstSpring=true;
                Banner("潭底透出青色，岩壁上浮出了新的落腳處。繼續往泉眼跳。",6f);
            }
            if(!RiverCleared && low && riverFires[1].Lit)
            {
                RiverCleared=true;
                riverClearT=0;
                Banner("兩道火光在泉眼相遇了……等水落下，再跳回東岸。",7f);
            }
            if(grounded && site>=0 && (!RiverCleared || site>=PetRiver.High))
            {
                riverSafe=PetRiver.W(PetRiver.Route[site]);
            }
            if(!RiverCleared && grounded && inTrench && lp.x>8 && lp.x<PetRiver.PoolA-.25f && lp.y>=-.07f && Mathf.Abs(lp.z-PetRiver.FordLine(lp.x))<1.8f)
                riverSafe=pp;
            PetRiver.ShowClimb(lp.y,grounded && Trio.GroupFire(Trio.Active)>0?site:-1,low,RiverCleared,dt);
            if ((lp - new Vector3(22,0,0)).sqrMagnitude<1250 || (RiverCleared && riverClearT<10)) PetRiver.Flow(Clock,riverClearT,low);
            wetCool=Mathf.Max(0,wetCool-dt);
            bool pool=inTrench && (PetRiver.InDeep(lp.x) || PetRiver.Ford(lp.x)>.33f) && lp.y<PetRiver.WaterY+.025f;
            if(!toldFord && lp.x>14 && inTrench && !RiverCleared)
            {
                toldFord=true;
                Banner("讓火光照著腳下。紅土能走，泛白的水紋要繞開。",6f);
            }
            PetRiver.WakeFlowers(lp,Trio.GroupFire(Trio.Active)>0,RiverCleared,dt);
            bool puddle=!RiverCleared && PetRiver.InPuddle(pp);
            bool wet=pool || puddle || (RiverCleared && ((inTrench && lp.y<1.09f && riverClearT>1.7f+(PetRiver.Length-lp.x)*.25f) ||
                (riverClearT>12 && InStream(pp))));
            if(!InFlight && wet && wetCool<=0)
            {
                wetCool=.45f;
                aimingLeap=false;
                if(puddle && !toldPuddle){toldPuddle=true;Banner("灰色的水也會讓陶土變軟。",4f);}
                if(RiverCleared && !toldNoCross){toldNoCross=true;Banner("河水回來了，得把橋修好。",4f);}
                if(RiverCleared && PetRiver.Lc(riverSafe).y<1.15f && inTrench)
                    riverSafe=PetRiver.W(PetRiver.Route[PetRiver.High]);
                Player.Teleport(riverSafe+Vector3.up*.065f,PetRiver.Yaw+90f);
                Noise("噗通",riverSafe+Vector3.up*.7f);
            }
            if(grounded && !wet && !inTrench) riverSafe=pp;
            foreach(var g in Trio.Groups)
                if(!g.Active && g.M.Count>0 && PetRiver.InTrench(g.Root.position) &&
                   PetRiver.Lc(g.Root.position).y<PetRiver.WaterY)
                    PlaceGroup(g,PetRiver.W(PetRiver.Route[0])+Vector3.up*.1f);
            var head=pp+Vector3.up*(Trio.Height+.45f+.06f*Mathf.Sin(Clock*3));
            if (logCarried >= 0) { var lg = PetRiver.Logs[logCarried]; lg.position = Vector3.Lerp(lg.position, head + Vector3.up * 0.05f, dt * 10f); lg.rotation = Quaternion.Slerp(lg.rotation, Quaternion.Euler(0f, Player.transform.eulerAngles.y + 90f, 0f), dt * 8f); }

            // 瀑布落水後，色彩沿河傳到下游。
            if (riverClearT >= 0f)
            {
                float was = riverClearT; riverClearT += dt;
                riverVoidR=PetRiver.VoidR*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(11f,16f,riverClearT)));
                for(int i=0;i<streams.Count;i++)
                {
                    float fill=Mathf.SmoothStep(0,1,Mathf.InverseLerp(11.7f+i*.85f,13.2f+i*.85f,riverClearT));
                    if(fill<=0) continue;
                    var stream=streams[i]; stream.gameObject.SetActive(true);
                    var pos=stream.position; pos.y=Mathf.Lerp(StreamY-.8f,PaintedPreview?PetRiver.Origin.y+PetRiver.FloodY:StreamY,fill);
                    stream.position=pos;
                }
                if(was<12 && riverClearT>=12) PetRiver.PuddleRoot.SetActive(false);
                if (was < 11f && riverClearT >= 11f)
                {
                    // Two spans settle with the current. Only the nearest bank logs need hauling.
                    foreach (int i in new[] { 0, 3 }) PetRiver.Logs[i].gameObject.SetActive(true);
                    while (BridgeBuilt < 2) PetRiver.BridgeParts[BridgeBuilt++].SetActive(true);
                }
                if (was < 14f && riverClearT >= 14f && !toldLogs) { toldLogs = true; Banner("水流把漂流木沖到了東岸。帶它們回去修橋吧。", 7f); }
            }
        }

        private int RecallInValley()
        {
            var p=PetRiver.Lc(Player.transform.position);
            if(!sluiceLatched || !RiverOn || !PetRiver.InTrench(Player.transform.position) ||
                p.x<8 || p.x>14 || Trio.Busy) return Trio.CallAll();
            int recalled=0;
            foreach(var g in new List<PetTrio.Group>(Trio.Groups))
            {
                if(g.Active || g.M.Count==0 || g.Lost) continue;
                var q=PetRiver.Lc(g.Root.position);
                if(q.x<8 || q.x>14 || Mathf.Abs(q.z)>PetRiver.HalfW) continue;
                float dir=Mathf.Sign(p.x-q.x);
                if((p.x-PetRiver.DoorX)*(q.x-PetRiver.DoorX)<0)
                    Trio.Merge(g,PetRiver.W(11-dir*.9f,.32f,0),PetRiver.W(11+dir*.9f,.32f,0));
                else Trio.Merge(g);
                recalled++;
            }
            return recalled+Trio.CallAll();
        }

        private static void PlaceGroup(PetTrio.Group g, Vector3 at)
        {
            if (g.CC != null) g.CC.enabled = false;
            g.Root.position = at;
            if (g.CC != null) g.CC.enabled = true;
        }

        /// <summary>E 的提示：漂流木、修橋。回傳 true＝這一幀的提示已經用掉。</summary>
        private bool StepRiverActs(PetInput input, bool free)
        {
            if (!RiverOn || Trio == null) return false;
            free = free && !FireActing;
            var pp = Player.transform.position;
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

        private static void Toggle(Collider c, bool on) { if (c != null && c.enabled != on) c.enabled = on; }
    }
}
