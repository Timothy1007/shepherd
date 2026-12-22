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
                    Assert.That(pose.Lift, Is.InRange(0f, .017f));
                    Assert.Less(Mathf.Abs(pose.Side - basePose.Side), .035f);
                }
            }
            Assert.That(highest, Is.EqualTo(bottom == 2 ? .128f : bottom == 1 ? .036f : .049f).Within(.001f));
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