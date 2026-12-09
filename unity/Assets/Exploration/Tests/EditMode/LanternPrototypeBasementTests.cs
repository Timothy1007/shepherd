using System.Linq;
using NUnit.Framework;
using Shepherd.Exploration;
using Shepherd.Exploration.Lantern;
using UnityEngine;

namespace Shepherd.Exploration.Tests
{
    /// <summary>
    /// 地下室：艾琳的秘密研究室（使用者 2026-12-09）。活板門（成年才搬得動米袋）、樓梯、只存在於黑暗中的橋、
    /// 掉進坑裡爬回來、研究桌（地圖、筆記、合照、檯燈＝回溯點）、看完地圖後出現的失序體（暗處靠近、燈照退開、碰到＝失序）。
    /// 類別名稱以 LanternPrototype 開頭，跟著提燈原型的篩選一起跑。
    /// </summary>
    public sealed class LanternPrototypeBasementTests
    {
        private const float Dt = 1f / 30f;
        private GameObject root;

        [TearDown]
        public void TearDown()
        {
            if (root != null)
            {
                var qa = root.GetComponent<LanternPrototypeQA>();
                if (qa != null) qa.Shutdown();
                Object.DestroyImmediate(root);
            }
            root = null;
            LanternReveal.Clear();
        }

        private LanternPrototypeQA NewQa()
        {
            root = new GameObject("BasementTest");
            var qa = root.AddComponent<LanternPrototypeQA>();
            qa.EnergyEnabled = false;   // 走很多路：不讓燈耗盡
            qa.ErasureEnabled = false;
            qa.Setup(false);
            qa.Step(Dt, ExploreInput.None);
            return qa;
        }

        private static void Settle(LanternPrototypeQA qa, int n = 45) { for (int i = 0; i < n; i++) qa.Step(Dt, ExploreInput.None); }

        private static void Press(LanternPrototypeQA qa)
        {
            qa.Step(Dt, ExploreInput.None, LanternActionInput.None);
            qa.Step(Dt, ExploreInput.None, new LanternActionInput { Interact = true });
            qa.Step(Dt, ExploreInput.None, LanternActionInput.None);
        }

