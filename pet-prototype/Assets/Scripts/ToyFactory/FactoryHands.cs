using System;
using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public enum HandSide { Left, Right }

    /// <summary>手做了什麼。回饋用，GPT 的動畫和特效也可以聽。</summary>
    public enum HandCue { Grab, PutDown, Install, Throw, Refuse }

    /// <summary>一隻靈手：自己的定位點、自己拿的東西。</summary>
    public sealed class SpiritHand
    {
        public readonly HandSide Side;
        /// <summary>GPT 的靈手模型掛在這個點底下，位置由 FactoryHands 控制。</summary>
        public readonly Transform Anchor;
        public FactoryItem Held { get; internal set; }
        internal float Stretch;        // 剛伸出去抓的時候＝1，慢慢收回來
        internal Vector3 StretchTo;

        public SpiritHand(HandSide side, Transform anchor)
        {
            Side = side;
            Anchor = anchor;
        }
    }

    /// <summary>
    /// 背後的雙靈手（TOY_KINGDOM_LEVEL_PLAN.md 的 H0、H1）。
    /// 底層左右手各自記錄拿著什麼，Grab／PutDown／Throw 都可以指定哪一隻；第一版操作只用一顆 E，由系統選手。
    /// </summary>
    public sealed partial class FactoryHands
    {
        public const float GrabReach = 1.5f;
        public const float LoadSpeed = 2f, AimSpeed = 1.8f;   // 搬大箱子、精瞄時的走路速度（m/s），比加速優先
        private const float SwitchBonus = 0.35f;          // 現在的目標加分，走動時才不會一直跳來跳去
        // 每偏 1 度等於遠幾公尺。跟鏡會慢半拍，所以主要看粉寶面向哪裡，鏡頭方向只當參考
        private const float FacingWeight = 0.013f, ViewWeight = 0.005f;
        private const float FlyingSpeed = 2.5f;           // 剛丟出去、還在飛的東西不選，標記才不會追著它跑
        private const float LoadGap = 0.12f;              // 箱子和身體中間的空隙
        private const float LoadLift = 0.12f, LoadMaxLift = 0.55f;
        private const float PushPace = 1.4f;              // 空手頂著箱子走，箱子滑動的速度
        private const float HandEase = 14f, StretchTime = 0.18f;
        private static readonly Vector3 Rest = new Vector3(0.42f, 0.5f, -0.12f), Carry = new Vector3(0.46f, 0.6f, 0.12f);

        public readonly SpiritHand Left, Right;
        private readonly FactoryPlayer player;
        private readonly FactoryWorld world;
        private readonly List<FactoryItem> near = new List<FactoryItem>();
        private readonly Collider[] around = new Collider[16];
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private bool picked;       // 玩家按 Q 自己選的，離開範圍前不要換掉

        /// <summary>現在按 E 會抓的東西。</summary>
        public FactoryItem Target { get; private set; }
        /// <summary>現在按 E 會裝上去的缺口。</summary>
        public FactorySocket Socket { get; private set; }
        public int Choices => near.Count;
        /// <summary>最近一次做不到的原因，跟 HandCue.Refuse 一起發出。</summary>
        public string Refusal { get; private set; } = "";
        public event Action<HandCue> OnCue;

        public FactoryItem Load => Left.Held != null && Left.Held == Right.Held ? Left.Held : null;
        public bool Empty => Left.Held == null && Right.Held == null;
        public FactoryItem Small => Load != null ? null : Right.Held != null ? Right.Held : Left.Held;

        public FactoryHands(FactoryPlayer player, FactoryWorld world)
        {
            this.player = player;
            this.world = world;
            Left = new SpiritHand(HandSide.Left, player.HandLeft);
            Right = new SpiritHand(HandSide.Right, player.HandRight);
            foreach (var item in world.Items)
                if (item.Weight == ItemWeight.Small) Physics.IgnoreCollision(item.Shape, player.Shape, true);
        }

        public SpiritHand Hand(HandSide side) => side == HandSide.Left ? Left : Right;

        private Vector3 Chest => player.transform.position + Vector3.up * 0.5f;

        public void Step(float dt, FactoryInput input, float viewYaw, Vector3 heading)
        {
            faceLeft -= dt;
            FindTarget(viewYaw, input.Switch);
            if (input.Use) Use();
            if (Empty) Push(heading);
            Pose(Left, dt);
            Pose(Right, dt);
            PoseLoad(dt);
        }

        /// <summary>做不到時一定要說原因，不能按了沒反應。</summary>
        public void Refuse(string why)
        {
            Refusal = why;
            OnCue?.Invoke(HandCue.Refuse);
        }

        // ── 選目標 ─────────────────────────────

        private void FindTarget(float viewYaw, bool next)
        {
            Socket = null;
            var small = Small;
            foreach (var socket in world.Sockets)
                if (socket.Fits(small) && Vector3.Distance(Chest, socket.Point.position) < FactorySocket.Reach) Socket = socket;

            near.Clear();
            if (Empty)
                foreach (var item in world.Items)
                    if (item.Grabbable && item.Body.velocity.sqrMagnitude < FlyingSpeed * FlyingSpeed && Reachable(item)) near.Add(item);
            if (near.Count == 0 || Target == null || !near.Contains(Target)) picked = false;
            if (near.Count == 0) { Target = null; return; }
            near.Sort((a, b) => Score(a, viewYaw).CompareTo(Score(b, viewYaw)));
            if (next && Target != null && near.Count > 1)
            {
                // 照距離排序會跟著走動改變，換目標改用固定順序才不會繞回同一個
                near.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
                Target = near[(near.IndexOf(Target) + 1) % near.Count];
                picked = true;
            }
            else if (!picked) Target = near[0];
        }

        private float Score(FactoryItem item, float viewYaw)
        {
            var away = item.Shape.bounds.center - player.transform.position;
            float yaw = Mathf.Atan2(away.x, away.z) * Mathf.Rad2Deg;
            float off = Mathf.Abs(Mathf.DeltaAngle(viewYaw, yaw)) * ViewWeight
                + Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y, yaw)) * FacingWeight;
            return Vector3.Distance(Chest, item.Shape.ClosestPoint(Chest)) + off - (item == Target ? SwitchBonus : 0f);
        }

        private bool Reachable(FactoryItem item)
        {
            var close = item.Shape.ClosestPoint(Chest);
            if ((close - Chest).sqrMagnitude > GrabReach * GrabReach) return false;
            // 牆後面的不能抓；中間隔著別的可抓物沒關係
            var way = item.Shape.bounds.center - Chest;
            int count = Physics.RaycastNonAlloc(Chest, way.normalized, hits, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (hits[i].collider != player.Shape && FactoryItem.Of(hits[i].collider) == null) return false;
            return true;
        }

        // ── E ─────────────────────────────

        private void Use()
        {
            if (Socket != null) Install(Socket);
            else if (Load != null) PutDownLoad();
            else if (Small != null) PutDown(Right.Held != null ? HandSide.Right : HandSide.Left);
            else if (Target != null) Grab(Target, NearerHand(Target));
            else Refuse("附近沒有可以抓的東西");
        }

        private HandSide NearerHand(FactoryItem item) =>
            player.transform.InverseTransformPoint(item.transform.position).x < -0.25f ? HandSide.Left : HandSide.Right;

        /// <summary>指定用哪隻手抓。大件會自動叫出另一隻手，兩手都要空著。</summary>
        public bool Grab(FactoryItem item, HandSide side)
        {
            if (!item.Grabbable) return false;
            if (item.Weight == ItemWeight.Large)
            {
                if (!Empty) { Refuse("要兩隻手都空著"); return false; }
                if (!player.Grounded) { Refuse("要站穩才搬得動"); return false; }
                if (StandingOn(item)) { Refuse("你站在它上面，先下來才搬得動"); return false; }
                Left.Held = Right.Held = item;
                player.Load = item;
                player.LoadAhead = FactoryPlayer.Radius + item.Size.z * 0.5f + LoadGap;
                Reach(Left, item);
                Reach(Right, item);
            }
            else
            {
                if (Hand(side).Held != null) return false;
                Hand(side).Held = item;
                Reach(Hand(side), item);
            }
            item.Hold(player.Shape);
            Target = null;
            OnCue?.Invoke(HandCue.Grab);
            return true;
        }

        private static void Reach(SpiritHand hand, FactoryItem item)
        {
            hand.Stretch = 1f;
            hand.StretchTo = item.transform.position;
        }

        private bool StandingOn(FactoryItem item)
        {
            var box = item.Shape.bounds;
            var at = player.transform.position;
            return at.y > box.max.y - 0.15f && at.y < box.max.y + 0.3f
                && at.x > box.min.x - 0.2f && at.x < box.max.x + 0.2f && at.z > box.min.z - 0.2f && at.z < box.max.z + 0.2f;
        }

        private void Install(FactorySocket socket)
        {
            var hand = Right.Held != null ? Right : Left;
            var item = hand.Held;
            hand.Held = null;
            socket.Fill(item);
            OnCue?.Invoke(HandCue.Install);
        }

        public void PutDown(HandSide side)
        {
            var hand = Hand(side);
            if (hand.Held == null || hand.Held == Load) return;
            var item = hand.Held;
            hand.Held = null;
            var ahead = player.transform.forward * 0.45f;
            if (Wall(Chest, ahead)) ahead = Vector3.zero;
            item.transform.position = player.transform.position + ahead + Vector3.up * (item.Size.y * 0.5f + 0.1f);
            item.Release(player.Shape, Vector3.zero);
            OnCue?.Invoke(HandCue.PutDown);
        }

        private bool Wall(Vector3 from, Vector3 way)
        {
            int count = Physics.RaycastNonAlloc(from, way.normalized, hits, way.magnitude + 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (player.Blocks(hits[i].collider)) return true;
            return false;
        }

        // 先試身體前面，放不下再往兩邊找；都不行就繼續拿著，不會塞進牆裡
        private void PutDownLoad()
        {
            foreach (float turn in new[] { 0f, 25f, -25f, 50f, -50f, 90f, -90f, 135f, -135f, 180f })
            {
                var facing = player.transform.rotation * Quaternion.Euler(0f, turn, 0f);
                var at = player.LoadPlace(facing, out float lift);
                at.y = player.transform.position.y + Mathf.Clamp(lift, 0f, LoadMaxLift) + Load.Size.y * 0.5f + 0.02f;
                if (Occupied(at, Load.Size, facing)) continue;
                var item = Load;
                item.transform.SetPositionAndRotation(at, facing);
                Left.Held = Right.Held = null;
                player.Load = null;
                item.Release(player.Shape, Vector3.zero);
                OnCue?.Invoke(HandCue.PutDown);
                return;
            }
            Refuse("這裡放不下，換個地方");
        }

        private bool Occupied(Vector3 at, Vector3 size, Quaternion turn)
        {
            // 底部往上縮，斜坡和地上的小起伏不算擋住
            var half = new Vector3(size.x * 0.5f - 0.02f, size.y * 0.5f - 0.15f, size.z * 0.5f - 0.02f);
            int count = Physics.OverlapBoxNonAlloc(at + Vector3.up * 0.14f, half, around, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (around[i] == player.Shape || player.Blocks(around[i])) return true;
            return false;
        }

        /// <summary>按 R 或掉出地圖：手上的東西送回原位，不會弄丟。</summary>
        public void ReturnAll()
        {
            foreach (var hand in new[] { Left, Right })
            {
                var item = hand.Held;
                hand.Held = null;
                if (item == null || !item.Held) continue;
                item.Release(player.Shape, Vector3.zero);
                item.GoHome();
            }
            player.Load = null;
        }

        // ── 空手推 ─────────────────────────────

        private void Push(Vector3 heading)
        {
            if (!player.Grounded || heading.sqrMagnitude < 0.2f) return;
            int count = Physics.SphereCastNonAlloc(Chest - Vector3.up * 0.2f, FactoryPlayer.Radius * 0.8f, heading.normalized, hits, 0.14f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var item = FactoryItem.Of(hits[i].collider);
                if (item == null || item.Weight != ItemWeight.Large || item.Body.isKinematic) continue;
                var way = heading.normalized * PushPace;
                item.Body.velocity = new Vector3(way.x, item.Body.velocity.y, way.z);
            }
        }

        // ── 位置 ─────────────────────────────

        private void Pose(SpiritHand hand, float dt)
        {
            float mirror = hand.Side == HandSide.Left ? -1f : 1f;
            var body = player.transform;
            var local = hand.Held != null && Load == null ? Carry : Rest;
            local.x *= mirror;
            if (Aiming && hand.Held != null) local += new Vector3(0f, 0.12f, -0.2f);   // 往後拉，看得出準備要丟
            var want = body.TransformPoint(local);
            if (Load != null) want = Load.transform.TransformPoint(new Vector3(mirror * (Load.Size.x * 0.5f + 0.06f), 0f, -Load.Size.z * 0.15f));
            if (hand.Stretch > 0f)
            {
                hand.Stretch = Mathf.Max(0f, hand.Stretch - dt / StretchTime);
                want = Vector3.Lerp(want, hand.StretchTo, hand.Stretch);
                hand.Anchor.position = want;
            }
            else hand.Anchor.position = Vector3.Lerp(hand.Anchor.position, want, 1f - Mathf.Exp(-HandEase * dt));
            if (hand.Held != null && Load == null) hand.Held.transform.SetPositionAndRotation(hand.Anchor.position + Vector3.up * 0.06f, body.rotation);
        }

        private void PoseLoad(float dt)
        {
            if (Load == null) return;
            var at = player.LoadPlace(player.transform.rotation, out float lift);
            at.y = player.transform.position.y + Mathf.Clamp(lift + 0.05f, LoadLift, LoadMaxLift) + Load.Size.y * 0.5f;
            float ease = 1f - Mathf.Exp(-HandEase * dt);
            Load.transform.SetPositionAndRotation(Vector3.Lerp(Load.transform.position, at, ease), Quaternion.Slerp(Load.transform.rotation, player.transform.rotation, ease));
        }
    }
}
