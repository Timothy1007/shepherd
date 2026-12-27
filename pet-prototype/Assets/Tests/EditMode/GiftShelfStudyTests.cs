using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using PetProto.ToyFactory;

public class GiftShelfStudyTests
{
    [Test]
    public void SideStudyHasAnimatedCharactersAndLayeredHall()
    {
        Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/SideBySide.unity"));
        var paper = Resources.Load<Shader>("Cozy/NearPaper");
        Assert.IsNotNull(paper);
        Assert.IsFalse(ShaderUtil.ShaderHasError(paper));
        foreach (string id in new[] { "SidePillow", "DispatchDistance", "PillowMotion", "SortingHall", "SewingProps" })
            Assert.IsNotNull(Resources.Load<Texture2D>("Cozy/" + id));
    }

    [TestCase("MofuFlight",1f)]
    [TestCase("PillowClimb",1.5f)]
    public void CharacterAtlasRetainsDrawnAspectRatio(string resource,float ratio)
    {
        var art = Resources.Load<Texture2D>("Cozy/"+resource);
        Assert.IsNotNull(art);
        Assert.AreEqual(ratio,(float)art.width/art.height,.01f);
    }

    [Test]
    public void CompactBayKeepsLiftAtDeckHeightAndPreservesShelfScale()
    {
        Transform kit = Resources.Load<GameObject>("Cozy/GiftShelf").transform;
        Bounds shell = kit.Find("HallCompact").GetComponent<Renderer>().bounds;
        Assert.AreEqual(20, shell.size.x, .5f);
        Assert.AreEqual(18, shell.size.z, .55f);
        Assert.AreEqual(20.38f, shell.size.y, .1f);
        // GiftShelfStudy.Part 將匯入模型繞 Y 軸轉半圈，正面才朝向起點。
        Vector3 assembledCentre = Quaternion.Euler(0, 180, 0) * shell.center;
        Assert.AreEqual(6, assembledCentre.z, .1f);
        var paper = Resources.Load<Shader>("Cozy/NearPaper");
        Assert.IsNotNull(paper);
        Assert.IsFalse(ShaderUtil.ShaderHasError(paper));
        foreach (string id in new[] { "Hoist", "Dock", "DreamStudy", "Aisles" })
        {
            Bounds before = kit.Find(id).GetComponent<Renderer>().bounds;
            Bounds after = kit.Find(id + "Compact").GetComponent<Renderer>().bounds;
            Assert.AreEqual(before.min.y, after.min.y, .01f);
            Assert.AreEqual(before.max.y, after.max.y, .01f);
        }
    }

    [Test]
    public void OrbitHoldsLookUntilPlayerRecentres()
    {
        var orbit = new ShelfOrbit();
        orbit.Step(new Vector2(450, 24), 0, .016f);
        for (int i = 0; i < 180; i++) orbit.Step(Vector2.zero, 0, .016f);
        Assert.AreEqual(90, orbit.Yaw, .01);
        Assert.AreEqual(-20, orbit.Pitch, .01);
        orbit.Centre(270);
        for (int i = 0; i < 90; i++) orbit.Step(Vector2.zero, 0, .016f);
        Assert.AreEqual(270, orbit.Yaw, .11);
        Assert.AreEqual(4, orbit.Pitch, .11);
    }

    [Test]
    public void OrbitStaysAboveFloorAndInFrontOfShelf()
    {
        Vector3 pivot = new Vector3(0, .73f, 12);
        for (int angle = 0; angle < 360; angle += 5)
        {
            Vector3 back = Quaternion.Euler(-35, angle, 0) * Vector3.back;
            Vector3 eye = pivot + back * ShelfOrbit.Clearance(pivot, back, 13, .14f);
            Assert.GreaterOrEqual(eye.y, .139f);
            Assert.LessOrEqual(eye.z, 13.001f);
        }
    }

    [Test]
    public void ShelfHasAllModulesAndPaperColours()
    {
        Transform kit = Resources.Load<GameObject>("Cozy/GiftShelf").transform;
        var hall = kit.Find("Hall").GetComponent<Renderer>().bounds.size;
        Assert.AreEqual(36.6f, hall.x, .25f);
        Assert.AreEqual(20.38f, hall.y, .1f);
        Assert.AreEqual(30.8f, hall.z, .25f);
        foreach (string part in new[] { "Pier", "Window", "Badge", "Shelf", "Keepsake", "Aisles", "Outlook", "Dock", "Hoist", "DreamStudy" })
            Assert.IsNotNull(kit.Find(part), part);
        for (int bay = 1; bay <= 9; bay++)
            Assert.IsNotNull(kit.Find($"Label{bay}"));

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
