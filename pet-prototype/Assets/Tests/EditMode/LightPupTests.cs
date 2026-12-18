using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public class LightPupTests
    {
        [Test]
        public void FollowEasesAcrossReversalAndSettlesWithoutTeleporting()
        {
            var player = new GameObject("Leader").AddComponent<PetPlayer>();
            var pet = new GameObject("Kit").AddComponent<PetCompanion>();
            try
            {
                const float step = 1f / 60f;
                player.transform.position = Vector3.up * 100;
                pet.Player = player;
                pet.transform.position = player.transform.position + new Vector3(1.3f, .75f, -.9f);
                pet.Step(step);
                Vector3 before = pet.Slot;
                player.transform.rotation = Quaternion.Euler(0, 180, 0);
                pet.Step(step);
                Assert.Less(Vector3.Distance(before, pet.Slot), .25f);
                for (int i = 0; i < 120; i++) pet.Step(step);
                Assert.Greater(pet.Slot.z, .8f);
                Assert.Less(Vector3.Distance(pet.transform.position, pet.Slot), .18f);
                Assert.AreEqual(0, pet.Teleports);
            }
            finally
            {
                Object.DestroyImmediate(pet.gameObject);
                Object.DestroyImmediate(player.gameObject);
            }
        }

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
                foreach (string name in new[] { "WingL", "WingR" })
                    Assert.IsNotNull(model.Find(name)?.GetComponent<MeshRenderer>(), name);
                var body = model.Find("Body").GetComponent<SkinnedMeshRenderer>();
                Assert.AreEqual(10, body.bones.Length);
                var fore = System.Array.Find(body.bones, bone => bone.name == "ForeL");
                var hind = System.Array.Find(body.bones, bone => bone.name == "HindR");
                Quaternion foreStart = fore.localRotation, hindStart = hind.localRotation;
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
                Assert.Greater(Quaternion.Angle(foreStart, fore.localRotation), 10f);
                Assert.Greater(Quaternion.Angle(hindStart, hind.localRotation), 10f);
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
