using NUnit.Framework;
using PetProto.ToyFactory;
using UnityEngine;

namespace PetProto.Tests
{
    /// <summary>只用鍵盤的輸入（八個方向、不給滑鼠）驗跟鏡、投擲和加速。規格在 TOY_CAMERA_INPUT.md。</summary>
    public sealed class ToyFactoryKeyboardTests
    {
        private const float Frame = 1f / 60f;
        private static readonly Vector2 W = Vector2.up, S = Vector2.down, A = Vector2.left, D = Vector2.right;
        private ToyFactoryGame game;
        private SimulationMode simulation;

        [SetUp]
        public void Open()
        {
            simulation = Physics.simulationMode;
            game = new GameObject("Toy factory keyboard test").AddComponent<ToyFactoryGame>();
            game.Build();
        }

        [TearDown]
        public void Close()
        {
            Object.DestroyImmediate(game.gameObject);
            Physics.simulationMode = simulation;
        }

        private Vector3 At => game.Player.transform.position;
        private float Yaw => game.View.Yaw;

        private void Hold(Vector2 keys, float seconds, bool sprint = false)
        {
            for (float t = 0f; t < seconds; t += Frame) game.Step(Frame, new FactoryInput { Move = keys, Sprint = sprint });
        }

        private void Put(Vector3 at, float yaw = 0f)
        {
            game.Player.Teleport(at, yaw);
            game.View.Begin(yaw);
            game.Follow.Reset(yaw);
            Hold(Vector2.zero, 0.2f);
        }

        // 遠離地圖的空中大平台，量移動用
        private Vector3 OpenFloor(float wide = 90f)
        {
            var middle = new Vector3(300f, 50f, 300f);
            game.World.Blocks.Slab(game.transform, "Test floor", middle + Vector3.down * 0.5f, new Vector3(wide, 1f, wide), Quaternion.identity, BlockTone.Ground);
            Physics.SyncTransforms();
            return middle + Vector3.up * 0.05f;
        }

        private FactoryItem Spool(int number) => game.World.Items.Find(item => item.Id == $"W1-02.spool-{number}");

        // ── 跟鏡 ─────────────────────────────

        [TestCase(1f, 0f, 90f)]
        [TestCase(-1f, 0f, -90f)]
        [TestCase(1f, 1f, 45f)]
        [TestCase(-1f, 1f, -45f)]
        public void HoldingATurnBringsTheCameraRoundOnceAndTheWalkStaysStraight(float x, float y, float turn)
        {
            Put(OpenFloor());
            var from = At;
            float yaw = Yaw, turned = 0f, fastest = 0f;
            for (int i = 0; i < 600; i++)
            {
                game.Step(Frame, new FactoryInput { Move = new Vector2(x, y) });
                float step = Mathf.DeltaAngle(yaw, Yaw);
                yaw = Yaw;
                turned += step;
                fastest = Mathf.Max(fastest, Mathf.Abs(step) / Frame);
            }
            Assert.AreEqual(turn, turned, 2f, "鏡頭只能轉到背後，不能一直繞");
            Assert.LessOrEqual(fastest, 90f, "轉太快會暈");
            var way = At - from;
            Assert.AreEqual(turn, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 2f);
            Assert.Greater(way.magnitude, 34f, "走成弧線了，沒有走直線");
        }

        [Test]
        public void ShortSidestepsBackingUpAndStandingDoNotTurnTheCamera()
        {
            Put(OpenFloor());
            for (int i = 0; i < 12; i++) Hold(i % 2 == 0 ? A : D, 0.25f);   // 快速換向
            Assert.AreEqual(0f, Yaw, 0.5f);
            Hold(S, 4f);
            Assert.AreEqual(0f, Yaw, 0.5f, "後退不強轉");
            Hold(S + D, 4f);
            Assert.AreEqual(0f, Yaw, 0.5f, "斜後退不強轉");
            Hold(Vector2.zero, 2f);
            Assert.AreEqual(0f, Yaw, 0.5f);
            Hold(D, 0.8f);
            float left = Yaw;
            Hold(Vector2.zero, 2f);
            Assert.AreEqual(left, Yaw, 12f, "停下來很快就要停住，不能繼續轉完");
        }

