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

                Put(game, PetRedEarth.CaveBolt + new Vector3(0f, 0f, .9f));
                Press(game);
                Assert.IsTrue(game.CreviceGateOpen);

                Put(game, PetRedEarth.CaveGate + new Vector3(0f, 0f, .6f));
                Press(game); Run(game, 1f);
                Assert.IsFalse(game.InCrevice);
                Assert.AreEqual(0f, game.Player.transform.position.y, .5f);

                Run(game, .1f, new PetInput { Call = true });
                for (int second = 0; second < 20 && !game.Trio.AllTogether; second++) Run(game, 1f);
                Assert.IsTrue(game.Trio.AllTogether, "另外兩顆要從中層平台跳下來會合");

                Press(game); Run(game, 1f);
                Assert.IsTrue(game.InCrevice);
                Put(game, PetRedEarth.CaveChest + new Vector3(.3f, 0f, .9f));
                Press(game);
                Assert.IsTrue(game.CreviceChestOpen);
            }
            finally
            {
                PetGame.LandscapeReady -= Preview;
                PetGame.VistaPreview = vista;
                if (game != null) Object.DestroyImmediate(game.gameObject);
            }
        }
    }
}
