using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public sealed class PinkWorkshopTests
    {
        [TestCase("PinkWorkshop")]
        [TestCase("PinkCushion")]
        [TestCase("PinkGhost")]
        public void WorkshopRigKeepsIndependentSleevesAndPaint(string model)
        {
            var prefab = Resources.Load<GameObject>("Cozy/" + model);
            Assert.IsNotNull(prefab);
            var shader = Resources.Load<Shader>("Cozy/PinkPlush");
            Assert.IsNotNull(shader);
            Assert.IsFalse(UnityEditor.ShaderUtil.ShaderHasError(shader));
            var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (string side in new[] { "L", "R" })
            {
                var sleeve = skins.Single(skin => skin.name == "Sleeve." + side);
                for (int joint = 0; joint < 3; joint++)
                    Assert.IsTrue(sleeve.bones.Any(bone => bone && bone.name == joint + side));
            }
            foreach (string joint in new[] { "Head", "Ear.L", "Ear.R" })
                Assert.IsTrue(skins.Any(skin => skin.bones.Any(bone => bone && bone.name == joint)), joint);
            foreach (var skin in skins)
            {
                Assert.IsTrue(skin.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1), skin.name);
                Assert.IsTrue(skin.sharedMesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color), skin.name);
            }
        }
    }
}
