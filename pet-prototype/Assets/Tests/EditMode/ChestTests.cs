using NUnit.Framework;
using UnityEngine;

namespace PetProto.Tests
{
    public sealed class ChestTests
    {
        [Test]
        public void EveryKindLoadsWithLidAndSwingsOpenAboveBody()
        {
            var parent = new GameObject("ChestTest");
            try
            {
                foreach (PetChest.Kind kind in System.Enum.GetValues(typeof(PetChest.Kind)))
                {
                    Assert.IsNotNull(PetCozy.Load("Chest" + kind), kind + " 模型要在 Resources/Cozy");
                    var chest = PetChest.Spawn(parent.transform, kind, new Vector3((int)kind * 3f, 0f, 0f), 225f);
                    Transform lid = null;
                    foreach (var t in chest.Root.GetComponentsInChildren<Transform>()) if (t.name == "Lid") lid = t;
                    Assert.IsNotNull(lid);
                    var shut = lid.GetComponent<Renderer>().bounds.center;
                    chest.Open();
                    for (int i = 0; i < 40; i++) chest.Step(1f / 30f);
                    var open = lid.GetComponent<Renderer>().bounds.center;
                    // 蓋子往後掀起來：中心往箱子後面（-forward）移、不會掉下去（黃銅箱的圓拱蓋本來就高，中心只會高一點點）
                    Assert.Greater(open.y, shut.y - .01f, kind.ToString());
                    Assert.Less(Vector3.Dot(open - shut, chest.Root.forward), -.1f, kind.ToString());
                }
            }
            finally { Object.DestroyImmediate(parent); }
        }
    }
}
