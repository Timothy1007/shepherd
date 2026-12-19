using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    // 02 斷崖小徑的小副本：鑽縫 → 拉門閂 → 從石門出去 → Q 叫另外兩顆跳下來 → 三顆一起開寶箱。
    public sealed class CreviceTests
    {
        static void Run(PetGame game, float seconds, PetInput input = default)
        {
            int frames = Mathf.CeilToInt(seconds * 30f);
            for (int i = 0; i < frames; i++) game.Step(1f / 30f, i == 0 ? input : default);
        }

        static void Press(PetGame game) => Run(game, 1.2f, new PetInput { Grab = true });

        static void Put(PetGame game, Vector3 at)
        {
            game.Player.Teleport(at + Vector3.up * .05f, 180f);
            Run(game, .8f);
        }

        [Test]
        public void EntranceSitsOnMiddleShelfAndGateOnPlains()
        {
            var vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;   // 小副本只蓋在斷崖小徑的地形上
            try
            {
                Assert.AreEqual(4.8f, PetRedEarth.OnGround(PetRedEarth.CreviceCrack).y, .3f);
                Assert.AreEqual(0f, PetRedEarth.OnGround(PetRedEarth.CreviceGate).y, .3f);
                // 洞穴蓋在地底：鏡頭（玩家上方約 20 m）看不到上面的地面
                Assert.Less(PetRedEarth.CreviceOrigin.y + 25f, PetRedEarth.Height(PetRedEarth.CreviceOrigin));
            }
            finally { PetGame.VistaPreview = vista; }
        }

        [Test]
        public void SwitchingToBallOnMapLeavesCaveDarkness()
        {
            void Preview(PetGame _) { }
            PetGame.LandscapeReady += Preview;
            var vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            PetGame game = null;
            try
            {
                game = PetGame.CreateRedEarth(false);
                if (game.VistaPlaying) game.SkipVista();
                Assert.IsTrue(game.Trio.SplitNext(out _));
                Put(game, PetRedEarth.OnGround(PetRedEarth.CreviceCrack));
                Press(game); Run(game, 1f);
                Assert.IsTrue(game.InCrevice);
                // 換成留在地圖上的那疊：不能還當作在洞裡（畫面全黑、Q 被擋、石門進不去）
                Assert.IsTrue(game.Trio.SwitchNext());
                Run(game, .5f);
                Assert.Greater(game.Player.transform.position.y, -10f);
                Assert.IsFalse(game.InCrevice);
            }
            finally
            {
                PetGame.LandscapeReady -= Preview;
                PetGame.VistaPreview = vista;
                if (game != null) Object.DestroyImmediate(game.gameObject);
            }
        }

        [Test]
        public void SmallBallOpensGateCallsTrioAndOpensChestTogether()
        {
            void Preview(PetGame _) { }
            PetGame.LandscapeReady += Preview;
            var vista = PetGame.VistaPreview;
            PetGame.VistaPreview = true;
            PetGame game = null;
            try
            {
                game = PetGame.CreateRedEarth(false);
                if (game.VistaPlaying) game.SkipVista();
                var crack = PetRedEarth.OnGround(PetRedEarth.CreviceCrack);

                Put(game, crack);
                Press(game);
                Assert.IsFalse(game.InCrevice, "疊在一起鑽不進去");

                Assert.IsTrue(game.Trio.SplitNext(out _));
                Put(game, crack);
                Press(game); Run(game, 1f);
                Assert.IsTrue(game.InCrevice);
                Assert.Less(game.Player.transform.position.y, -50f);

                Put(game, PetRedEarth.CaveBolt);
                Press(game);
                Assert.IsFalse(game.CreviceGateOpen, "門閂小球拉不動，要靠配重");

                // 點火本身是傳火的一般流程（吸火、按住點火），這裡直接點亮油碗，只測引線和機關
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var oilCup = (PetFireSpot)typeof(PetGame).GetField("oilCup", flags).GetValue(game);
                Put(game, PetRedEarth.CavePlate);   // 小球自己站上去：太輕
                oilCup.SetLit(true);
                Run(game, 10f);
                Assert.IsTrue(game.CellarFuseFizzled, "一顆太輕壓不下去：石板擋住往門那條，火流進水罐熄掉");
                Assert.IsFalse(game.CreviceGateOpen);
                Run(game, 3f);
                Assert.IsFalse(oilCup.Lit, "熄了以後油線可以再點");

                // 把沙罐抱到壓板上
                Put(game, PetRedEarth.CaveSandJar + new Vector3(-.5f, 0f, -.4f));
                Press(game);
                Assert.IsTrue(game.CarryingSandJar);
                Put(game, PetRedEarth.CavePlate + new Vector3(.5f, 0f, .3f));
                Press(game);
                Assert.IsFalse(game.CarryingSandJar);
                Put(game, PetRedEarth.CaveOilCup + new Vector3(1f, 0f, -.5f));
                oilCup.SetLit(true);
                for (int second = 0; second < 18 && !game.CreviceGateOpen; second++) Run(game, 1f);
                Assert.IsTrue(game.CreviceGateOpen, "沙罐壓著：火走往門那條，燒斷木棍、配重拉開門閂");
                Run(game, 1.5f);

                // 門開了，直接走進門口就出去（門外不能是黑暗的虛空）
                Put(game, PetRedEarth.CaveDoorway);
                Run(game, 1f);
                Assert.IsFalse(game.InCrevice);
                Assert.AreEqual(0f, game.Player.transform.position.y, .5f);

                Run(game, .1f, new PetInput { Call = true });
                for (int second = 0; second < 20 && !game.Trio.AllTogether; second++) Run(game, 1f);
                Assert.IsTrue(game.Trio.AllTogether, "另外兩顆要從中層平台跳下來會合");

                Press(game); Run(game, 1f);
                Assert.IsTrue(game.InCrevice);

                // 第二段：重壓板上沒東西就點高油碗 → 熄在吊起來的地方
                var highCup = (PetFireSpot)typeof(PetGame).GetField("highCup", flags).GetValue(game);
                var hearth = (PetFireSpot)typeof(PetGame).GetField("cellarHearth", flags).GetValue(game);
                Assert.AreEqual(2, highCup.MinStack);
                highCup.SetLit(true);
                Run(game, 8f);
                Assert.IsTrue(game.CellarLiftFizzled, "吊起來那截斷開，火過不去");
                Assert.IsFalse(hearth.Lit);
                Run(game, 3f);
                Assert.IsFalse(highCup.Lit);

                // 三顆疊著站上重壓板再拆開：大、中留在壓板上，小的出去
                Put(game, PetRedEarth.CaveHeavyPlate);
                Assert.IsTrue(game.Trio.SplitNext(out _));
                Run(game, .5f);
                highCup.SetLit(true);
                for (int second = 0; second < 30 && !game.CellarCoverOff; second++) Run(game, 1f);
                Assert.IsTrue(hearth.Lit, "火過那截燒進火塘");
                Assert.IsTrue(game.CellarAwake);
                Assert.IsTrue(game.CellarCoverOff, "最後燒斷罩子的繩子");

                game.Trio.CallAll();
                for (int second = 0; second < 15 && !game.Trio.AllTogether; second++) Run(game, 1f);
                Assert.IsTrue(game.Trio.AllTogether);
                Put(game, PetRedEarth.CaveChest + new Vector3(.2f, 0f, .6f));
                Press(game);
                Assert.IsTrue(game.CreviceChestOpen);
            }            finally
            {
                PetGame.LandscapeReady -= Preview;
                PetGame.VistaPreview = vista;
                if (game != null) Object.DestroyImmediate(game.gameObject);
            }
        }
    }
}
