using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class GiftShelfStudyTests
{
    [Test]
    public void ShelfHasAllModulesAndPaperColours()
    {
        Transform kit = Resources.Load<GameObject>("Cozy/GiftShelf").transform;
        foreach (string part in new[] { "Pier", "Window", "Badge", "Shelf", "Keepsake" })
            Assert.IsNotNull(kit.Find(part), part);

        for (int index = 0; index < 24; index++)
        {
            Mesh mesh = kit.Find($"Set{index:D2}").GetComponent<MeshFilter>().sharedMesh;
            Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color));
            Assert.IsTrue(mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0));
        }
    }

    [Test]
    public void CanLoadStudySceneAndShader()
    {
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/GiftShelfStudy.unity"));
        Shader paper = Resources.Load<Shader>("Cozy/GiftPaper");
        Assert.IsNotNull(paper);
        Assert.IsFalse(ShaderUtil.ShaderHasError(paper));
    }
}
