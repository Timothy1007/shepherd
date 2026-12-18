using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public class LightPupTests
    {
        [Test]
        public void KitFitsExistingFollowerAndCarriesFaceOnHead()
        {
            var parent = new GameObject("Follower");
            Material material = null;
            try
            {
                var model = PetCozy.Spawn("CozyLightPup", parent.transform, Vector3.zero, 1, 0, true);
                Assert.IsNotNull(model);
                material = model.GetComponentInChildren<Renderer>().sharedMaterial;
                var motion = PetDandelionPupMotion.Attach(model);
                Assert.IsNotNull(motion);
                var animate = typeof(PetDandelionPupMotion).GetMethod("Animate",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.IsEmpty(model.GetComponentsInChildren<Collider>());
                foreach (string name in new[] { "WingL", "WingR", "Body" })
                    Assert.IsNotNull(model.Find(name)?.GetComponent<MeshRenderer>(), name);
                var skin = model.Find("Tail").GetComponent<SkinnedMeshRenderer>();
                Assert.IsNotNull(skin);
                Assert.AreEqual(8, skin.bones.Length);
                var root = System.Array.Find(skin.bones, bone => bone.name == "Brush0");
                var tip = System.Array.Find(skin.bones, bone => bone.name == "Brush5");
                var tuft = System.Array.Find(skin.bones, bone => bone.name == "Brush7");
                Assert.AreSame(tip.parent, tuft.parent);
                Quaternion initialRoot = root.localRotation, initialTip = tip.localRotation;
                Quaternion separation = Quaternion.Inverse(tip.rotation) * tuft.rotation;
                for (int frame = 0; frame < 30; frame++)
                {
                    parent.transform.position += Vector3.forward * .05f;
                    animate.Invoke(motion, new object[] { 1f / 60f });
                }
                Assert.Greater(Quaternion.Angle(initialRoot, root.localRotation), 2f);
                Assert.Greater(Quaternion.Angle(initialTip, tip.localRotation), 1f);
                Assert.Greater(Quaternion.Angle(separation, Quaternion.Inverse(tip.rotation) * tuft.rotation), .1f);
                parent.transform.position = Vector3.zero;
                var head = model.Find("Body/Head");
                Assert.IsNotNull(head);
                foreach (string name in new[] { "EyeL", "EyeR", "FeelerL", "FeelerR" })
                    Assert.IsNotNull(head.Find(name)?.GetComponent<MeshRenderer>(), name);
                Assert.Greater(head.Find("EyeL").position.z, head.position.z);
                Assert.Less(model.Find("Tail").position.z, 0);
                Assert.That(head.GetComponent<Renderer>().bounds.size.x, Is.InRange(.50f, .64f));
            }
            finally
            {
                Object.DestroyImmediate(parent);
                if (material) Object.DestroyImmediate(material);
            }
        }
    }
}