        private static void Aim(LanternPrototypeQA qa, Vector3 point)
        {
            var d = point - qa.Player.EyePosition;
            qa.Player.Teleport(qa.Player.transform.position, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
        }

        private static void Face(LanternPrototypeQA qa, Vector3 target, Vector3 feet)
        {
            qa.Player.Teleport(feet, 0f, 0f);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
            qa.Step(Dt, ExploreInput.None);
            Aim(qa, target);
        }

        private static bool WalkTo(LanternPrototypeQA qa, Vector3 target, int maxFrames = 500, float tolerance = 0.3f)
        {
            var p = qa.Player;
            for (int i = 0; i < maxFrames; i++)
            {
                var d = target - p.transform.position;
                d.y = 0f;
                if (d.magnitude < tolerance) return true;
                float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                float look = Mathf.Clamp(Mathf.DeltaAngle(p.Yaw, want), -20f, 20f) / (FirstPersonController.LookSensitivity * p.LookScale);
                qa.Step(Dt, new ExploreInput { Move = new Vector2(0f, 1f), Look = new Vector2(look, 0f) });
            }
            return false;
        }

        private static Vector3 Center(Component c) => c.GetComponentInChildren<Collider>().bounds.center;

        [Test]
public void Hatch_StuckUntilAdult_ThenOpens_FlushWhenClosed_StairsLeadDownAndBackUp()
        {
            var qa = NewQa();
            var b = qa.Basement;
            Assert.IsNotNull(b, "正式房子有地下室");
            Assert.AreEqual(0, qa.HatchState, "一開始木板蓋著（從沒打開過）");
            Assert.Greater(b.North.size.x * b.North.size.z + b.South.size.x * b.South.size.z + b.Research.size.x * b.Research.size.z, 110f, "地下室：廚房＋客廳＋改衣店底下");
            var stand = new Vector3(b.HatchHole.center.x, 0.05f, b.HatchHole.min.z - 0.9f);
            var lidTop = new Vector3(b.HatchHole.center.x, 0.03f, b.HatchHole.min.z + 0.5f);
            // 蓋著時是平的地板：走得過去。
            qa.Player.Teleport(new Vector3(b.HatchHole.center.x, 0.05f, b.HatchHole.min.z - 0.6f), 0f, 0f);
            Settle(qa, 5);
            Assert.IsTrue(WalkTo(qa, new Vector3(b.HatchHole.center.x, 0f, b.HatchHole.center.z), 200), "蓋著的木板上走得過去");
            Assert.Greater(qa.Player.transform.position.y, -0.05f, "沒有掉下去");
            Face(qa, lidTop, stand);
            Assert.AreSame(b.Hatch, qa.Actions.Aimed, "對著地上的木板（實際：" + qa.Actions.Aimed + "）");
            StringAssert.Contains("掀不開", qa.Actions.Prompt, "幼年掀不開");
            Press(qa); Settle(qa, 40);
            Assert.AreEqual(0, qa.HatchState);
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Teen);
            Settle(qa, 30);
            Face(qa, lidTop, stand);
            StringAssert.Contains("掀不開", qa.Actions.Prompt, "青春期也掀不開");
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            Settle(qa, 30);
            Face(qa, lidTop, stand);
            StringAssert.Contains("掀開", qa.Actions.Prompt);
            Press(qa); Settle(qa, 40);
            Assert.AreEqual(2, qa.HatchState, "成年：木板掀開了");
            Assert.IsTrue(qa.World.Events.Has("opened:kitchen.basementHatch"));
            Assert.IsTrue(b.HatchLight.enabled, "洞口灑下一點光");
            // 蓋回去、再掀開（之後誰都可以）。
            Face(qa, b.HatchLid.GetComponentInChildren<Collider>().bounds.center, new Vector3(b.HatchHole.max.x + 0.55f, 0.05f, b.HatchHole.center.z));
            StringAssert.Contains("蓋回去", qa.Actions.Prompt, "開著時可以蓋回去（實際：" + qa.Actions.Aimed + "）");
            Press(qa); Settle(qa, 40);
            Assert.AreEqual(1, qa.HatchState, "蓋回去了");
            Assert.IsFalse(b.HatchLight.enabled);
            Face(qa, lidTop, stand);
            StringAssert.Contains("掀開", qa.Actions.Prompt);
            Press(qa); Settle(qa, 40);
            Assert.AreEqual(2, qa.HatchState, "再掀開");
            // 走下樓梯。
            qa.Player.Teleport(stand, 0f, 0f);
            Settle(qa, 5);
            Assert.IsTrue(WalkTo(qa, new Vector3(b.StairBottom.x, 0f, b.StairBottom.z + 0.2f), 400), "走得下去（停在 " + qa.Player.transform.position + "）");
            Assert.IsTrue(WalkTo(qa, new Vector3(b.StairBottom.x + 1.2f, 0f, b.StairBottom.z), 200), "從樓梯下來走到旁邊（停在 " + qa.Player.transform.position + "）");
            Settle(qa, 20);
            Assert.AreEqual(b.FloorY, qa.Player.transform.position.y, 0.3f, "到了地下室的地板");
            Assert.IsTrue(qa.InBasement(qa.Player.transform.position));
            // 走回上來。
            Assert.IsTrue(WalkTo(qa, new Vector3(b.StairBottom.x, 0f, b.StairBottom.z + 0.25f), 200), "走回樓梯口");
            Assert.IsTrue(WalkTo(qa, stand, 500), "爬得上來（停在 " + qa.Player.transform.position + "）");
            Settle(qa, 10);
            Assert.Greater(qa.Player.transform.position.y, -0.1f, "回到廚房");
        }

        [Test]
        public void Bridge_OnlyExistsInDark_WalkAcrossWithLanternOff_FallWithLanternOn_ClimbBack()
        {
            var qa = NewQa();
            var b = qa.Basement;
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            qa.DebugOpenHatch();
            qa.Player.Teleport(b.NorthLedge + Vector3.up * 0.05f, 180f, 0f);
            qa.Rig.SetOn(false);
            Settle(qa, 20);
            Assert.IsTrue(b.Bridge.All(x => x.Present), "燈關著：橋在");
            qa.Rig.SetOn(true);
            Aim(qa, b.Bridge[0].Solid.bounds.center);
            Settle(qa, 20);
            Aim(qa, b.Bridge[0].Solid.bounds.center);
            Settle(qa, 10);
            Assert.IsFalse(b.Bridge[0].Present, "燈照到：靠近的那一段不見了");
            // 關燈走過去。
            qa.Rig.SetOn(false);
            Settle(qa, 25);
            Assert.IsTrue(b.Bridge.All(x => x.Present), "燈關掉：橋回來了");
            Assert.IsTrue(WalkTo(qa, b.SouthLedge, 300), "暗處走得過橋（停在 " + qa.Player.transform.position + "）");
            Settle(qa, 10);
            Assert.AreEqual(b.FloorY, qa.Player.transform.position.y, 0.2f, "在對面的地板上");
            Assert.AreEqual(0, qa.BasementFalls);
            // 開著燈往回走：橋不見了，掉進坑裡、爬回最後站穩的那一邊（南邊），過不去。
            qa.Rig.SetOn(true);
            Settle(qa, 10);
            bool reached = WalkTo(qa, b.NorthLedge, 120);
            Settle(qa, 30);
            Assert.IsFalse(reached, "開著燈走不過去");
            Assert.GreaterOrEqual(qa.BasementFalls, 1, "開著燈走上去：掉下去了");
            Assert.AreEqual(b.FloorY, qa.Player.transform.position.y, 0.3f, "爬回坑邊");
            Assert.Less(qa.Player.transform.position.z, b.Trench.min.z, "回到剛才站穩的南邊");
            // 站在橋上才開燈：先晃一下（不會馬上掉），撐不住才掉下去。
            int falls = qa.BasementFalls;
            qa.Rig.SetOn(false);
            Settle(qa, 25);   // 橋回來
            falls = qa.BasementFalls;
            qa.Player.Teleport(new Vector3(b.NorthLedge.x, b.FloorY + 0.05f, b.Trench.center.z), 0f, 0f);
            Settle(qa, 15);
            Assert.AreEqual(falls, qa.BasementFalls, "暗處站在橋上：穩穩的");
            qa.Rig.SetOn(true);
            Settle(qa, 12);
            Assert.AreEqual(falls, qa.BasementFalls, "剛開燈：還撐著（不穩）");
            Assert.IsTrue(b.Bridge.Any(x => x.Buffering), "腳下那一段在晃");
            Settle(qa, 60);
            Assert.AreEqual(falls + 1, qa.BasementFalls, "撐不住：掉下去了");
        }

