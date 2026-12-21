using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public sealed class WindSingerTests
    {
        [Test]
        public void StreamersStartAsRectanglesWithDistinctLengths()
        {
            var singer = Resources.Load<GameObject>("Cozy/WindSinger");
            var lengths = new HashSet<int>();
            foreach (var filter in singer.GetComponentsInChildren<MeshFilter>())
            {
                bool ribbon = filter.name.StartsWith("Streamer_");
                if (!ribbon) continue;
                var mesh = filter.sharedMesh;
                var uv = mesh.uv;
                var points = mesh.vertices;
                var cut = new Bounds(points[System.Array.FindIndex(uv, v => v.x == 0)], Vector3.zero);
                float length = 0;
                for (int i = 0; i < uv.Length; i++)
                {
                    if (uv[i].x < 0) continue; // Pendant
                    length = Mathf.Max(length, uv[i].x);
                    cut.Encapsulate(points[i]);
                }
                Assert.AreEqual(length, cut.size.x, .001f, filter.name);
                Assert.IsTrue(lengths.Add(Mathf.RoundToInt(length * 100)), filter.name);
                for (int i = 0; i < uv.Length; i++)
                {
                    if (uv[i].x < 0) continue;
                    Assert.AreEqual(uv[i].x, points[i].x - cut.min.x, .001f, filter.name);
                    Assert.AreEqual(uv[i].y, points[i].y - cut.center.y, .001f, filter.name);
                    Assert.AreEqual(cut.extents.z, Mathf.Abs(points[i].z - cut.center.z), .001f, filter.name);
                }
            }
            Assert.AreEqual(5, lengths.Count);
        }

        [Test]
        public void SingerKeepsSeparateFlightFeathersAndGlassChimes()
        {
            var singer = Resources.Load<GameObject>("Cozy/WindSinger");
            Assert.IsNotNull(singer);
            var meshes = new HashSet<Mesh>();
            var names = new HashSet<string>();
            int streamers = 0, feathers = 0;
            foreach (var filter in singer.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                Assert.IsTrue(meshes.Add(mesh), filter.name);
                Assert.IsTrue(names.Add(filter.name), filter.name);
                if (filter.name.StartsWith("Flight_"))
                {
                    feathers++;
                    Assert.AreEqual(mesh.vertexCount, mesh.uv2.Length);
                    Assert.IsTrue(System.Array.TrueForAll(mesh.uv, uv => uv.x >= 0), filter.name);
                }
                if (!filter.name.StartsWith("Streamer_")) continue;
                streamers++;
                var tags = mesh.uv2;
                var wind = mesh.uv;
                Assert.IsTrue(System.Array.Exists(tags, v => v.x == -3), "Glass dome: " + filter.name);
                Assert.IsTrue(System.Array.Exists(tags, v => v.x == -4 && v.y == 1), "Paper tag: " + filter.name);
                // The bell hangs from the centre of the cut, not either corner.
                int tip = -1;
                for (int i = 0; i < tags.Length; i++)
                    if (tags[i].x == -2 && tags[i].y == 1 && Mathf.Abs(wind[i].y) < .00001f) tip = i;
                Assert.GreaterOrEqual(tip, 0, filter.name);
                var key = new Vector2(-wind[tip].x, 0);
                Assert.IsTrue(System.Array.Exists(wind, uv => uv == key), filter.name);
                Assert.IsTrue(System.Array.TrueForAll(wind, uv => uv.x >= 0 || uv == key), filter.name);
            }
            Assert.AreEqual(5, streamers);
            Assert.AreEqual(8, feathers);
            foreach (string part in new[] { "Ruff", "Coverts", "Porcelain", "Feet", "Down" })
                Assert.IsTrue(names.Contains(part), part);
        }
    }
}
