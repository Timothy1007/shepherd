using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    [TestFixture("WindSinger", 12), TestFixture("Sunruff", 8)]
    public sealed class WindSingerTests
    {
        readonly string asset;
        readonly int expected;
        public WindSingerTests(string asset, int expected) { this.asset = asset; this.expected = expected; }

        [Test]
        public void FiveFreeChimesRetainDifferentPaperColours()
        {
            var singer = Resources.Load<GameObject>("Cozy/" + asset);
            var colours = new HashSet<Color32>();
            for (int number=1;number<=5;number++)
            {
                var child = singer.transform.Find("Chime_"+number);
                Assert.IsNotNull(child);
                var mesh = child.GetComponent<MeshFilter>().sharedMesh;
                var tags = mesh.uv2;
                int paper = System.Array.FindIndex(tags, uv => uv.x == -4 && uv.y == 1);
                Assert.GreaterOrEqual(paper,0);
                Assert.IsTrue(colours.Add(mesh.colors32[paper]));
                Assert.AreEqual(8,System.Array.FindAll(tags, uv => uv.x == -5).Length);
                Assert.Less(mesh.bounds.size.x,.25f);
            }
        }

        [Test]
        public void SingerKeepsSeparateFlightFeathersAndGlassChimes()
        {
            var singer = Resources.Load<GameObject>("Cozy/" + asset);
            Assert.IsNotNull(singer);
            var meshes = new HashSet<Mesh>();
            var names = new HashSet<string>();
            int chimes = 0, feathers = 0;
            foreach (var filter in singer.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                Assert.IsTrue(meshes.Add(mesh), filter.name);
                Assert.IsTrue(names.Add(filter.name), filter.name);
                if (filter.name.StartsWith("Flight_"))
                {
                    feathers++;
                    var sections = new HashSet<int>();
                    foreach (var uv in mesh.uv2)
                        if (Mathf.Abs(uv.y) < .01f) sections.Add(Mathf.RoundToInt((-uv.x-6)*58));
                    CollectionAssert.AreEquivalent(System.Linq.Enumerable.Range(0,59), sections, filter.name);
                    Assert.IsTrue(System.Array.TrueForAll(mesh.uv, uv => uv.x >= 0), filter.name);
                }
                Assert.IsFalse(filter.name.StartsWith("Streamer_"));
                if (!filter.name.StartsWith("Chime_")) continue;
                chimes++;
                var tags = mesh.uv2;
                Assert.IsTrue(System.Array.Exists(tags, v => v.x == -3), "Glass dome: " + filter.name);
                Assert.IsTrue(System.Array.Exists(tags, v => v.x == -4 && v.y == 1), "Paper tag: " + filter.name);
            }
            Assert.AreEqual(5, chimes);
            Assert.AreEqual(expected, feathers);
            Assert.IsFalse(names.Contains("Coverts"));
            foreach (string part in new[] { "Ruff", "Porcelain", "Feet", "Down" })
                Assert.IsTrue(names.Contains(part), part);
        }
    }
}