        [Test]
        public void Bridge_PlacedLanternFarAway_StillExists()
        {
            var qa = NewQa();
            var b = qa.Basement;
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            qa.DebugOpenHatch();
            qa.Player.Teleport(b.NorthLedge + new Vector3(0f, 0.05f, 4.0f), 180f, 0f);
            qa.Rig.SetOn(true);
            Settle(qa, 20);
            Assert.IsTrue(b.Bridge.All(x => x.Present), "燈在離坑四公尺的地方：照不到橋，橋還在");
        }

        [Test]
        public void ResearchDesk_LampIsCheckpoint_MapSummonsBlank_DarkApproaches_LightRepels()
        {
            var qa = NewQa();
            var b = qa.Basement;
            qa.DebugSetAge(LanternPrototypeQA.MemoryAge.Adult);
            qa.DebugOpenHatch();
            Assert.IsNotNull(b.Map); Assert.IsNotNull(b.Notes); Assert.IsNotNull(b.Photo);
            Assert.IsFalse(qa.BlankPosition.HasValue, "還沒看地圖：沒有失序體");
            var desk = new Vector3(132.0f, b.FloorY + 0.05f, b.Research.min.z + 1.3f);
            Face(qa, Center(b.DeskLamp), desk);
            Assert.AreSame(b.DeskLamp, qa.Actions.Aimed, "對著檯燈（實際：" + qa.Actions.Aimed + "）");
            Press(qa);
            Assert.IsTrue(b.DeskLampOn && b.DeskLight.enabled, "檯燈亮了");
            Assert.IsTrue(qa.Checkpoints.Any(c => c.Label == "艾琳的檯燈"), "檯燈旁成了回溯點");
            Face(qa, Center(b.Map), desk);
            Assert.AreSame(b.Map, qa.Actions.Aimed, "對著牆上的地圖（實際：" + qa.Actions.Aimed + "）");
            Press(qa);
            Assert.IsNotNull(qa.Inspecting, "近看地圖");
            Press(qa);
            Assert.IsNull(qa.Inspecting);
            Settle(qa, 3);
            Assert.IsTrue(qa.BlankActive, "看完地圖：失序體出現了");
            // 站在坑的南邊、燈關著：它飄過來碰到人。
            qa.Player.Teleport(b.SouthLedge + Vector3.up * 0.05f, 0f, 0f);
            qa.Rig.SetOn(false);
            float d0 = Vector3.Distance(qa.BlankPosition.Value, qa.Player.transform.position);
            Settle(qa, 30);
            Assert.Less(Vector3.Distance(qa.BlankPosition.Value, qa.Player.transform.position), d0, "暗處：朝玩家飄過來");
            for (int i = 0; i < 900 && qa.BlankTouches == 0; i++) qa.Step(Dt, ExploreInput.None);
            Assert.AreEqual(1, qa.BlankTouches, "碰到了");
            Assert.AreEqual(2, qa.BlankState, "碰到之後散掉");
            // 等它重新聚起來，開燈對著它：退開、散掉。
            for (int i = 0; i < 400 && qa.BlankState != 1; i++) qa.Step(Dt, ExploreInput.None);
            Assert.AreEqual(1, qa.BlankState, "重新聚起來");
            for (int i = 0; i < 600 && Vector3.Distance(qa.BlankPosition.Value, qa.Player.transform.position + Vector3.up) > 3.2f; i++) qa.Step(Dt, ExploreInput.None);
            qa.Rig.SetOn(true);
            int touches = qa.BlankTouches;
            for (int i = 0; i < 90 && qa.BlankState == 1; i++) { Aim(qa, qa.BlankPosition.Value); qa.Step(Dt, ExploreInput.None); }
            Assert.AreEqual(2, qa.BlankState, "被燈照久了：散掉");
            Assert.AreEqual(touches, qa.BlankTouches, "照著它就碰不到人");
        }
    }
}
