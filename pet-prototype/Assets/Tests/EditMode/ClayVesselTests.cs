using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public class ClayVesselTests
    {
        [TestCase("ClayLarge", 0)]
        [TestCase("ClayMedium", 1)]
        [TestCase("ClaySmall", 2)]
        public void VesselMatchesStackAndCarriesFireMask(string asset, int index)
        {
            var source = PetCozy.Load(asset);
            Assert.IsNotNull(source);
            Assert.IsEmpty(source.GetComponentsInChildren<Collider>());
            foreach (string part in new[] { "Shell", "EyeLeft", "EyeRight", "Foot" })
                Assert.IsNotNull(source.transform.Find(part)?.GetComponent<MeshRenderer>(), part);

            var shell = source.transform.Find("Shell").GetComponent<MeshFilter>().sharedMesh;
            float diameter = 2 * PetTrio.Radius(index);
            // Allow for the hand-formed surface and the two flattened contact patches.
            Assert.That(shell.bounds.size.x, Is.EqualTo(diameter).Within(.005f));
            Assert.That(shell.bounds.size.y, Is.EqualTo(diameter * .97f * .96f).Within(.005f));
            var paint = shell.colors;
            Assert.IsTrue(System.Array.Exists(paint, c => c.a < .01f), "Inner wall");
            Assert.IsTrue(System.Array.Exists(paint, c => c.a > .02f && c.a < .08f), "Crack");
            Assert.IsTrue(System.Array.Exists(paint, c => Mathf.Abs(c.a - .9f) < .01f), "Outer clay");
        }
    }
}