        [Test]
        public void SmallCorrectionsDoNotStopTheCameraFromFollowing()
        {
            Put(OpenFloor());
            for (int i = 0; i < 10; i++)
            {
                Hold(i % 2 == 0 ? D : D + W, 0.2f);
                Hold(Vector2.zero, Frame);
            }
            Assert.Greater(Yaw, 45f, "一路往右走，中間微調幾次，鏡頭也要跟上");
        }

        [Test]
        public void ReleasingTheSideKeyKeepsTheHeadingTheCameraReached()
        {
            Put(OpenFloor());
            Hold(W, 0.5f);
            Hold(W + D, 0.75f);
            Hold(W, 1f);
            float walk = Mathf.Atan2(game.Player.Velocity.x, game.Player.Velocity.z) * Mathf.Rad2Deg;
            Assert.That(walk, Is.InRange(8f, 40f), "按多久就轉多少，不必每次都轉滿 45 度");
            Assert.AreEqual(Yaw, walk, 6f, "放開後 W 要往畫面前方走");
        }

        [Test]
        public void LookingByHandWinsAndFollowingWaitsAfterwards()
        {
            Put(OpenFloor());
            Hold(D, 0.6f);
            game.Step(Frame, new FactoryInput { Move = D, Look = new Vector2(-30f, 0f) });
            float after = Yaw;
            Hold(D, 1f);
            Assert.AreEqual(after, Yaw, 0.01f, "放手 1.2 秒內不能搶鏡頭");
            Hold(D, 2.5f);
            Assert.Greater(Mathf.DeltaAngle(after, Yaw), 30f, "等完之後繼續走要跟上");
        }

