using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public class ClayGaitTests
    {
        [TestCase(2, 1)]
        [TestCase(1, 1)]
        [TestCase(1, 2)]
        [TestCase(0, 1)]
        [TestCase(0, 2)]
        [TestCase(0, 3)]
        public void MotionIsBoundedAndUpperBallsFollow(int bottom, int count)
        {
            float highest = 0;
            for (int frame = 0; frame < 120; frame++)
            {
                float phase = frame * Mathf.PI / 60;
                var basePose = ClayGait.Evaluate(bottom, bottom, 0, phase, 1, 0);
                highest = Mathf.Max(highest, basePose.Lift);
                for (int layer = 1; layer < count; layer++)
                {
                    var pose = ClayGait.Evaluate(bottom, bottom + layer, layer, phase, 1, 0);
                    Assert.That(pose.Lift, Is.InRange(0f, .156f));
                    Assert.Less(Mathf.Abs(pose.Side - basePose.Side), .05f);
                }
            }
            Assert.That(highest, Is.EqualTo(bottom == 2 ? .128f : bottom == 1 ? .036f : .049f).Within(.001f));
        }

        [Test]
        public void TopKeepsRisingWhileMiddleFalls()
        {
            float Lift(int layer, float phase) => ClayGait.Evaluate(0, layer, layer, phase, 1, 0).Lift;
            Assert.Greater(Lift(1, 2.7f), .06f);
            Assert.Less(Lift(1, 3.2f), Lift(1, 2.7f));
            Assert.Greater(Lift(2, 3.2f), .15f);
            Assert.Greater(Lift(2, 3.2f), Lift(2, 2.7f));
        }

        [Test]
        public void RestNeedsGroundAndReturnsOnInput()
        {
            var root = new GameObject("Rest").transform;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                root.position = Vector3.up * 100;
                var middle = new GameObject("Middle").transform;
                var small = new GameObject("Small").transform;
                middle.SetParent(root, false);
                small.SetParent(root, false);
                var rest = new ClayRest();
                void Tick(bool quiet)
                {
                    rest.Step(.02f, true, quiet, root, null, middle, small);
                    var pos = Vector3.up * .87f;
                    float pitch = 0, roll = 0, yaw = 0;
                    rest.Pose(2, .17f, ref pos, ref pitch, ref roll, ref yaw);
                    small.localPosition = pos;
                }
                for (int i = 0; i < 350; i++) Tick(true);
                Assert.AreEqual(0, small.localPosition.x);
                floor.transform.position = root.position - Vector3.up * .5f;
                floor.transform.localScale = new Vector3(4, 1, 4);
                Physics.SyncTransforms();
                for (int i = 0; i < 300; i++) Tick(true);
                Assert.Greater(small.localPosition.x, .5f);
                Tick(false);
                Assert.Greater(small.localPosition.x, .4f);
                for (int i = 0; i < 20; i++) Tick(false);
                Assert.AreEqual(Vector3.up * .87f, small.localPosition);
            }
            finally
            {
                Object.DestroyImmediate(root.gameObject);
                Object.DestroyImmediate(floor);
            }
        }

        [Test]
        public void IdleGesturesAndActionReset()
        {
            Assert.Greater(ClayGait.Evaluate(2,2,0,0,0,2.14f).Lift, .06f);
            Assert.Greater(ClayGait.Evaluate(1,1,0,0,0,2.14f).Roll, 10);
            Assert.Greater(ClayGait.Evaluate(0,0,0,0,0,2.14f).Pitch, 3);
            Assert.AreEqual(0, ClayGait.Evaluate(2,2,0,0,0,0).Lift);
        }
    }
}
