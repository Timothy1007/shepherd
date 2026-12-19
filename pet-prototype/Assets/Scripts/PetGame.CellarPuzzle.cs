using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 守火窟的機關（使用者 2026-12-19：機關類、稍微難一點、用學過的東西解；引線一路燒過去，不要每次都吐火）。
    /// 重量：大球 3、中球 2、小球 1、沙罐 2。外觀在 FireCellar.fbx，位置在 PetRedEarth.Crevice.cs。
    ///
    /// 第一段（只有小球，開石門）
    /// 1. 油碗的引線沿西側往南到分岔口。石板平常擋住往門那條，火流進水罐熄掉（罐旁有焦痕）；熄了一會兒可以再點。
    /// 2. 西南角石窩的壓板要重 2：小球自己站上去太輕（會提示），要把北邊的沙罐抱過去放上去，石板才轉過去。
    /// 3. 往門那條燒到撐著配重的木棍 → 木棍燒斷、配重掉下來，繩子穿過滑輪把門閂往南拉開 → 石門打開。
    ///
    /// 第二段（Q 叫大家進來之後）
    /// 4. 東牆的高油碗要兩顆以上疊起來才點得到。它的引線中間有一截綁在木板上，被吊起來；中間的重壓板要重 3 才放下來。
    ///    疊三顆去點，壓板上沒有東西 → 火燒到斷掉的地方就熄。要拆開：大球（或兩顆、或沙罐加一顆）留在壓板上，其他疊起來去點。
    /// 5. 火走過那一截燒進火塘 → 火塘大亮、顏色回來 → 再順著線點亮兩盞柱燈 → 燒斷寶箱罩子的繩子，罩子倒下來，三顆疊起來開箱。
    /// </summary>
    public sealed partial class PetGame
    {
        public bool CellarFuseFizzled { get; private set; }   // 測試用：第一段至少熄在水罐過一次
        public bool CellarLiftFizzled { get; private set; }   // 測試用：第二段至少熄在斷掉的地方過一次
        public bool CellarCoverOff { get; private set; }
        public bool CarryingSandJar => jarCarried;

        private PetFuse fuseTrunk, fuseToWater, fuseToDoor, fuseHigh, fuseLift, fuseToHearth, fuseRing, fuseOnNow;
        private PetFireSpot oilCup, highCup, fuseFlame;
        private PetFireSpot[] cellarLamps;
        private Transform cellarPlate, cellarFlap, cellarStick, cellarWeight, sandJar, heavyPlate, liftPlank, chestCover;
        private Vector3 plateRest, flapRestPos, weightRest, sandJarRest, heavyRest, liftRest, coverRest, jarAt;
        private Quaternion flapRestRot, coverRestRot;
        private float flapAngle, flapK, liftK = 1f, restoreT = -1f, stickBurnT = -1f, weightDrop, weightSpeed, flameClock, coverT = -1f;
        private bool platePressed, heavyPressed, jarCarried, doorFuseDone, hearthFuseDone;
        private bool toldPlate, toldLight, toldHeavy, toldHeavyLight, toldRestore, toldHighCup;
        private Transform[] counterRope, liftRope;
        private Transform coverRope;

        private const float FuseSpeed = 1.3f;        // 公尺／秒：看得清火一路走過去，又不會等太久（主線約 6 m，約 4.5 秒）
        private const float FuseRestoreTime = 2.5f;  // 熄了多久油線可以再點
        private const float FlapTurnTime = 0.35f;
        private const float LiftMoveTime = 0.6f;
        private const float PlateReach = 0.5f, HeavyReach = 0.62f;
        private const int PlateNeeds = 2, HeavyNeeds = 3, JarWeight = 2;
        private static readonly int[] BallWeight = { 3, 2, 1 };   // 大、中、小
        private const float JarReach = 0.9f;         // 離沙罐多近可以抱
        private const float JarSnap = 0.9f;          // 放下的地方離壓板這麼近就直接放到壓板正中間（手機上不用對很準）
        private const float StickBurnTime = 0.9f;    // 火爬上木棍、燒斷
        private const float WeightFall = 1.25f;      // 配重掉多深：剛好把門閂拉開 BoltSlide（1.3 m）左右
        private const float CoverFallTime = 0.7f;

        private void SetupCellarPuzzle(Transform crevice)
        {
            var cellar = crevice.Find("FireCellar");
            if (cellar == null) return;
            foreach (var t in cellar.GetComponentsInChildren<Transform>())
            {
                switch (t.name)
                {
                    case "Plate": cellarPlate = t; break;
                    case "Flap": cellarFlap = t; break;
                    case "Stick": cellarStick = t; break;
                    case "Weight": cellarWeight = t; break;
                    case "SandJar": sandJar = t; break;
                    case "HeavyPlate": heavyPlate = t; break;
                    case "LiftPlank": liftPlank = t; break;
                    case "ChestCover": chestCover = t; break;
                }
            }
            if (cellarPlate == null || cellarFlap == null || cellarStick == null || cellarWeight == null
                || sandJar == null || heavyPlate == null || liftPlank == null || chestCover == null) return;
            plateRest = cellarPlate.position;
            flapRestPos = cellarFlap.position; flapRestRot = cellarFlap.rotation;
            weightRest = cellarWeight.position;
            sandJarRest = sandJar.position; jarAt = PetRedEarth.CaveSandJar;
            heavyRest = heavyPlate.position; liftRest = liftPlank.position;
            coverRest = chestCover.position; coverRestRot = chestCover.rotation;

            fuseTrunk = PetFuse.Lay(crevice, "FuseTrunk", PetRedEarth.FuseTrunkPath);
            fuseToWater = PetFuse.Lay(crevice, "FuseToWater", PetRedEarth.FuseWaterPath);
            fuseToDoor = PetFuse.Lay(crevice, "FuseToDoor", PetRedEarth.FuseDoorPath);
            fuseHigh = PetFuse.Lay(crevice, "FuseHigh", PetRedEarth.FuseHighPath);
            fuseLift = PetFuse.Lay(crevice, "FuseLift", PetRedEarth.FuseLiftPath);
            fuseToHearth = PetFuse.Lay(crevice, "FuseToHearth", PetRedEarth.FuseHearthPath);
            fuseRing = PetFuse.Lay(crevice, "FuseRing", PetRedEarth.FuseRingPath);
            // 石板模型擋在往門那條的入口；壓板壓著時轉到擋住水罐那條
            var j = PetRedEarth.CaveJunction;
            flapAngle = Vector3.SignedAngle(PetPhys.Flat(PetRedEarth.FuseDoorPath[1] - j), PetPhys.Flat(PetRedEarth.FuseWaterPath[1] - j), Vector3.up);

            oilCup = PetFire.CellarFire(crevice, PetRedEarth.CaveOilCup, 0.2f, 0.2f, false, 0f);
            oilCup.Type = PetFireSpot.Kind.Fuse; oilCup.Reach = 0.9f;
            fires.Add(oilCup);
            highCup = PetFire.CellarFire(crevice, PetRedEarth.CaveHighCup, PetRedEarth.CaveHighCupY + 0.12f, 0.2f, false, 0f);
            highCup.Type = PetFireSpot.Kind.Fuse; highCup.Reach = 1.0f; highCup.MinStack = 2;
            fires.Add(highCup);
            cellarLamps = new PetFireSpot[PetRedEarth.CaveLamps.Length];
            for (int i = 0; i < cellarLamps.Length; i++)
            {
                var at = PetRedEarth.InCrevice(PetRedEarth.CaveLamps[i].x, PetRedEarth.CaveLamps[i].y);
                cellarLamps[i] = PetFire.CellarFire(crevice, at, PetRedEarth.CaveLampY + 0.1f, 0.26f, false, 0f);
            }
            fuseFlame = PetFire.CellarFire(crevice, PetRedEarth.CaveOilCup, 0.12f, 0.24f, false, 0f);

            var ropeMat = PetArt.NoiseMat("CounterRope", new Color(0.5f, 0.38f, 0.24f), new Color(0.62f, 0.5f, 0.33f), 9f);
            Transform Rope() => PetRoom.Part(crevice, PrimitiveType.Cube, Vector3.zero, Vector3.one * 0.04f, ropeMat).transform;
            counterRope = new[] { Rope(), Rope(), Rope() };
            liftRope = new[] { Rope(), Rope() };
            coverRope = Rope();
            Stretch(coverRope, PetRedEarth.CaveCoverPeg, PetRedEarth.CaveCoverKnot);
            StepCellarParts(0f);
        }

        // ───────── 重量和壓板 ─────────

        private int WeightOn(Vector3 plate, float reach)
        {
            int total = 0;
            foreach (var g in Trio.Groups)
            {
                var p = g.Root.position;
                if (PetPhys.FlatDist(p, plate) > reach || Mathf.Abs(p.y - plate.y) > 0.6f) continue;
                foreach (int ball in g.M) total += BallWeight[Mathf.Clamp(ball, 0, BallWeight.Length - 1)];
                if (jarCarried && g == Trio.Active) total += JarWeight;
            }
            if (!jarCarried && PetPhys.FlatDist(jarAt, plate) < 0.35f) total += JarWeight;
            return total;
        }

        private void StepPlates()
        {
            int light = WeightOn(PetRedEarth.CavePlate, PlateReach);
            bool pressed = light >= PlateNeeds;
            if (pressed && !platePressed && !toldPlate && !doorFuseDone) { toldPlate = true; Banner("喀啦——遠處分岔口的石板轉過去了。", 4f); }
            if (light > 0 && !pressed && !toldLight && !doorFuseDone) { toldLight = true; Banner("壓板沉了一下又彈回來……一顆太輕了，要放點重的東西上去。", 5f); }
            platePressed = pressed;

            int heavy = WeightOn(PetRedEarth.CaveHeavyPlate, HeavyReach);
            bool heavyNow = heavy >= HeavyNeeds;
            if (heavyNow && !heavyPressed && !toldHeavy && !hearthFuseDone) { toldHeavy = true; Banner("咚——旁邊吊著的那截引線放下來了。", 4f); }
            if (heavy > 0 && !heavyNow && !toldHeavyLight && !hearthFuseDone) { toldHeavyLight = true; Banner("這塊壓板好大……動了一下，還不夠重。", 4f); }
            heavyPressed = heavyNow;
        }

        // ───────── 抱沙罐 ─────────

        /// <summary>洞裡的 E：抱起、放下沙罐；高油碗疊不夠時的提示。有提示就回傳 true。</summary>
        private bool StepCellarActs(Vector3 pp, bool press)
        {
            if (sandJar == null) return false;
            if (jarCarried)
            {
                Prompt = "E 放下沙罐";
                promptAt = pp + Vector3.up * (Trio.Height + 0.9f);
                if (press) PutJarDown(pp);
                return true;
            }
            if (PetPhys.FlatDist(pp, jarAt) < JarReach && Mathf.Abs(pp.y - jarAt.y) < 0.8f && !FireActing)
            {
                Prompt = "E 抱起沙罐";
                promptAt = jarAt + Vector3.up * 1.0f;
                if (press) jarCarried = true;
                return true;
            }
            if (!highCup.Lit && Trio.Active.M.Count < highCup.MinStack && PetPhys.FlatDist(pp, highCup.Pos) < 1.8f)
            {
                Prompt = "E 看看油碗";
                promptAt = highCup.FlameAt + Vector3.up * 0.5f;
                if (press)
                {
                    toldHighCup = true;
                    Banner("油碗好高……一顆搆不到，要兩顆以上疊起來才點得到。", 5f);
                }
                return true;
            }
            return false;
        }

        private void PutJarDown(Vector3 pp)
        {
            var fwd = PetPhys.Flat(Player.transform.forward);
            var spot = pp + (fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.forward) * 0.55f;
            foreach (var plate in new[] { PetRedEarth.CavePlate, PetRedEarth.CaveHeavyPlate })
                if (PetPhys.FlatDist(spot, plate) < JarSnap || PetPhys.FlatDist(pp, plate) < JarSnap) { spot = plate; break; }
            jarAt = new Vector3(spot.x, PetRedEarth.CreviceOrigin.y, spot.z);
            jarCarried = false;
        }

        /// <summary>離開洞（鑽縫、走石門）時手上的沙罐放在原地。</summary>
        private void DropCarriedJar()
        {
            if (!jarCarried) return;
            var pp = Player.transform.position;
            jarAt = new Vector3(pp.x, PetRedEarth.CreviceOrigin.y, pp.z);
            jarCarried = false;
        }

        // ───────── 每一幀 ─────────

        private void StepCellarPuzzle(float dt)
        {
            if (fuseTrunk == null || Trio == null) return;
            flameClock += dt;
            StepPlates();

            if (!doorFuseDone && oilCup.Lit && fuseOnNow == null && restoreT < 0f) Ignite(fuseTrunk);
            if (!hearthFuseDone && highCup.Lit && fuseOnNow == null && restoreT < 0f) Ignite(fuseHigh);
            if (fuseOnNow == fuseLift && liftK > 0.3f) FuseFizzle(fuseLift);   // 燒到一半木板被吊起來
            if (fuseOnNow != null && fuseOnNow.Step(FuseSpeed, dt)) FuseReachedEnd();
            if (fuseOnNow != null) MoveFuseFlame(fuseOnNow.PointAt(fuseOnNow.Burnt), dt);
            if (fuseOnNow == fuseRing) LightLampsAlongRing();
            foreach (var lamp in cellarLamps) lamp.Step(flameClock, dt);

            if (restoreT >= 0f && (restoreT -= dt) < 0f)
            {
                if (!doorFuseDone) { fuseTrunk.Restore(); fuseToWater.Restore(); oilCup.SetLit(false); }
                if (!hearthFuseDone && highCup.Lit) { fuseHigh.Restore(); fuseLift.Restore(); highCup.SetLit(false); }
                if (!toldRestore) { toldRestore = true; Banner("引線還浸著油，可以再點一次。", 4f); }
            }
            StepCounterweight(dt);
            StepCellarParts(dt);
        }

        private void Ignite(PetFuse fuse)
        {
            fuse.Ignite(); fuseOnNow = fuse;
            fuseFlame.SetLit(true);
        }

        private void FuseReachedEnd()
        {
            var done = fuseOnNow;
            fuseOnNow = null;
            if (done == fuseTrunk) { Ignite(flapK > 0.5f ? fuseToDoor : fuseToWater); return; }   // 火到分岔口那一刻，石板擋哪邊就走另一邊
            if (done == fuseHigh) { if (liftK < 0.1f) Ignite(fuseLift); else FuseFizzle(done); return; }
            if (done == fuseLift) { Ignite(fuseToHearth); return; }
            fuseFlame.SetLit(false);
            if (done == fuseToWater) FuseFizzle(done);
            else if (done == fuseToDoor)
            {
                stickBurnT = 0f;
                doorFuseDone = true;
                fires.Remove(oilCup);   // 解開了，油碗留著小火，不再給點
            }
            else if (done == fuseToHearth)
            {
                hearthFuseDone = true;
                fires.Remove(highCup);
                cellarHearth.SetLit(true);   // StepCellarColour 接著讓顏色回來
                if (!fires.Contains(cellarHearth)) fires.Add(cellarHearth);
                Ignite(fuseRing);
            }
            else if (done == fuseRing)
            {
                coverT = 0f;
                coverRope.gameObject.SetActive(false);
            }
        }

        private void FuseFizzle(PetFuse where)
        {
            fuseOnNow = null;
            fuseFlame.SetLit(false);
            if (where == fuseToWater)
            {
                Banner(CellarFuseFizzled ? "又流進水罐裡熄掉了。" : "嘶——火流進水罐裡熄了……分岔口那塊石板，剛好擋住往門那條。", 5f);
                CellarFuseFizzled = true;
            }
            else
            {
                Banner(CellarLiftFizzled ? "又熄在斷掉的地方了。" : "火燒到斷掉的地方就熄了……中間那一截被吊在上面。", 5f);
                CellarLiftFizzled = true;
            }
            restoreT = FuseRestoreTime;
        }

        private void LightLampsAlongRing()
        {
            var front = fuseRing.PointAt(fuseRing.Burnt);
            foreach (var lamp in cellarLamps)
                if (!lamp.Lit && PetPhys.FlatDist(front, lamp.Pos) < 0.25f) lamp.SetLit(true);
        }

        private void MoveFuseFlame(Vector3 p, float dt)
        {
            if (fuseFlame.Flame != null) fuseFlame.Flame.position = p + Vector3.up * (0.12f - 0.24f * 0.38f);
            if (fuseFlame.Light != null) fuseFlame.Light.transform.position = p + Vector3.up * 0.42f;
            fuseFlame.Step(flameClock, dt);
            if (Random.value < dt * 40f) EmitOne(p + Vector3.up * 0.08f, new Vector3(Random.Range(-.4f, .4f), Random.Range(.6f, 1.4f), Random.Range(-.4f, .4f)), 0.4f, 0.05f);
        }

        /// <summary>會動的零件：石板、壓板、沙罐、吊起來的那截、寶箱罩子、繩子。</summary>
        private void StepCellarParts(float dt)
        {
            flapK = Mathf.MoveTowards(flapK, platePressed ? 1f : 0f, dt / FlapTurnTime);
            cellarFlap.SetPositionAndRotation(flapRestPos, flapRestRot);
            cellarFlap.RotateAround(PetRedEarth.CaveJunction, Vector3.up, flapAngle * Mathf.SmoothStep(0f, 1f, flapK));
            cellarPlate.position = plateRest + Vector3.down * (platePressed ? 0.05f : 0f);
            heavyPlate.position = heavyRest + Vector3.down * (heavyPressed ? 0.06f : 0f);

            // 沙罐：抱著就頂在最上面那顆的頭上
            var jarGround = jarCarried ? Player.transform.position + Vector3.up * (Trio.Height + 0.02f) : jarAt + PlateLift(jarAt);
            sandJar.position = sandJarRest + (jarGround - PetRedEarth.CaveSandJar);

            liftK = Mathf.MoveTowards(liftK, heavyPressed || hearthFuseDone ? 0f : 1f, dt / LiftMoveTime);
            var raise = Vector3.up * (PetRedEarth.LiftRaise * Mathf.SmoothStep(0f, 1f, liftK));
            liftPlank.position = liftRest + raise;
            fuseLift.Root.position = raise;   // 引線的段落是世界座標，根物件只要跟著抬高
            var ends = PetRedEarth.FuseLiftPath;
            for (int i = 0; i < 2; i++) Stretch(liftRope[i], ends[i] + raise, new Vector3(ends[i].x, PetRedEarth.CreviceOrigin.y + 1.5f, ends[i].z));

            if (coverT >= 0f && coverT < CoverFallTime)
            {
                // 罩子往西南倒下、落到岩架前面的地上
                coverT = Mathf.Min(CoverFallTime, coverT + dt);
                float k = coverT / CoverFallTime;
                float fall = k * k;
                chestCover.SetPositionAndRotation(coverRest, coverRestRot);
                var pivot = PetRedEarth.CaveChestSpot + new Vector3(-0.45f, 0f, -0.45f);
                chestCover.RotateAround(pivot, new Vector3(1f, 0f, -1f).normalized, -95f * fall);
                chestCover.position += Vector3.down * (1.35f * fall);
                if (coverT >= CoverFallTime)
                {
                    CellarCoverOff = true;
                    if (creviceChest != null && !chests.Contains(creviceChest)) chests.Add(creviceChest);
                    Banner("罩子倒下來了！岩架上的寶箱露出來了。", 5f);
                }
            }
        }

        private static Vector3 PlateLift(Vector3 at)
        {
            foreach (var plate in new[] { PetRedEarth.CavePlate, PetRedEarth.CaveHeavyPlate })
                if (PetPhys.FlatDist(at, plate) < 0.1f) return Vector3.up * 0.06f;
            return Vector3.zero;
        }

        private void StepCounterweight(float dt)
        {
            if (stickBurnT >= 0f && cellarStick.gameObject.activeSelf)
            {
                // 火沿著木棍往上爬，燒到頂木棍就斷
                stickBurnT += dt;
                float k = Mathf.Clamp01(stickBurnT / StickBurnTime);
                fuseFlame.SetLit(true);
                MoveFuseFlame(PetRedEarth.CaveWeightSpot + Vector3.up * (k * 1.2f), dt);
                if (k >= 1f)
                {
                    cellarStick.gameObject.SetActive(false);
                    fuseFlame.SetLit(false);
                    weightSpeed = 0f;
                    Banner("木棍燒斷了！配重石掉下去，繩子把門閂拉開了——", 5f);
                }
            }
            if (!cellarStick.gameObject.activeSelf && weightDrop < WeightFall)
            {
                weightSpeed += 9.8f * dt;
                weightDrop = Mathf.Min(WeightFall, weightDrop + weightSpeed * dt);
                cellarWeight.position = weightRest + Vector3.down * weightDrop;
                if (weightDrop >= WeightFall) CreviceGateOpen = true;
            }
            StepCounterRope();
        }

        /// <summary>配重 → 高滑輪 → 低滑輪 → 門閂的繩子，跟著配重和門閂動。</summary>
        private void StepCounterRope()
        {
            if (counterRope == null) return;
            var top = PetRedEarth.CaveWeightSpot + Vector3.up * (PetRedEarth.CaveWeightY + 0.14f - weightDrop);
            var boltEnd = PetRedEarth.CaveBoltSouthEnd + (caveBolt != null ? caveBolt.position - caveBoltShut : Vector3.zero);
            Stretch(counterRope[0], top, PetRedEarth.CavePulleyHigh);
            Stretch(counterRope[1], PetRedEarth.CavePulleyHigh, PetRedEarth.CavePulleyLow);
            Stretch(counterRope[2], PetRedEarth.CavePulleyLow, boltEnd);
        }

        private static void Stretch(Transform rope, Vector3 a, Vector3 b)
        {
            var d = b - a;
            rope.position = (a + b) * 0.5f;
            rope.rotation = Quaternion.LookRotation(d.sqrMagnitude > 1e-6f ? d : Vector3.forward);
            rope.localScale = new Vector3(0.035f, 0.035f, Mathf.Max(0.01f, d.magnitude));
        }
    }
}
