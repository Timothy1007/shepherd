using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEngine;
using UnityEngine.TestTools;

public class SideSaveTests
{
    private string folder, file;
    private GameObject root;
    private readonly List<(HashSet<string> keys, bool atLamp)> restored = new List<(HashSet<string>, bool)>();
    private bool changingRoom;

    [SetUp]
    public void Prepare()
    {
        folder = Path.Combine(Path.GetTempPath(), "side-save-" + System.Guid.NewGuid().ToString("N"));
        file = Path.Combine(folder, "save.json");
        restored.Clear();
        changingRoom = false;
    }

    [TearDown]
    public void Clean()
    {
        if (root) Object.DestroyImmediate(root);
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
    }

    private SideVitals Open(string path)
    {
        if (root) Object.DestroyImmediate(root);
        root = new GameObject("vitals");
        var vitals = root.AddComponent<SideVitals>();
        vitals.Begin(new SideProgress(path), (keys, atLamp) => restored.Add((new HashSet<string>(keys), atLamp)), () => changingRoom);
        return vitals;
    }

    private static void HurtUntilEmpty(SideVitals vitals)
    {
        for (int i = 0; i < SideLife.Full; i++)
        {
            Assert.IsTrue(vitals.Hurt());
            if (i < SideLife.Full - 1) vitals.Step(SideLife.SafeTime + 0.01f);
        }
        vitals.Step(0.02f);
    }

    [Test]
    public void NewGameSeparatesTheOldLampFromNewProgress()
    {
        var progress = new SideProgress(file);
        progress.Add("mofu");
        progress.Add(SideProgress.Lamp);
        progress.StartOver();
        Assert.IsTrue(new SideProgress(file).Empty);
        progress.Add("spool");
        Assert.IsFalse(new SideProgress(file).AtLamp);
        Assert.IsTrue(new SideProgress(file + ".previous").AtLamp);
    }

    [Test]
    public void ContactEveryFrameCostsOneStitchUntilSafeTimeEnds()
    {
        var life = new SideLife();
        Assert.AreEqual(3, life.Stitches);
        int hits = 0;
        for (float t = 0f; t < SideLife.SafeTime - 0.05f; t += 0.02f)
        {
            if (life.Hurt()) hits++;
            life.Step(0.02f);
        }
        Assert.AreEqual(1, hits);
        life.Step(0.2f);
        Assert.IsTrue(life.Hurt());
        Assert.AreEqual(1, life.Stitches);
    }

    [Test]
    public void EmptyWithoutLampWakesFullAtTheStart()
    {
        var vitals = Open(null);
        int woke = 0;
        vitals.OnWake += () => woke++;
        HurtUntilEmpty(vitals);
        Assert.AreEqual(1, restored.Count);
        Assert.IsFalse(restored[0].atLamp);
        Assert.AreEqual(3, vitals.Life.Stitches);
        Assert.IsFalse(vitals.Hurt(), "剛醒來要有短暫無敵");
        vitals.Step(0.02f);
        Assert.AreEqual(1, restored.Count, "只能醒來一次");
        Assert.AreEqual(1, woke);
    }

    [Test]
    public void EmptyAfterLampWakesThereAndKeepsPermanentProgress()
    {
        var vitals = Open(null);
        vitals.Record("curtain");
        vitals.Record("cookie");
        vitals.Record("lamp");
        vitals.Record("shortcut");   // 點燈之後才做到的也要留著
        HurtUntilEmpty(vitals);
        Assert.IsTrue(restored[0].atLamp);
        CollectionAssert.AreEquivalent(new[] { "curtain", "cookie", "lamp", "shortcut" }, restored[0].keys);
    }

    [Test]
    public void ReopeningRestoresFlagsAndLamp()
    {
        var vitals = Open(file);
        Assert.AreEqual(0, restored.Count, "沒有存檔就不用還原");
        foreach (string key in new[] { "curtain", "sorter", "lamp" }) vitals.Record(key);
        vitals = Open(file);
        Assert.AreEqual(1, restored.Count);
        Assert.IsTrue(restored[0].atLamp);
        CollectionAssert.AreEquivalent(new[] { "curtain", "sorter", "lamp" }, restored[0].keys);
        Assert.AreEqual(3, vitals.Life.Stitches);
    }

    [Test]
    public void ProgressWithoutLampReopensAtTheStart()
    {
        Open(file).Record("cookie");
        Open(file);
        Assert.IsFalse(restored[0].atLamp);
        CollectionAssert.AreEquivalent(new[] { "cookie" }, restored[0].keys);
    }

    [Test]
    public void RestartRefillsButKeepsTheSave()
    {
        var vitals = Open(file);
        vitals.Record("cookie");
        vitals.Record("lamp");
        vitals.Hurt();
        string before = File.ReadAllText(file);
        vitals.Restarted();
        Assert.AreEqual(3, vitals.Life.Stitches);
        Assert.AreEqual(before, File.ReadAllText(file));
        Assert.AreEqual(0, restored.Count);
        // 重開後再拿一次餅乾盒，不算新進度
        Assert.IsFalse(vitals.Progress.Add("cookie"));
    }

    [Test]
    public void ReportsWhileRestoringAreIgnored()
    {
        root = new GameObject("vitals");
        var vitals = root.AddComponent<SideVitals>();
        vitals.Begin(new SideProgress(), (keys, atLamp) => vitals.Record("sorter"), () => false);
        HurtUntilEmpty(vitals);
        Assert.IsTrue(vitals.Progress.Empty);
    }

    [Test]
    public void NoDamageWhileChangingRooms()
    {
        var vitals = Open(null);
        changingRoom = true;
        Assert.IsFalse(vitals.Hurt());
        changingRoom = false;
        Assert.IsTrue(vitals.Hurt());
    }

    [Test]
    public void DamagedSaveFallsBackToTheLastGoodCopy()
    {
        var progress = new SideProgress(file);
        progress.Add("curtain");
        progress.Add("cookie");
        File.WriteAllText(file, "{ broken");
        LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("存檔讀不出來"));
        CollectionAssert.AreEquivalent(new[] { "curtain" }, new SideProgress(file).Keys());
        Assert.AreEqual("{ broken", File.ReadAllText(file + ".bad"));
    }

    [Test]
    public void LockedFileKeepsPlaying()
    {
        var progress = new SideProgress(file);
        progress.Add("curtain");
        using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("存檔失敗"));
            Assert.IsTrue(progress.Add("cookie"));
        }
        progress.Add("shortcut");
        CollectionAssert.AreEquivalent(new[] { "curtain", "cookie", "shortcut" }, new SideProgress(file).Keys());
    }

    [Test]
    public void AutomatedRunsNeverTouchThePlayersFile()
    {
        if (!Application.isBatchMode) Assert.Ignore("只在批次模式檢查");
        Assert.IsNull(SideProgress.DefaultPath);
    }
}