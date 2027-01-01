using System.Collections;
using System.Reflection;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

namespace PetProto.Tests
{
    /// <summary>玩偶聚落：不飛也爬得到線軸樹頂，點燈後整棵樹亮起來，走到右邊的門進得了工坊。</summary>
    public sealed class SideTownTests
    {
        private const float Dt = 1f / 60f;
        private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly MethodInfo Frame = typeof(GiftShelfStudy).GetMethod("FrameSide", Hidden);
        private GiftShelfStudy game;

        private Vector3 Foot => game.Player.transform.position - Vector3.right * GiftShelfStudy.Town;

        private void Step(float x = 0f, bool jump = false, bool use = false)
        {
            game.Travel(new SideInput(x, 0f, jump, use), Dt);
            Frame.Invoke(game, new object[] { Dt });
        }

        private void Run(float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) Step();
        }

        private void WalkTo(float x)
        {
            for (int i = 0; i < 900 && Mathf.Abs(x - Foot.x) > 0.06f; i++) Step(Mathf.Sign(x - Foot.x));
            Assert.AreEqual(x, Foot.x, 0.1f, "走不到 " + x);
            Run(0.1f);
        }

        /// <summary>從 from 起跳，往 to 靠，不按住跳鍵所以不會飛。落地高度要等於 height。</summary>
        private void Hop(float from, float to, float height)
        {
            WalkTo(from);
            Step(Mathf.Sign(to - from), true);
            for (int i = 0; i < 90; i++)
            {
                float gap = to - Foot.x;
                Step(Mathf.Clamp(gap * 5f, -1f, 1f));
                if (i > 5 && game.Player.Grounded) break;
            }
            Assert.AreEqual(height, Foot.y, 0.05f, $"從 {from} 跳不到 {to}，停在 {Foot}");
        }

        private float TreeLight()
        {
            float most = 0f;
            foreach (Vector4 lamp in (Vector4[])typeof(GiftShelfStudy).GetField("townLamps", Hidden).GetValue(game))
                if (lamp.y > 5f) most = Mathf.Max(most, lamp.z);
            return most;
        }

        [UnityTest]
        public IEnumerator TreeCanBeClimbedOnFootAndLightsUp()
        {
            Assume.That(Application.isBatchMode, "只在批次模式執行，避免動到玩家的存檔");
            EditorSceneManager.OpenScene("Assets/Scenes/SideBySide.unity");
            yield return new EnterPlayMode();
            game = Object.FindObjectOfType<GiftShelfStudy>();
            game.enabled = false;
            game.Vitals.Progress.Add("sorter");
            game.ChooseTitle(1);
            game.ChooseTitle(1);
            game.ChooseTitle(0);
            typeof(GiftShelfStudy).GetMethod("EnterRoom", Hidden).Invoke(game, new object[] { 5 });
            Run(0.5f);

            Hop(2.5f, 3.2f, 0.85f);
            Hop(3.4f, 4.6f, 1.7f);
            Hop(6.3f, 7.9f, 2.3f);
            Hop(9.4f, 11.1f, 3f);
            Hop(11.4f, 12.2f, 3.9f);
            Hop(14f, 14.7f, 4.8f);
            Hop(14.6f, 13.6f, 5.65f);

            WalkTo(17f);
            Run(1f);
            WalkTo(GiftShelfStudy.LampX - GiftShelfStudy.Town);
            Run(0.3f);
            Assert.AreEqual(0f, TreeLight(), 0.01f, "還沒點燈，樹頂不該亮");
            Step(0f, false, true);
            Run(4f);
            Assert.Greater(TreeLight(), 0.9f, "點燈後樹頂沒有亮");

            WalkTo(GiftShelfStudy.WorkshopDoor - GiftShelfStudy.Town);
            Step(0f, false, true);
            Run(1f);
            Assert.AreEqual(GiftShelfStudy.StuffRoom, game.Room);
            yield return new ExitPlayMode();
        }
    }
}