        [Test]
        public void RecentreGoesBehindThePlayerAndForwardMeansForwardAtOnce()
        {
            Put(OpenFloor());
            Hold(S, 1f);
            Hold(Vector2.zero, 0.2f);
            game.Step(Frame, new FactoryInput { Recentre = true });
            float biggest = 0f, yaw = Yaw;
            for (int i = 0; i < 75; i++)
            {
                game.Step(Frame, new FactoryInput { Move = W });   // 鏡頭還沒轉完就往前走
                biggest = Mathf.Max(biggest, Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw)));
                yaw = Yaw;
            }
            Assert.AreEqual(180f, Mathf.Abs(Mathf.DeltaAngle(0f, Yaw)), 1f);
            Assert.Less(biggest, 6f, "要平順轉過去，不能跳過去");
            var walk = game.Player.Velocity;
            Assert.Less(walk.z, -3.4f, "按 C 之後的 W 要照主角面向走");
            Assert.Less(Mathf.Abs(walk.x), 0.2f);
        }

        [Test]
        public void JumpingInPlaceDoesNotShakeTheView()
        {
            Put(OpenFloor());
            Hold(W, 1f);
            float low = float.MaxValue, high = float.MinValue;
            for (int i = 0; i < 120; i++)
            {
                game.Step(Frame, new FactoryInput { Move = W, Jump = i == 5 || i == 60 });
                low = Mathf.Min(low, game.Eye.transform.position.y);
                high = Mathf.Max(high, game.Eye.transform.position.y);
            }
            Assert.Less(high - low, 0.08f);
        }

        [Test]
        public void ArrowKeysLookAroundWithoutTheTouchpad()
        {
            Put(OpenFloor());
            void Look(Vector2 arrows, float seconds, Vector2 move = default)
            {
                for (float t = 0f; t < seconds; t += Frame) game.Step(Frame, new FactoryInput { LookKeys = arrows, Move = move });
            }
            Look(Vector2.right, 1f);
            Assert.That(Yaw, Is.InRange(80f, 110f));
            float pitch = game.View.Pitch;
            Look(Vector2.down, 0.6f);
            Assert.Greater(game.View.Pitch, pitch + 15f, "往下看");
            Look(Vector2.zero, 0.8f);
            float after = Yaw;
            Hold(D, 0.5f);
            Assert.AreEqual(after, Yaw, 0.1f, "剛看完四周不能馬上被拉回去");
            Hold(Vector2.zero, 0.2f);
            game.Step(Frame, new FactoryInput { Recentre = true });
            Hold(Vector2.zero, 1.5f);
            Assert.AreEqual(0f, Mathf.DeltaAngle(Yaw, game.Player.transform.eulerAngles.y), 1f, "C 要回到背後");
            Assert.AreEqual(9f, game.View.Pitch, 1f, "上下角度也要回正");
            // 邊走邊轉：走的方向跟著彎
            Hold(W, 0.3f);
            var before = game.Player.Velocity;
            Look(Vector2.left, 0.6f, W);
            Assert.Greater(Vector3.Angle(before, game.Player.Velocity), 30f);
        }

        // ── 提示、選目標、回饋 ─────────────────────────────

        private string Keys()
        {
            var text = "";
            foreach (var hint in game.Hints()) text += $"[{hint.Key}]{hint.Words} ";
            return text;
        }

        [Test]
        public void CrateHintUsesTwoCharacterCarryVerb()
        {
            Put(new Vector3(-4.2f, .1f, 11.32f));
            StringAssert.Contains("[E]搬起 ", Keys());
            Press();
            Assert.IsNotNull(game.Hands.Load);
            StringAssert.Contains("[E]放下 ", Keys());
        }

        [Test]
        public void HintsAlwaysSayWhatEachKeyDoesNow()
        {
            Put(new Vector3(2.5f, 0.1f, 22.7f));
            StringAssert.Contains("[E]拿起 ", Keys());
            StringAssert.Contains("[Q]換抓的東西", Keys());
            Assert.AreEqual(game.Hands.Target.GetComponent<Renderer>(), game.Glowing, "選中的東西要亮");
            var lit = game.Glowing;
            Press();
            Hold(Vector2.zero, 0.2f);
            StringAssert.Contains("[E]放下 ", Keys());
            StringAssert.Contains("[F]丟向靶子", Keys());
            StringAssert.Contains("[Q]換丟的目標", Keys());
            Assert.IsNull(game.Glowing);
            Assert.IsFalse(lit.HasPropertyBlock(), "沒選中就要恢復原色");
            var thrown = game.Hands.Small;
            game.Step(Frame, new FactoryInput { Toss = true });
            Hold(Vector2.zero, 0.05f);
            Assert.AreNotEqual(thrown, game.Hands.Target, "剛丟出去的不能馬上又被選");
            Hold(Vector2.zero, 1.2f);
            StringAssert.Contains("丟中了", game.Toast);
            Assert.IsFalse(game.ToastIsRefusal);
        }

        [Test]
        public void KeysThatCannotWorkExplainWhy()
        {
            Put(OpenFloor());
            Press();
            StringAssert.Contains("沒有可以抓", game.Toast);
            game.Step(Frame, new FactoryInput { Toss = true });
            StringAssert.Contains("沒有可以丟", game.Toast);
            var crate = game.World.Items.Find(item => item.Id == "W1-02.roof-crate");
            Assert.IsTrue(game.Hands.Grab(crate, HandSide.Right));
            game.Step(Frame, new FactoryInput { Jump = true });
            StringAssert.Contains("不能跳", game.Toast);
            Assert.IsTrue(game.ToastIsRefusal);
            game.Step(Frame, new FactoryInput { Toss = true });
            StringAssert.Contains("不能丟", game.Toast);
            Hold(Vector2.zero, 2.5f);
            Assert.AreEqual("", game.Toast, "訊息要自己消失");
        }

        [Test]
        public void GrabbingPrefersWhatThePlayerFaces()
        {
            var floor = OpenFloor();
            Put(floor);
            var ahead = Spool(1);
            var aside = Spool(2);
            ahead.transform.position = floor + new Vector3(0.9f, 0.1f, 0f);    // 粉寶面前
            aside.transform.position = floor + new Vector3(0f, 0.1f, 0.9f);    // 鏡頭前方
            Physics.SyncTransforms();
            game.Player.Teleport(floor, 90f);
            Hold(Vector2.zero, 0.2f);
            Assert.AreEqual(ahead, game.Hands.Target);
        }

        // ── 速度與跳躍 ─────────────────────────────

        [Test]
        public void SpeedsFollowThePriority()
        {
            var floor = OpenFloor();
            Put(floor);
            Hold(W, 1f);
            Assert.AreEqual(3.6f, game.Player.Velocity.magnitude, 0.05f);
            Hold(W, 1f, true);
            Assert.AreEqual(5.4f, game.Player.Velocity.magnitude, 0.05f);

            var spool = Spool(1);
            Assert.IsTrue(game.Hands.Grab(spool, HandSide.Right));
            for (int i = 0; i < 60; i++) game.Step(Frame, new FactoryInput { Move = W, Sprint = true, Aim = true });
            Assert.AreEqual(1.8f, game.Player.Velocity.magnitude, 0.05f, "精瞄比加速優先");
            game.Hands.PutDown(HandSide.Right);

            Put(floor);
            var crate = game.World.Items.Find(item => item.Id == "W1-02.roof-crate");
            Assert.IsTrue(game.Hands.Grab(crate, HandSide.Right));
            Hold(W, 1f, true);
            Assert.AreEqual(2f, game.Player.Velocity.magnitude, 0.05f, "搬大箱比加速優先");
            float high = At.y;
            for (int i = 0; i < 40; i++)
            {
                game.Step(Frame, new FactoryInput { Move = W, Sprint = true, Jump = true });
                Assert.Less(At.y, high + 0.05f, "搬大箱不能跳");
            }
        }

        // 兩塊平台隔開 gap，從各種起跳時機試，只要有一次過就算過得去
        private bool Crosses(float gap, bool sprint, float fps, float drop = 0f)
        {
            var edge = new Vector3(300f, 50f, 100f);
            var near = game.World.Blocks.Slab(game.transform, "Near", edge + new Vector3(0f, -0.5f, -6f), new Vector3(4f, 1f, 12f), Quaternion.identity, BlockTone.Ground);
            var far = game.World.Blocks.Slab(game.transform, "Far", edge + new Vector3(0f, -0.5f - drop, gap + 3f), new Vector3(4f, 1f, 6f), Quaternion.identity, BlockTone.Ground);
            Physics.SyncTransforms();
            bool crossed = false;
            for (float leave = -0.35f; leave <= 0.75f && !crossed; leave += 0.05f)   // 最後幾個是衝出邊緣後才按跳
            {
                Put(edge + new Vector3(0f, 0.05f, -5f));
                bool jumped = false;
                for (float t = 0f; t < 3.5f && At.y > edge.y - drop - 1.5f; t += 1f / fps)
                {
                    bool jump = !jumped && At.z - edge.z >= leave;
                    jumped |= jump;
                    game.Step(1f / fps, new FactoryInput { Move = W, Sprint = sprint, Jump = jump });
                    if (At.z > edge.z + gap + 0.5f && game.Player.Grounded) { crossed = true; break; }
                }
            }
            near.SetActive(false);
            far.SetActive(false);
            return crossed;
        }

        [TestCase(30f)]
        [TestCase(60f)]
        [TestCase(144f)]
        public void SprintJumpsStayUnderTheAbilityGap(float fps)
        {
            Assert.IsTrue(Crosses(1.5f, false, fps), "原本 1.5 m 的缺口用走的要跳得過");
            Assert.IsTrue(Crosses(1.5f, true, fps));
            // 2.8 m 留給之後的牽引；實測最遠 2.65 m
            Assert.IsFalse(Crosses(2.7f, false, fps));
            Assert.IsFalse(Crosses(2.7f, true, fps));
        }

        [Test]
        public void SprintCannotReachTheLineFromTheHouseRoof()
        {
            foreach (float z in new[] { 25.6f, 26.5f, 27.5f, 28.5f, 29.6f })
                foreach (float leave in new[] { 16.6f, 16.9f, 17.1f, 17.3f, 17.5f })
                {
                    Put(new Vector3(15.4f, 5.25f, z), 90f);
                    bool jumped = false;
                    for (int i = 0; i < 120; i++)
                    {
                        bool jump = !jumped && At.x >= leave;
                        jumped |= jump;
                        game.Step(Frame, new FactoryInput { Move = W, Sprint = true, Jump = jump });
                        Assert.IsFalse(game.Player.Grounded && At.x > 19f && At.y > 4.5f, $"從屋頂衝刺跳上輸送帶了（z {z}，起跳 {leave}）");
                    }
                }
        }

        [Test]
        public void WalkingAskewOnTheBeltDoesNotSlipOverTheRail()
        {
            foreach (bool sprint in new[] { false, true })
                foreach (float yaw in new[] { -80f, -100f, -65f, -45f, 45f, 80f, 135f })
                {
                    var middle = Vector3.Lerp(FactoryWorld.LineFoot, FactoryWorld.LineTop, 0.45f);
                    Put(middle + Vector3.up * 0.1f, yaw);
                    for (int i = 0; i < 120; i++)
                    {
                        game.Step(Frame, new FactoryInput { Move = W, Sprint = sprint });
                        if (At.x < 25f || At.x > 49f) break;
                        Assert.Less(Mathf.Abs(At.z - middle.z), 1.2f, $"偏 {yaw} 度走就掉下輸送帶（加速 {sprint}）");
                    }
                }
        }

        // 從雨棚和屋頂往十六個方向衝刺跳，落到新的高處就從那裡再試，直到沒有新地方
        [Test]
        public void NoRoofRouteReachesTheLineOrTheLamp()
        {
            var spots = new System.Collections.Generic.List<Vector3>();
            void Add(Vector3 at)
            {
                foreach (var spot in spots) if ((spot - at).sqrMagnitude < 0.64f) return;
                spots.Add(at);
                Assert.IsFalse(at.y > 4.9f, $"屋頂路線到得了 {at}，跟輸送帶一樣高了");
            }
            foreach (var roof in new[] { FactoryWorld.AwningAt, FactoryWorld.LowRoof, FactoryWorld.HighRoof + Vector3.left * 1.5f }) Add(roof + Vector3.up * 0.05f);
            var player = game.Player;
            for (int next = 0; next < spots.Count; next++)
                for (int turn = 0; turn < 16; turn++)
                    foreach (float wait in new[] { 0f, 0.2f, 0.5f })
                    {
                        player.Teleport(spots[next], turn * 22.5f);
                        for (int i = 0; i < 4; i++) player.Step(Frame, Vector3.zero, false);
                        var way = player.transform.forward;
                        bool jumped = false;
                        for (float t = 0f; t < 1.7f && At.y > 0.95f; t += Frame)
                        {
                            bool jump = !jumped && t >= wait;
                            jumped |= jump;
                            player.Step(Frame, way, jump, FactoryPlayer.SprintSpeed);
                            if (player.Grounded) Add(At);
                        }
                    }
            Assert.Greater(spots.Count, 40, "屋頂探索本身要還在");
        }

        // ── F、Q ─────────────────────────────

        private void HoldSpool(int number)
        {
            Put(new Vector3(2.5f, 0.1f, 22.9f));
            Assert.IsTrue(game.Hands.Grab(Spool(number), HandSide.Right));
            Hold(Vector2.zero, 0.3f);
        }

        [Test]
        public void KeyboardAloneHitsEveryBoard()
        {
            for (int i = 0; i < 3; i++)
            {
                HoldSpool(i + 1);
                Assert.IsNotNull(game.Hands.TossTarget);
                var chosen = game.World.Boards.Find(board => board == game.Hands.TossTarget);
                Assert.IsNotNull(chosen);
                Assert.IsFalse(chosen.Hit, "丟過的靶不再選");
                game.Step(Frame, new FactoryInput { Toss = true });
                Assert.IsTrue(game.Hands.Empty);
                Hold(Vector2.zero, 2f);
                Assert.IsTrue(chosen.Hit, "選中的靶要丟得中");
            }
            HoldSpool(1);
            Assert.IsNull(game.Hands.TossTarget, "全部丟中後就沒有目標");
        }

        [Test]
        public void SwitchKeyCyclesBoardsAndTheChoiceStays()
        {
            HoldSpool(1);
            int count = game.Hands.TossChoices;
            Assert.AreEqual(3, count);
            var seen = new System.Collections.Generic.HashSet<IThrowTarget>();
            for (int i = 0; i < count; i++)
            {
                game.Step(Frame, new FactoryInput { Switch = true });
                seen.Add(game.Hands.TossTarget);
            }
            Assert.AreEqual(count, seen.Count, "Q 要輪得到每一個");
            game.Step(Frame, new FactoryInput { Switch = true });
            var chosen = game.Hands.TossTarget;
            Hold(A, 0.3f);
            Hold(D, 0.3f);
            Assert.AreEqual(chosen, game.Hands.TossTarget, "手選的不能自己跳掉");
        }

        [Test]
        public void WallsHideTargetsAndTossesNeverPassThem()
        {
            var floor = OpenFloor(40f);
            var spool = Spool(1);
            Put(floor);
            game.World.Blocks.Box(game.transform, "Test wall", floor + new Vector3(0f, -0.1f, 0.5f), new Vector3(8f, 5f, 0.2f), BlockTone.Wall);
            var goal = new Target { AimAt = floor + new Vector3(0f, 1f, 4f) };
            game.World.ThrowTargets.Add(goal);
            Physics.SyncTransforms();
            Hold(W, 0.6f);   // 貼著牆
            Assert.IsTrue(game.Hands.Grab(spool, HandSide.Right));
            Hold(Vector2.zero, 0.2f);
            Assert.IsNull(game.Hands.TossTarget, "牆後面的不能選");
            game.Step(Frame, new FactoryInput { Toss = true });
            for (int i = 0; i < 120; i++)
            {
                game.Step(Frame, default);
                Assert.Less(spool.transform.position.z, floor.z + 0.5f, "不能穿牆");
            }

            // 沒有牆、目標突然失效：立刻放掉，F 改成往前丟
            Put(floor + Vector3.back * 6f);
            goal.AimAt = floor + new Vector3(0f, 1f, -2f);
            Assert.IsTrue(game.Hands.Grab(spool, HandSide.Left));
            Hold(Vector2.zero, 0.2f);
            Assert.AreEqual(goal, game.Hands.TossTarget);
            goal.Gone = true;
            game.Step(Frame, default);
            Assert.IsNull(game.Hands.TossTarget);
            float from = At.z;
            game.Step(Frame, new FactoryInput { Toss = true });
            Hold(Vector2.zero, 0.5f);
            Assert.Greater(spool.transform.position.z, from + 1.5f, "沒有目標就往前拋");
        }

        private sealed class Target : IThrowTarget
        {
            public bool Gone;
            public string Title => "測試目標";
            public Vector3 AimAt { get; set; }
            public bool Wants(FactoryItem item) => !Gone;
        }

        // ── 只用鍵盤走完一圈 ─────────────────────────────

        // 跟真人一樣：看畫面決定按哪幾顆鍵（八方向），方向還對就不換，偏太多才放開重按
        private readonly System.Text.StringBuilder trail = new System.Text.StringBuilder();

        private void Go(float x, float z, bool jump = false, bool sprint = false, float near = 0.45f)
        {
            Vector2 keys = Vector2.zero;
            float spent = 0f, sinceChoice = 1f;
            while (true)
            {
                var away = new Vector3(x - At.x, 0f, z - At.z);
                if (away.magnitude < near && game.Player.Grounded) break;
                float want = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
                float walking = game.Follow.MoveYaw + Mathf.Atan2(keys.x, keys.y) * Mathf.Rad2Deg;
                sinceChoice += Frame;
                if (keys == Vector2.zero || (sinceChoice > 0.12f && Mathf.Abs(Mathf.DeltaAngle(walking, want)) > 14f))
                {
                    game.Step(Frame, default);
                    float local = Mathf.Round(Mathf.DeltaAngle(Yaw, want) / 45f) * 45f * Mathf.Deg2Rad;
                    keys = new Vector2(Mathf.Round(Mathf.Sin(local)), Mathf.Round(Mathf.Cos(local)));
                    sinceChoice = 0f;
                }
                game.Step(Frame, new FactoryInput { Move = keys, Jump = jump && sinceChoice > 0.05f, Sprint = sprint });
                if (sinceChoice > 0.05f) jump = false;
                spent += Frame;
                Assert.Less(spent, 25f, $"卡住了：要去 ({x}, {z})，停在 {At}，鏡頭 {Yaw:F0}；走過 {trail}");
            }
            trail.Append($"{At:F1} ");
        }

        private void Press() => game.Step(Frame, new FactoryInput { Use = true });

        [TestCase(false)]
        [TestCase(true)]
        public void WholeTripWithoutTouchingTheMouse(bool sprint)
        {
            Hold(Vector2.zero, 0.3f);
            Go(-0.8f, 0.6f);
            Press();
            Assert.IsNotNull(game.Hands.Small, "撿木扣");
            Go(0.8f, 1.5f);
            StringAssert.Contains("[E]裝上 ", Keys());
            Press();
            Assert.IsTrue(game.World.Latch.Filled);
            Hold(Vector2.zero, 1.2f);

            Go(-1.6f, 8f, sprint: sprint);
            Go(1.8f, 20f, sprint: sprint);
            Go(1.8f, 22.9f);
            Press();
            Assert.IsNotNull(game.Hands.Small, "撿線軸");
            Hold(W, 0.15f);
            if (Mathf.Abs(Mathf.DeltaAngle(Yaw, 0f)) > 40f) Assert.Fail($"鏡頭沒有朝著靶：{Yaw:F0}");
            Assert.IsNotNull(game.Hands.TossTarget, "走過去就該選得到靶");
            game.Step(Frame, new FactoryInput { Toss = true });
            Hold(Vector2.zero, 1.5f);
            Assert.IsTrue(game.World.Boards.Exists(board => board.Hit));

            Go(6f, 20f, sprint: sprint);
            Go(15.8f, 20.1f, sprint: sprint);
            Go(19.4f, 20.2f, true);
            Go(21f, 20f);
            Go(38f, 20f, sprint: sprint);
            Go(51f, 20f, sprint: sprint);
            Go(52.3f, 33f, sprint: sprint);
            Go(51.8f, 36f);
            Go(46f, 36f);
            Go(24f, 36f, sprint: sprint);
            Go(21f, 35.6f);
            Go(21f, 14.4f, sprint: sprint);
            Go(12.75f, 17.07f, near: 0.2f);
            Go(9.8f, 18.1f, true, sprint);
            Go(0.4f, 21f, sprint: sprint);
            Assert.IsTrue(game.HasTreasure, $"拿到燈；走過 {trail}");
            Go(-4f, 21.5f);
            Go(-3.8f, 18f);
            Go(-1.6f, 12f, sprint: sprint);
            Go(-1.6f, 0f, sprint: sprint);
            Assert.AreEqual(FactoryLeg.Done, game.Leg);
            Assert.AreEqual(0, game.Returns, "不應該掉出地圖");
        }

        [Test]
        public void ReturnKeyClearsTheFollowState()
        {
            Hold(D, 0.8f);
            game.Step(Frame, new FactoryInput { Return = true });
            float yaw = Yaw;
            Hold(Vector2.zero, 1f);
            Assert.AreEqual(yaw, Yaw, 0.01f);
            Assert.IsFalse(game.Follow.Following);
            Hold(W, 0.3f);
            float walk = Mathf.Atan2(game.Player.Velocity.x, game.Player.Velocity.z) * Mathf.Rad2Deg;
            Assert.AreEqual(0f, Mathf.DeltaAngle(yaw, walk), 3f, "復位後 W 就是畫面前方");
        }
    }
}
