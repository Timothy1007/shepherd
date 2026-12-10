using NUnit.Framework;
using UnityEngine.Rendering;

namespace PetProto.Tests
{
    public sealed class PetProtoSmokeTests
    {
        [Test]
        public void Project_UsesUrp_AndHasMainScene()
        {
            Assert.IsNotNull(GraphicsSettings.currentRenderPipeline, "使用 URP");
            Assert.IsTrue(System.IO.File.Exists(PetProtoInfo.MainScene), "主場景存在");
        }
    }
}
