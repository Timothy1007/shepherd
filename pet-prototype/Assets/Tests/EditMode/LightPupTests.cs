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
                Assert.IsNotNull(PetDandelionPupMotion.Attach(model));
                Assert.IsEmpty(model.GetComponentsInChildren<Collider>());
                foreach (string name in new[] { "WingL", "WingR", "Tail", "Body" })
                    Assert.IsNotNull(model.Find(name)?.GetComponent<MeshRenderer>(), name);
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
