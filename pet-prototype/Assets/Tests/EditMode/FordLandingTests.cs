using NUnit.Framework;
using UnityEngine;
using static PetProto.PetRiver;

namespace PetProto.Tests
{
    public sealed class FordLandingTests
    {
        [Test]
        public void LastCapAcceptsObliqueApproachAndReachableEdgeButNotBackwards()
        {
            void Preview(PetGame _) { }
            var vista = PetGame.VistaPreview;
            PetGame.VistaPreview = false;
            PetGame.LandscapeReady += Preview;
            PetGame game = null;
            try
            {
                game = PetGame.CreateRedEarth(false);
                var ford = Object.Instantiate(PetCozy.Load("OchreFord"), game.transform);
                ford.transform.SetPositionAndRotation(Origin, Quaternion.Euler(0,Yaw,0));
                foreach (var part in ford.GetComponentsInChildren<MeshFilter>())
                    if (part.name.StartsWith("Landing") || part.name.StartsWith("Sandbar"))
                        part.gameObject.AddComponent<MeshCollider>().sharedMesh = part.sharedMesh;
                Physics.SyncTransforms();
                void StartAt(float along, float across, float angle)
                {
                    game.Player.Teleport(W(along,BankHeight+.1f,across),Yaw+angle);
                    for(int i=0;i<12;i++) game.Step(.025f,PetInput.None);
                }
                void Jump()
                {
                    Assert.AreEqual("E 蓄力跳躍", game.Prompt);
                    for(int i=0;i<60;i++) game.Step(.025f,new PetInput { Grab=i==0, GrabHeld=true });
                    for(int i=0;i<52;i++) game.Step(.025f,PetInput.None);
                    Vector3 foot = Lc(game.Player.transform.position);
                    Vector4 cap = PetGame.RiverRocks[0];
                    Assert.Less(Vector2.Distance(new Vector2(foot.x,foot.z), new Vector2(cap.x,cap.z)),cap.w*.6f);
                    Assert.AreEqual(cap.y,foot.y,.1f);
                }
                StartAt(-18.45f,3.7f,0);
                Assert.AreNotEqual("E 蓄力跳躍",game.Prompt);
                StartAt(-18.45f,3.7f,250);
                Jump();
                StartAt(-21.55f,-3.56f,35);
                Jump();
            }
            finally
            {
                if (game) Object.DestroyImmediate(game.gameObject);
                PetGame.LandscapeReady -= Preview;
                PetGame.VistaPreview = vista;
            }
        }

        [Test]
        public void BothShoresAndFoamReachBeyondTheSouthBoundary()
        {
            var contact = Resources.Load<TextAsset>("Cozy/FordContact").bytes;
            Assert.AreEqual(1536*512, contact.Length);
            foreach (float x in new[] { -22.1f, -25f, -31f, -37f })
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float z = Bend(x) + side * Width(x);
                    var bank = W(x, BankHeight, z + side * .65f);
                    Assert.AreEqual(bank.y, PetRedEarth.Height(bank), .02f);
                    int index = Mathf.FloorToInt((x + 40)*32) + 1536*Mathf.FloorToInt((z + 8)*32);
                    Assert.Less(contact[index], 120);
                }
            }
        }
    }
}
