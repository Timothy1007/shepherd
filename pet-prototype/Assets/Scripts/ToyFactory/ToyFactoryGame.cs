using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto.ToyFactory
{
    public struct FactoryInput
    {
        public Vector2 Move, Look;
        public Vector2 LookKeys;                // 方向鍵：x 右、y 上
        public float Zoom;
        public bool Jump, Return;
        public bool Use, Switch, Toss, Sprint, Recentre;   // E、Q、F、按住 Shift、C
        public bool Aim, Throw;   // 選用的滑鼠精瞄：按住右鍵、再按左鍵
    }

    /// <summary>復位用的區域，照實際站的地方記，不管走的順序。</summary>
    public enum FactoryPlace { Home, Village, Yard, Line }

    /// <summary>這一圈走到哪裡。只給提示用，先逛別的地方也不會卡住。</summary>
    public enum FactoryLeg { ToVillage, ToYard, ToLine, ToTreasure, ToHome, Done }

    /// <summary>
    /// 舊玩偶王國灰盒的入口。掛在 Assets/Scenes/ToyFactoryGreybox.unity，按 Play 就會自己蓋好。
    /// 跟 PetPrototype、三顆陶土球完全分開，只借用固定距離的第三人稱鏡頭。
    /// </summary>
    public sealed partial class ToyFactoryGame : MonoBehaviour
    {
        // 戶外比工坊寬，拉遠一點才看得到路；盒子裡面維持工坊大廳的距離
        private const float OutdoorArm = 3.9f, HomeArm = 3.1f;
        private const float StartPitch = 9f;            // 比工坊平：一開場就看得到高處的寶物
        private const float LookDegrees = 1.2f, LookMax = 25f, ZoomShare = 0.05f;
        private const float PickupReach = 1.1f, LampPickup = 1.5f;
        private const float CarriedSize = 0.45f;         // 帶在身邊時縮小放旁邊，不擋鏡頭
        private const float LabelRange = 30f;
        private const float LongestFrame = 0.05f;       // 卡頓時不要一步跨太遠穿過薄板

        public FactoryWorld World { get; private set; }
        public FactoryPlayer Player { get; private set; }
        public FactoryHands Hands { get; private set; }
        public FactorySightline Sightline { get; private set; }
        public PetThirdPersonCamera View { get; private set; }
        public FactoryFollow Follow { get; } = new FactoryFollow();
        public Camera Eye { get; private set; }
        public FactoryLeg Leg { get; private set; }
        public FactoryPlace Place { get; private set; }
        public bool HasTreasure { get; private set; }
        public bool HasSideTreasure { get; private set; }
        public float Clock { get; private set; }
        public int Returns { get; private set; }

        private Vector3 safeSpot;
        private float safeYaw;
        private bool looking;
        private SimulationMode oldSimulation;
        private Transform targetMark, landingMark;

        private void Awake() => Build();

        /// <summary>Awake 會呼叫；EditMode 測試沒有 Awake，自己呼叫。</summary>
        public void Build()
        {
            if (World != null) return;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.34f);
            World = new FactoryWorld(transform);
            Player = FactoryPlayer.Create(transform, FactoryWorld.Start, World.Blocks);
            Hands = new FactoryHands(Player, World);
            Sightline = new FactorySightline(World.Blocks.Floors);
            targetMark = World.Blocks.Slab(transform, "Target mark", Vector3.zero, Vector3.one * 0.12f, Quaternion.identity, BlockTone.Treasure, false).transform;
            landingMark = World.Blocks.Drum(transform, "Landing mark", Vector3.zero, 0.22f, 0.03f, BlockTone.Treasure, false).transform;
            ListenForFeedback();
            // 物理跟著 Step 走：主角、手和丟出去的東西同一拍，測試也能照樣重播
            oldSimulation = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            Eye = new GameObject("Factory camera") { tag = "MainCamera" }.AddComponent<Camera>();
            Eye.transform.SetParent(transform, false);
            Eye.gameObject.AddComponent<AudioListener>();
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(0.78f, 0.84f, 0.88f);
            Eye.farClipPlane = 120f;
            View = new PetThirdPersonCamera();
            FaceCamera(0f);
            Physics.SyncTransforms();
            Keep(FactoryWorld.Start, 0f);
            Aim(0f);
        }

        private void FaceCamera(float yaw)
        {
            View.Begin(yaw);
            Follow.Reset(yaw);
            View.Look(new Vector2(0f, PetThirdPersonCamera.StartPitch - StartPitch), 0f);
        }

        private void Update()
        {
            Step(Mathf.Min(Time.deltaTime, LongestFrame), ReadInput());
        }

        private FactoryInput ReadInput()
        {
            var input = new FactoryInput
            {
                // 不用 Horizontal／Vertical：那兩個軸也包含方向鍵，方向鍵現在拿來看四周
                Move = Pair(KeyCode.A, KeyCode.D, KeyCode.S, KeyCode.W),
                LookKeys = Pair(KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.DownArrow, KeyCode.UpArrow),
                Zoom = Input.mouseScrollDelta.y,
                Jump = Input.GetKeyDown(KeyCode.Space),
                Return = Input.GetKeyDown(KeyCode.R),
                Use = Input.GetKeyDown(KeyCode.E),
                Switch = Input.GetKeyDown(KeyCode.Q),
                Toss = Input.GetKeyDown(KeyCode.F),
                Recentre = Input.GetKeyDown(KeyCode.C),
                Sprint = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift),
                Aim = looking && Input.GetMouseButton(1),
                Throw = looking && Input.GetMouseButtonDown(0),
            };
            if (looking && (Input.GetKeyDown(KeyCode.Escape) || !Application.isFocused)) HoldCursor(false);
            else if (!looking && Input.GetMouseButtonDown(0)) HoldCursor(true);
            else if (looking)
                input.Look = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * LookDegrees, LookMax);
            return input;
        }

        private static Vector2 Pair(KeyCode left, KeyCode right, KeyCode down, KeyCode up) => new Vector2(
            (Input.GetKey(right) ? 1f : 0f) - (Input.GetKey(left) ? 1f : 0f), (Input.GetKey(up) ? 1f : 0f) - (Input.GetKey(down) ? 1f : 0f));

        private void HoldCursor(bool hold)
        {
            looking = hold;
            Cursor.lockState = hold ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !hold;
        }

        public void Step(float dt, FactoryInput input)
        {
            if (Leg != FactoryLeg.Done) Clock += dt;
            input.Look += Follow.KeyLook(input.LookKeys, dt);
            if (input.Jump && Hands.Load != null) Hands.Refuse("搬著大箱子不能跳，按 E 放下");
            View.Look(Hands.TakeLook(input.Look, View.Pitch, input.Aim), input.Zoom * ZoomShare);
            Follow.ReadKeys(input.Move, input.Look, View.Yaw, Hands.Aiming, dt);
            var heading = Quaternion.Euler(0f, Follow.MoveYaw, 0f) * new Vector3(input.Move.x, 0f, input.Move.y);
            heading = Vector3.ClampMagnitude(heading, 1f);
            float speed = Hands.Load != null ? FactoryHands.LoadSpeed : Hands.Aiming ? FactoryHands.AimSpeed
                : input.Sprint ? FactoryPlayer.SprintSpeed : FactoryPlayer.RunSpeed;
            Player.Step(dt, heading, input.Jump, speed, Hands.Aiming ? View.Yaw : Hands.Facing);
            if (input.Recentre) Follow.Recentre(Player.transform.eulerAngles.y);
            View.Look(Follow.Turn(Player.Velocity, View.Yaw, View.Pitch, StartPitch, Hands.Aiming, dt), 0f);
            if (input.Return || Player.transform.position.y < FactoryWorld.FallLevelAt(Player.transform.position)) GoBack();
            Hands.Step(dt, input, View.Yaw, heading);
            Simulate(dt);
            WatchItems();
            World.MoveLid(dt);
            Progress();
            CarryPrizes(dt);
            Aim(dt);
            Hands.Aim(Eye, View.Arm, input.Throw);
            Hands.Toss(Eye, input.Switch, input.Toss && !Hands.Aiming);
            ShowMarks(dt);
            ShowFeedback(dt);
        }

        private static void Simulate(float dt)
        {
            if (dt <= 0f) return;
            int parts = Mathf.CeilToInt(dt / 0.02f);
            for (int i = 0; i < parts; i++) Physics.Simulate(dt / parts);
        }

        private void WatchItems()
        {
            foreach (var item in World.Items)
            {
                if (item.Held || item.Locked) continue;
                var at = item.transform.position;
                if (at.y < FactoryWorld.FallLevelAt(at)) item.GoHome();
                foreach (var board in World.Boards) board.Check(item);
                foreach (var socket in World.Sockets)
                    if (socket.Fits(item) && Vector3.Distance(at, socket.Point.position) < FactorySocket.SnapReach) { socket.Fill(item); break; }
            }
            if (World.LidOpen) return;
            // 木扣丟到盒子外面就撿不到了，送回原位。人如果先出去了，盒蓋自己倒下來，才回得了家
            if (!World.Button.Held && !FactoryWorld.InHome(World.Button.transform.position)) World.Button.GoHome();
            if (Player.transform.position.z > 6f) World.OpenLid();
        }

        private void ShowMarks(float dt)
        {
            // 同一個黃色方塊：空手時指會抓的東西，拿著小東西時指 F 會丟的地方
            bool tossing = Hands.TossTarget != null;
            targetMark.gameObject.SetActive(tossing || Hands.Target != null);
            targetMark.localScale = Vector3.one * (tossing ? 2f : 1f);   // 丟的目標比較遠，標記放大
            targetMark.Rotate(0f, 120f * dt, 0f);
            if (tossing) targetMark.position = Hands.TossTarget.AimAt + Vector3.up * 0.65f;
            else if (Hands.Target != null)
            {
                var box = Hands.Target.Shape.bounds;
                targetMark.position = new Vector3(box.center.x, box.max.y + 0.22f, box.center.z);
            }
            landingMark.gameObject.SetActive(Hands.Aiming);
            if (Hands.Aiming) landingMark.SetPositionAndRotation(Hands.Landing, Quaternion.FromToRotation(Vector3.up, Hands.LandingFace));
        }

        /// <summary>回到上一個記住的位置。</summary>
        private void GoBack()
        {
            Returns++;
            Hands.ReturnAll();
            Player.Teleport(safeSpot, safeYaw);
            FaceCamera(safeYaw);
        }

        private void Keep(Vector3 at, float yaw)
        {
            safeSpot = at + Vector3.up * 0.05f;
            safeYaw = yaw;
        }

        private void Progress()
        {
            var at = Player.transform.position;
            if (!HasTreasure && Reached(at, FactoryWorld.LampReach, LampPickup))
            {
                HasTreasure = true;
                Tell("拿到小夜燈了！");
                sounds.Play(FactorySound.Success);
                World.Treasure.localScale = Vector3.one * CarriedSize;
                Leg = FactoryLeg.ToHome;   // 不管前面怎麼走，拿到就是要回家
                Place = FactoryPlace.Line;
                Keep(FactoryWorld.TreasureAt + Vector3.left * 1.2f, 180f);
            }
            if (!HasSideTreasure && Reached(at, FactoryWorld.SideTreasureAt, PickupReach))
            {
                HasSideTreasure = true;
                Tell("拿到支路小寶物了！");
                sounds.Play(FactorySound.Success);
                World.SideTreasure.localScale = Vector3.one * CarriedSize;
            }
            if (Player.Grounded) Enter(PlaceAt(at));
        }

        /// <summary>不在任何一區（坡道、屋頂、半路）就回傳現在的區域，安全點不變。</summary>
        private FactoryPlace PlaceAt(Vector3 at)
        {
            if (FactoryWorld.InHome(at)) return FactoryPlace.Home;
            if (at.x > FactoryWorld.CliffX && at.y < FactoryWorld.YardLevel + 1f) return FactoryPlace.Yard;
            if (Reached(at, FactoryWorld.LineTop, 2.5f)) return FactoryPlace.Line;
            bool village = at.x < FactoryWorld.CliffX && at.z > 12f && at.y > -0.5f && at.y < 1f;
            // 從輸送帶掉回聚落、燈還沒拿：安全點留在上面，按 R 就能重來，不用再爬一次
            if (village && (Place != FactoryPlace.Line || HasTreasure)) return FactoryPlace.Village;
            return Place;
        }

        private void Enter(FactoryPlace next)
        {
            if (next == FactoryPlace.Home && HasTreasure) Leg = FactoryLeg.Done;
            if (next == Place) return;
            Place = next;
            switch (next)
            {
                case FactoryPlace.Home: Keep(FactoryWorld.Start, 0f); break;
                case FactoryPlace.Village: Keep(FactoryWorld.Plaza + Vector3.up * 0.05f, 90f); break;
                case FactoryPlace.Yard: Keep(new Vector3(38f, FactoryWorld.YardLevel, 20f), 90f); break;
                case FactoryPlace.Line: Keep(new Vector3(22f, FactoryWorld.LineLevel, 36f), 180f); break;
            }
            // 區域的順序跟路線一樣；提示只往前，不會因為回頭走又倒退
            if (!HasTreasure && (int)next > (int)Leg) Leg = (FactoryLeg)(int)next;
        }
        // 高度也要對：站在寶物正下方的廣場上不能算拿到
        private static bool Reached(Vector3 at, Vector3 goal, float reach)
        {
            var away = at - goal;
            return Mathf.Abs(away.y) < 1.4f && new Vector2(away.x, away.z).sqrMagnitude < reach * reach;
        }

        private void CarryPrizes(float dt)
        {
            const float turn = 60f;
            World.Treasure.Rotate(Vector3.up, turn * dt, Space.World);
            World.SideTreasure.Rotate(Vector3.up, turn * dt, Space.World);
            var back = Player.transform;
            if (Leg == FactoryLeg.Done)
            {
                World.Treasure.localScale = Vector3.one;
                World.Treasure.position = FactoryWorld.HomeSpot + Vector3.up * 1.05f;
                if (HasSideTreasure) World.SideTreasure.position = FactoryWorld.HomeSpot + new Vector3(-0.8f, 0.45f, 0.3f);
                return;
            }
            float ease = 1f - Mathf.Exp(-8f * dt);
            if (HasTreasure) World.Treasure.position = Vector3.Lerp(World.Treasure.position, back.position + back.right * 0.6f + Vector3.up * 0.95f, ease);
            if (HasSideTreasure) World.SideTreasure.position = Vector3.Lerp(World.SideTreasure.position, back.position - back.right * 0.55f + Vector3.up * 0.95f, ease);
        }

        private void Aim(float dt)
        {
            var at = Player.transform.position;
            float above = at.y - Player.GroundLevel;
            if (!Player.Grounded && above > 0f && above < FactoryPlayer.JumpHeight + 0.1f) at.y = Player.GroundLevel;
            View.Place(Eye, at, FactoryWorld.InHome(at) ? HomeArm : OutdoorArm, dt);
            Sightline.Refresh(Eye.transform.position, Player.transform.position + Vector3.up * FactoryPlayer.Height * 0.6f, dt);
            foreach (var words in World.Labels)
            {
                words.transform.rotation = Eye.transform.rotation;
                // 字不會被東西擋住：盒蓋關著時只留家裡的字和遠處的燈，不然外面的字會浮在蓋子上
                bool inside = World.LidOpen || words == World.LampLabel || words.transform.position.z < 5f;
                words.gameObject.SetActive(inside && (words.transform.position - at).sqrMagnitude < LabelRange * LabelRange);
            }
        }

        private void OnDisable()
        {
            if (looking) HoldCursor(false);
            if (World != null) Physics.simulationMode = oldSimulation;
        }

        private void OnDestroy()
        {
            sounds?.Release();
            Sightline?.Release();
            World?.Blocks.Release();
        }
    }
}
