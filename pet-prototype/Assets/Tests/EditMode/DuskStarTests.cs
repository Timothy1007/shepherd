using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public class DuskStarTests
    {
        [Test]
        public void ClumpsStayLowAndBendLocallyThenRecover()
        {
            var ford = new GameObject("TestFord");
            var meshes = new List<Mesh>();
            try
            {
                ford.transform.SetPositionAndRotation(PetRiver.Origin, Quaternion.Euler(0, PetRiver.Yaw, 0));
                var bank = new DuskStarBank();
                Assert.IsTrue(bank.Plant(ford.transform, null, meshes));
                Assert.AreEqual(3, meshes.Count);
                bool west = false, east = false;
                foreach (Transform plant in ford.transform)
                {
                    var p = plant.localPosition;
                    Assert.Greater(Mathf.Abs(p.z), PetRiver.Width(p.x) + .6f);
                    west |= p.z > 0 && Mathf.Abs(p.x - PetRiver.Ford) < 2;
                    east |= p.z < 0 && Mathf.Abs(p.x - PetRiver.Launch) < 3;
                    var bounds = plant.GetComponent<MeshRenderer>().bounds;
                    Assert.Less(bounds.min.y, .01f);
                    Assert.That(bounds.max.y, Is.InRange(.1f, .4f));
                    Assert.IsNull(plant.GetComponent<Collider>());
                }
                Assert.IsTrue(west && east);
                var first = ford.transform.GetChild(0);
                var last = ford.transform.GetChild(ford.transform.childCount - 1);
                var root = first.position;
                for (int i = 0; i < 15; i++) bank.Sway(root - Vector3.right * .15f, i / 60f, 1f / 60);
                Assert.Greater(first.up.x, .3f);
                Assert.Less(Vector3.Angle(last.up, Vector3.up), 5);
                for (int i = 0; i < 60; i++) bank.Sway(root + Vector3.up, i / 60f, 1f / 60);
                Assert.Less(Vector3.Angle(first.up, Vector3.up), 5);
                Assert.AreEqual(root, first.position);
            }
            finally
            {
                Object.DestroyImmediate(ford);
                foreach (var mesh in meshes) Object.DestroyImmediate(mesh);
            }
        }
    }
}
