using System;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public enum SidePose { Walk, Climb, Mantle, Return }
    /// <summary>鏡頭所在層：地面、維修台、出貨口。</summary>
    public enum SideBand { Floor, Deck, Shelf }

    public struct SideInput
    {
        public float X, Y;
        public bool Jump, Use;
        public SideInput(float x, float y = 0f, bool jump = false, bool use = false) { X = x; Y = y; Jump = jump; Use = use; }
    }

    /// <summary>
    /// 橫版包裝間第一段的玩法。只有規則、碰撞和灰盒，畫面由 GPT 的橫版場景接手。
    /// 座標照 docs/design/SIDE_PLAY_HANDOFF.md：X 向右、Y 向上、Z 固定。
    /// </summary>
    public sealed partial class SideTraversal : MonoBehaviour
    {
        public const float Lane = 5.4f, StartX = -4.35f, Bound = 9f, WalkSpeed = 3.5f;
        public const float LadderX = -7.2f, DeckTop = 3.3f, DeckLeft = -9.5f, DeckRight = -4.7f;
        public const float DockLeft = 0.35f, DockRight = 3.65f, ExitTop = 7.5f, ExitHalf = 0.72f;
        private static float DockTop => SideHoist.Top.y;

        private const float ClimbSpeed = 2f, SnapSpeed = 5f;
        private const float LadderReach = 0.75f;     // 梯子寬 1.35 m，站在梯子前面就抓得到
        internal const float PackingDeckEnd = -5.68f; // 1.18 m run-up gap before the lift
        private const float CallReach = 1.8f;        // 離維修台右端多近可以叫吊台
        private const float DescendFrom = 2.8f;      // 短台右側才提示搭下去
        private const float RideMargin = 0.25f;      // 開動時離台邊至少這麼遠，不會在半路走下去
        private const float MantleReach = 0.95f, MantleTime = 0.5f;
        private const float CatchBelow = 6.9f;       // 跳過頭往下掉時，低於出貨口 0.6 m 內還抓得到
        private const float FootSlack = 0.05f;
        private const float HighFall = 4.5f;         // 從這以上掉下來才送回去；維修台旁邊就有梯子，自己落地就好
        private const float FallCatch = 2.2f;        // 掉這麼多就接住，不用等摔到地上
        private const float ReturnTime = 0.5f;

        private readonly FactoryBlocks blocks = new FactoryBlocks();
        private FactorySounds sounds;
        private BoxCollider deck, dock, exit, hoistDeck;
        private Transform hoistLook;
        private Vector2 mantleFrom;
        private float poseTime, safeX, safeY;
        private bool built, returned;

        public FactoryPlayer Player { get; private set; }
        public SideHoist Hoist { get; } = new SideHoist();
        public SidePose Pose { get; private set; }
        public Vector2 Position => Player.transform.position;
        /// <summary>1 朝右，-1 朝左。</summary>
        public int Facing { get; private set; } = 1;
        /// <summary>這一步爬梯的方向與速度（m/s），停在梯子上是 0。</summary>
        public float ClimbVelocity { get; private set; }
        /// <summary>翻上出貨口的進度 0–1。</summary>
        public float MantleProgress => Pose == SidePose.Mantle ? Mathf.Clamp01(poseTime / MantleTime) : 0f;
        public bool Riding { get; private set; }
        public bool Arrived { get; private set; }
        /// <summary>雙手有沒有抓著東西；抓點就是 Player.HandLeft／HandRight 的世界座標。</summary>
        public bool Gripping => Pose == SidePose.Climb || Pose == SidePose.Mantle;
        /// <summary>鏡頭該對準的腳底高度，原地跳不會動。</summary>
        public float CameraLevel => Player.GroundLevel;
        public SideBand Band => CameraLevel < 2.2f ? SideBand.Floor : CameraLevel < 5.6f ? SideBand.Deck : SideBand.Shelf;
        public event Action OnArrive, OnReturn;

        private void Awake() => Build();

        public void Build()
        {
            if (built) return;
            built = true;
            sounds = new FactorySounds(gameObject);
            Block("Ground", -10f, 10f, 0f, 1f, BlockTone.Ground);
            Block("Wall left", -10.2f, -Bound - FactoryPlayer.Radius, 12f, 12f, BlockTone.Wall);
            Block("Wall right", Bound + FactoryPlayer.Radius, 10.2f, 12f, 12f, BlockTone.Wall);
            deck = Block("Maintenance deck", DeckLeft, standalone ? DeckRight : PackingDeckEnd, DeckTop, 0.26f, BlockTone.Path);
            dock = Block("Dock", DockLeft, DockRight, DockTop, 0.26f, BlockTone.Path);
            exit = Block("Exit", -ExitHalf, ExitHalf, ExitTop, 0.18f, BlockTone.Safe);
            hoistDeck = Block("Hoist", -SideHoist.HalfWidth, SideHoist.HalfWidth, 0f, 0.26f, BlockTone.Movable);
            hoistLook = hoistDeck.transform.parent;
            Player = FactoryPlayer.Create(transform, new Vector3(StartX, 0.02f, Lane), blocks);
            BuildView();
            Restart();
        }

        // 每個台面的父節點放在台面高度，吊台整組移動時只要搬父節點
        private BoxCollider Block(string label, float left, float right, float top, float thick, BlockTone tone)
        {
            var root = new GameObject(label).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3((left + right) * 0.5f, top, Lane);
            return blocks.Slab(root, label + " look", Vector3.down * thick * 0.5f, new Vector3(right - left, thick, 1.6f), Quaternion.identity, tone)
                .GetComponent<BoxCollider>();
        }

        public void Restart()
        {
            Hoist.Reset();
            PlaceHoist();
            Riding = Arrived = returned = false;
            Facing = 1;
            Enter(SidePose.Walk);
            safeX = StartX;
            safeY = 0f;
            Player.Teleport(new Vector3(StartX, 0.02f, Lane), 90f);
            ResetView();
        }

        public void Step(SideInput input, float dt)
        {
            poseTime += dt;
            MoveHoist(dt);
            SolidUnderfoot();
            if (Pose == SidePose.Walk && input.Use) Use();
            if (Pose == SidePose.Walk && input.Y != 0f && Player.Grounded && LadderNear() && (input.Y > 0f) == (Position.y < 1f)) Enter(SidePose.Climb);
            switch (Pose)
            {
                case SidePose.Walk: Walk(input, dt); break;
                case SidePose.Climb: Climb(input, dt); break;
                case SidePose.Mantle: Mantle(); break;
                default: Return(); break;
            }
            PlaceHands();
        }

        private void Enter(SidePose next)
        {
            Pose = next;
            poseTime = ClimbVelocity = 0f;
            if (next == SidePose.Climb || next == SidePose.Mantle) sounds.Play(FactorySound.Grab);
        }

        // ── E 能做什麼 ─────────────────────────────

        /// <summary>現在按 E 會發生的事；沒有就是 null。at 是提示要標的位置。</summary>
        public string UseHint(out Vector3 at)
        {
            at = Vector3.zero;
            if (Pose != SidePose.Walk || !Player.Grounded) return null;
            if (LadderNear())
            {
                at = new Vector3(LadderX, Position.y + 1.35f, Lane);
                return Position.y < 1f ? "爬上" : "爬下";
            }
            if (Hoist.Moving) return null;
            if (OnHoist())
            {
                // 剛到站時不提示下降，不然畫面上唯一的提示會叫人走回頭路
                if (Hoist.AtTop && Position.x < DescendFrom && standalone) return null;
                at = new Vector3(Hoist.At.x, Hoist.At.y + 1.5f, Lane);
                return Hoist.AtBottom ? "啟動" : "下降";
            }
            bool waiting = Hoist.AtTop && Level(DeckTop) && Position.x > (standalone ? DeckRight : PackingDeckEnd) - CallReach;
            if (!waiting && !(Hoist.AtBottom && Level(standalone ? DockTop : ExitTop))) return null;
            at = new Vector3(Position.x, Position.y + 1.35f, Lane);
            return "叫來";
        }

        private void Use()
        {
            string verb = UseHint(out _);
            if (verb == null) return;
            if (LadderNear()) { Enter(SidePose.Climb); return; }
            Riding = OnHoist();
            Hoist.Go();
            sounds.Play(FactorySound.PutDown);
        }

        private bool Level(float top) => Mathf.Abs(Position.y - top) < 0.12f;
        private bool LadderNear() => Mathf.Abs(Position.x - LadderX) < LadderReach && (Level(0f) || Level(DeckTop));
        private bool OnHoist() => Level(Hoist.At.y) && Mathf.Abs(Position.x - Hoist.At.x) <= SideHoist.HalfWidth;
        private bool OverDock() => standalone && Position.y > DockTop - 0.12f && Position.x > DockLeft - 0.2f && Position.x < DockRight + 0.2f;

        // ── 吊台 ─────────────────────────────

        private void MoveHoist(float dt)
        {
            if (Hoist.Moving && !Riding && Pose == SidePose.Walk && Player.Grounded && OnHoist() && !OverDock()) Riding = true;   // 跳上正在回來的吊台
            var moved = Hoist.Step(dt, Riding);
            if (moved == Vector2.zero) { Riding &= Hoist.Moving; return; }
            // 往上先抬人再抬台、往下反過來，腳才不會卡進台面
            if (moved.y <= 0f) PlaceHoist();
            if (Riding)
            {
                float x = Position.x + moved.x, room = SideHoist.HalfWidth - RideMargin;
                float inside = Mathf.Clamp(x, Hoist.At.x - room, Hoist.At.x + room);
                moved.x += Mathf.MoveTowards(x, inside, SnapSpeed * dt) - x;
                Player.Shape.Move(moved);
            }
            if (moved.y > 0f) PlaceHoist();
            Riding &= Hoist.Moving;
        }

        private void PlaceHoist()
        {
            hoistLook.localPosition = new Vector3(Hoist.At.x, Hoist.At.y, Lane);
            Physics.SyncTransforms();
        }

        // 單向平台：腳在台面上方才踩得到，從下面和梯子都能穿過去。
        // 只有獨立試驗場保留短台和自動翻上。包裝間全程由吊台本身承重。
        private void SolidUnderfoot()
        {
            float foot = Position.y + FootSlack;
            deck.enabled = Pose != SidePose.Climb && foot >= DeckTop;
            exit.enabled = standalone && foot >= ExitTop;
            dock.enabled = standalone && !Riding && foot >= DockTop;
            hoistDeck.enabled = Riding || ((!standalone || !Hoist.AtTop) && !OverDock() && foot >= Hoist.At.y);
        }

        // ── 走、爬、翻 ─────────────────────────────

        private void Walk(SideInput input, float dt)
        {
            float x = Mathf.Clamp(input.X, -1f, 1f);
            if (x != 0f) Facing = x > 0f ? 1 : -1;
            if (Riding)
            {
                if (!standalone) input.Jump=false;
                // 開動中不會走出台邊
                float room = SideHoist.HalfWidth - RideMargin, off = Position.x - Hoist.At.x;
                if (off * x > 0f && Mathf.Abs(off) >= room) x = 0f;
            }
            Player.Step(dt, Vector3.right * x, input.Jump, WalkSpeed);
            float drift = Lane - Player.transform.position.z;
            if (Mathf.Abs(drift) > 0.001f) Player.Shape.Move(Vector3.forward * drift);
            if (standalone && CanMantle(x))
            {
                mantleFrom = Position;
                Enter(SidePose.Mantle);
                return;
            }
            if (Player.Grounded) Landed();
            else if (safeY > (standalone ? HighFall : DockTop - FootSlack) && !Riding && Position.y < safeY - FallCatch)
            {
                returned = false;
                Enter(SidePose.Return);
                sounds.Play(FactorySound.Refuse);
            }
        }

        // 往出貨口走就會自己抓上去，不用跳；跳歪了往下掉時也抓得到
        private bool CanMantle(float x)
        {
            float side = Position.x;
            bool toward = x * side < 0f && Mathf.Abs(side) < MantleReach;
            return toward && !Hoist.Moving && Player.Velocity.y <= 0.01f && Position.y > CatchBelow && Position.y < ExitTop - FootSlack;
        }

        private void Landed()
        {
            safeY = Position.y;
            safeX = Position.x;
            if (Arrived || !Level(ExitTop) || (standalone && Mathf.Abs(Position.x) > ExitHalf + 0.1f)) return;
            Arrived = true;
            Riding = false;
            sounds.Play(FactorySound.Success);
            OnArrive?.Invoke();
        }

        private void Climb(SideInput input, float dt)
        {
            if (input.Jump)
            {
                Enter(SidePose.Walk);   // 放手，直接落到梯腳
                return;
            }
            var at = Player.transform.position;
            at.x = Mathf.MoveTowards(at.x, LadderX, SnapSpeed * dt);
            float before = at.y;
            at.y = Mathf.Clamp(at.y + input.Y * ClimbSpeed * dt, 0f, DeckTop);
            Player.Teleport(at, 0f);
            ClimbVelocity = dt > 0f ? (at.y - before) / dt : 0f;
            bool top = at.y >= DeckTop && input.Y > 0f, foot = at.y <= 0f && input.Y < 0f;
            if (!top && !foot) return;
            Player.Teleport(new Vector3(at.x, at.y + 0.02f, Lane), 90f * Facing);
            Enter(SidePose.Walk);
        }

        private void Mantle()
        {
            float t = MantleProgress;
            // 先往上、再往裡，看起來才像翻過邊緣
            float up = Mathf.SmoothStep(0f, 1f, t / 0.65f), over = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 0.7f);
            Player.Teleport(new Vector3(Mathf.Lerp(mantleFrom.x, 0f, over), Mathf.Lerp(mantleFrom.y, ExitTop + 0.02f, up), Lane), 90f * Facing);
            if (t >= 1f) Enter(SidePose.Walk);
        }

        /// <summary>0–1，失足時畫面變暗的程度。</summary>
        public float ReturnFade => Pose == SidePose.Return ? 1f - Mathf.Abs(2f * Mathf.Clamp01(poseTime / ReturnTime) - 1f) : 0f;

        private void Return()
        {
            if (!returned && poseTime >= ReturnTime * 0.5f)
            {
                returned = true;
                bool atExit = safeY > ExitTop - 0.1f;
                float x = atExit ? 0f : Mathf.Clamp(safeX, DockLeft + 0.8f, DockRight - 0.8f);
                if (!standalone) x = atExit ? Mathf.Clamp(safeX, 5.5f, 13f) : Hoist.At.x;
                Player.Teleport(new Vector3(x, (atExit ? ExitTop : DockTop) + 0.02f, Lane), 90f * Facing);
                OnReturn?.Invoke();
            }
            if (poseTime >= ReturnTime) Enter(SidePose.Walk);
        }

        // ── 抓握定位點 ─────────────────────────────

        private const float RungGap = 0.31f, FirstRung = 0.29f, GripHeight = 0.62f, GripHalf = 0.28f;

        // 只給位置，不做看得到的手。左右手輪流抓相鄰的橫桿。
        private void PlaceHands()
        {
            if (Pose == SidePose.Climb)
            {
                int rung = Mathf.FloorToInt((Position.y + GripHeight - FirstRung) / RungGap);
                int left = rung + (rung & 1), right = rung + 1 - (rung & 1);
                Player.HandLeft.position = new Vector3(LadderX - GripHalf, FirstRung + left * RungGap, Lane);
                Player.HandRight.position = new Vector3(LadderX + GripHalf, FirstRung + right * RungGap, Lane);
            }
            else if (Pose == SidePose.Mantle)
            {
                float edge = Mathf.Sign(mantleFrom.x) * (ExitHalf - 0.1f);
                Player.HandLeft.position = new Vector3(edge, ExitTop, Lane - 0.15f);
                Player.HandRight.position = new Vector3(edge, ExitTop, Lane + 0.15f);
            }
            else
            {
                Player.HandLeft.localPosition = new Vector3(-0.42f, 0.5f, -0.12f);
                Player.HandRight.localPosition = new Vector3(0.42f, 0.5f, -0.12f);
            }
        }

        private void OnDestroy()
        {
            ReleaseView();
            blocks.Release();
        }
    }
}
