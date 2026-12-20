using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public sealed class WindSingerTests
    {
        [Test]
        public void SingerKeepsIndependentPanelsAndBoundBellTips()
        {
            var singer = Resources.Load<GameObject>("Cozy/WindSinger");
            Assert.IsNotNull(singer);
            var meshes = new HashSet<Mesh>();
            var names = new HashSet<string>();
            int streamers = 0, panels = 0;
            foreach (var filter in singer.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                Assert.IsTrue(meshes.Add(mesh), filter.name);
                Assert.IsTrue(names.Add(filter.name), filter.name);
                if (filter.name.StartsWith("Mantle_"))
                {
                    panels++;
                    Assert.AreEqual(mesh.vertexCount, mesh.uv2.Length);
                    Assert.IsTrue(System.Array.TrueForAll(mesh.uv, uv => uv.x >= 0), filter.name);
                }
                if (!filter.name.StartsWith("Streamer_")) continue;
                streamers++;
                var tags = mesh.uv2;
                var wind = mesh.uv;
                int tip = System.Array.FindIndex(tags, uv => uv.x == -2 && uv.y == 1);
                Assert.GreaterOrEqual(tip, 0, filter.name);
                var key = new Vector2(-wind[tip].x, wind[tip].y);
                Assert.IsTrue(System.Array.Exists(wind, uv => uv == key), filter.name);
            }
            Assert.AreEqual(7, streamers);
            Assert.AreEqual(10, panels);
            foreach (string part in new[] { "Mantle_Jade_crest", "Mantle_Moonlit_silk", "Porcelain", "Binding", "Feet", "Down" })
                Assert.IsTrue(names.Contains(part), part);
        }
    }
}
