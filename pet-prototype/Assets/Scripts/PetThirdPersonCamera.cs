using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 試玩用的背後跟隨鏡頭（交接單 WORKSHOP_THIRD_PERSON_TRIAL.md）。只算鏡頭要放哪裡，不碰碰撞、地形和玩法狀態。
    /// 從球的中段往後上方伸一支手臂；整支手臂等比例縮短，所以縮臂時球在畫面上的位置不會跳。
    /// </summary>
    public sealed class PetThirdPersonCamera
    {
        public const float Fov = 50f, Near = 0.05f;
        public const float StartPitch = 18f, MinPitch = -6f, MaxPitch = 60f;
        public const float MinZoom = 0.7f, MaxZoom = 1.3f;
        // 手臂長 = 底 + 每公尺身高：單球（0.28 m）約 2.3 m、三球（約 1 m）約 4.6 m。三球再長就會一直擦到屋頂，鏡頭忽長忽短。
        private const float ArmBase = 1.35f, ArmPerHeight = 3.1f;
        private const float FootDrop = 0.2f;            // 腳底在畫面中心下方多少畫高（0.5 + 0.2 = 70%）
        private const float Probe = 0.12f;              // 大於近裁切面的半對角線（約 0.05 m），貼牆不會切進去
        // 使用者 2026-12-22：「超級晃」。量出來是撞到桌椅時一格就縮 2 m、仰角在幾個值之間跳。
        // 現在：小家具不擋鏡頭；往兩側多探幾條，牆還沒擋到就先慢慢縮；放長要等一下、而且更慢。
        private const float ArmInSmooth = 0.18f, ArmOutSmooth = 0.75f, ArmOutHold = 0.45f;
        private const float ArmInMax = 12f;                       // 甩滑鼠掃到牆角時，最快也用 0.1–0.2 秒縮進來，不要一格跳過去
        private const float HiddenPatience = 0.35f, ShownPatience = 0.5f;   // 家具擋住球這麼久才拉近；走過去一下子不理它
        private const float FeelerStep = 11f, FeelerFull = 44f;   // 兩側各三條；越偏的那條影響越小
        private const int Feelers = 3;
        // 背後越擠，俯角連續地加大（不再一階一階跳）
        private const float LiftFrom = 0.7f, LiftFull = 0.12f, LiftMax = 48f, LiftedPitchMax = 72f, LiftSmooth = 0.55f;
        // 自動跟隨：只在斜前方走的時候慢慢轉過去；正側移、倒退、短按都不轉。
        private const float FollowDelay = 0.6f, LookHold = 2f, FollowSmooth = 1.1f, FollowMaxSpeed = 35f;
        private const float SideSharpness = 18f, UpSmooth = 0.28f, StepIgnore = 0.05f, HeightSmooth = 0.6f, PropMinArm = 0.45f;
        private const float JumpCut = 1.2f;             // 一幀移動超過這麼多＝換球或換房間，直接到位

        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = StartPitch;
        public float Zoom { get; private set; } = 1f;
        /// <summary>現在的手臂長（m），隧道鏡頭從這裡接過去。</summary>
        public float Arm { get; private set; } = 1f;
        public float FullArm { get; private set; } = 1f;
        /// <summary>方向鍵的「前」。斜著走而鏡頭慢慢跟過去時先固定住，鏡頭和移動方向才不會互相追著轉。</summary>
        public float MoveYaw { get; private set; }

        private Vector3 foot;
        private float hiddenFor, shownFor;
        private bool behindProp;
        private float floor, footVelocity, armVelocity, outHold;
        private float height, heightVelocity, lift, liftVelocity, yawVelocity, heldSeconds, sinceLook = 99f;
        private Vector2 keys;
        private bool snapped;
        private static readonly RaycastHit[] hits = new RaycastHit[32];
        private static readonly Collider[] near = new Collider[16];

        /// <summary>回到球的正後方。</summary>
        public void Begin(float facingYaw)
        {
            Yaw = MoveYaw = facingYaw;
            Pitch = StartPitch;
            keys = Vector2.zero;
            heldSeconds = yawVelocity = footVelocity = heightVelocity = liftVelocity = armVelocity = outHold = 0f;
            sinceLook = 99f;
            snapped = behindProp = false;
            hiddenFor = shownFor = 0f;
        }

        /// <param name="degrees">x＝水平、y＝垂直（正＝往上看）。</param>
        public void Look(Vector2 degrees, float zoom)
        {
            Zoom = Mathf.Clamp(Zoom - zoom, MinZoom, MaxZoom);
            if (degrees.sqrMagnitude < 1e-6f) return;
            Yaw += degrees.x;
            MoveYaw += degrees.x;
            Pitch = Mathf.Clamp(Pitch - degrees.y, MinPitch, MaxPitch);
            sinceLook = 0f;
            yawVelocity = 0f;
        }

        /// <summary>移動之前呼叫：按鍵一變，「前」就重新對齊鏡頭。</summary>
        public void Steer(Vector2 move, float dt, bool mayFollow)
        {
            sinceLook += dt;
            if ((move - keys).sqrMagnitude > 0.01f)
            {
                keys = move;
                MoveYaw = Yaw;
                heldSeconds = 0f;
            }
            else heldSeconds += dt;
            bool follow = mayFollow && keys.y > 0.1f && Mathf.Abs(keys.x) > 0.1f && heldSeconds > FollowDelay && sinceLook > LookHold;
            if (!follow) { yawVelocity = 0f; return; }
            float target = MoveYaw + Mathf.Atan2(keys.x, keys.y) * Mathf.Rad2Deg;
            Yaw = Mathf.SmoothDampAngle(Yaw, target, ref yawVelocity, FollowSmooth, FollowMaxSpeed, dt);
        }

        public void Place(Camera camera, Transform player, float stackHeight, float dt)
        {
            var at = player.position;
            if (!snapped || (at - foot).sqrMagnitude > JumpCut * JumpCut) { snapped = false; foot = at; floor = at.y; }
            else
            {
                float side = 1f - Mathf.Exp(-SideSharpness * dt);
                if (Mathf.Abs(at.y - floor) > StepIgnore) floor = at.y;   // 地板的小起伏不帶著鏡頭上下
                foot = new Vector3(Mathf.Lerp(foot.x, at.x, side), Mathf.SmoothDamp(foot.y, floor, ref footVelocity, UpSmooth, Mathf.Infinity, dt), Mathf.Lerp(foot.z, at.z, side));
            }
            height = snapped ? Mathf.SmoothDamp(height, stackHeight, ref heightVelocity, HeightSmooth, Mathf.Infinity, dt) : stackHeight;
            FullArm = (ArmBase + ArmPerHeight * height) * Zoom;

            var origin = foot + Vector3.up * Mathf.Max(Probe + 0.03f, height * 0.5f);
            WatchProps(origin, player, dt);
            float room = Foresee(origin, Pitch, player) / FullArm;
            float wantLift = Mathf.Min(LiftMax * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(LiftFrom, LiftFull, room)), Mathf.Max(0f, LiftedPitchMax - Pitch));
            lift = snapped ? Mathf.SmoothDamp(lift, wantLift, ref liftVelocity, LiftSmooth, Mathf.Infinity, dt) : wantLift;

            float target = Foresee(origin, Pitch + lift, player);
            float before = Arm;
            if (!snapped) { Arm = target; armVelocity = 0f; }
            else if (target < Arm)
            {
                Arm = Mathf.SmoothDamp(Arm, target, ref armVelocity, ArmInSmooth, Mathf.Infinity, dt);
                outHold = ArmOutHold;
            }
            else if (outHold > 0f) { outHold -= dt; armVelocity = 0f; }
            else Arm = Mathf.SmoothDamp(Arm, target, ref armVelocity, ArmOutSmooth, Mathf.Infinity, dt);
            var offset = Offset(Pitch + lift, 0f);
            float wall = Reach(origin, offset, player);
            Arm = Mathf.Min(Arm, snapped ? Mathf.Max(wall, before - ArmInMax * dt) : wall);   // 最後一道：不停在牆裡
            snapped = true;
            camera.fieldOfView = Fov;
            camera.nearClipPlane = Near;
            camera.transform.SetPositionAndRotation(origin + offset.normalized * Arm, Quaternion.Euler(Pitch + lift, Yaw, 0f));
        }

        /// <summary>正後方和兩側的空間一起看：旁邊的牆越接近正後方，就越早開始縮。</summary>
        private float Foresee(Vector3 origin, float pitch, Transform player)
        {
            float target = ClearOfProps(origin, Offset(pitch, 0f), Reach(origin, Offset(pitch, 0f), player), player);
            for (int i = 1; i <= Feelers; i++)
                for (int side = -1; side <= 1; side += 2)
                {
                    float turn = FeelerStep * i;
                    float reach = Mathf.Min(FullArm, Reach(origin, Offset(pitch, turn * side), player));
                    target = Mathf.Min(target, Mathf.Lerp(reach, FullArm, turn / FeelerFull));
                }
            return target;
        }

        /// <summary>球是不是一直躲在家具後面。看的是手臂全長時的視線，所以拉近之後不會又放開、來回抖。</summary>
        private void WatchProps(Vector3 origin, Transform player, float dt)
        {
            bool hidden = PropDistance(origin, Offset(Pitch + lift, 0f), player) < FullArm;
            hiddenFor = hidden ? hiddenFor + dt : 0f;
            shownFor = hidden ? 0f : shownFor + dt;
            if (hiddenFor > HiddenPatience) behindProp = true;
            else if (shownFor > ShownPatience) behindProp = false;
        }

        private static float PropDistance(Vector3 origin, Vector3 offset, Transform player)
        {
            float nearest = float.PositiveInfinity;
            int count = Physics.RaycastNonAlloc(origin, offset.normalized, hits, offset.magnitude, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (WorkshopSight.IsProp(hits[i].collider) && !hits[i].collider.transform.IsChildOf(player)) nearest = Mathf.Min(nearest, hits[i].distance);
            return nearest;
        }

        /// <summary>小家具擋一下沒關係，但鏡頭不能停在家具裡面，也不能讓球一直躲在後面。</summary>
        private float ClearOfProps(Vector3 origin, Vector3 offset, float reach, Transform player)
        {
            var direction = offset.normalized;
            if (behindProp) reach = Mathf.Min(reach, Mathf.Max(PropMinArm, PropDistance(origin, offset, player) - Probe));
            int count = Physics.OverlapSphereNonAlloc(origin + direction * reach, Probe, near, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (WorkshopSight.IsProp(near[i]) && near[i].Raycast(new Ray(origin, direction), out var hit, reach + Probe))
                    reach = Mathf.Min(reach, Mathf.Max(PropMinArm, hit.distance - Probe));
            return reach;
        }
        /// <summary>從球的中段到手臂全長時的鏡頭位置。</summary>
        private Vector3 Offset(float pitch, float turn)
        {
            float raise = 2f * FootDrop * FullArm * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) - height * 0.5f;
            return Vector3.up * raise + Quaternion.Euler(pitch, Yaw + turn, 0f) * Vector3.back * FullArm;
        }

        private static float Reach(Vector3 origin, Vector3 offset, Transform player)
        {
            float length = offset.magnitude, reach = length;
            var direction = offset / length;
            int count = Physics.SphereCastNonAlloc(origin, Probe, direction, hits, length, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var hit = hits[i];
                // 距離 0＝起點就碰到（貼牆時的角色外皮），那一面交給下面的射線判斷
                if (hit.distance > 0f && Blocks(hit, direction, player)) reach = Mathf.Min(reach, hit.distance);
            }
            count = Physics.RaycastNonAlloc(origin, direction, hits, length + Probe, ~(1 << PetTrio.SelfLayer), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (Blocks(hits[i], direction, player)) reach = Mathf.Min(reach, Mathf.Max(0f, hits[i].distance - Probe));
            return WorkshopSight.Limit(origin, direction, reach, Probe);
        }

        private static bool Blocks(RaycastHit hit, Vector3 direction, Transform player)
        {
            if (hit.collider.transform.IsChildOf(player) || WorkshopSight.IsProp(hit.collider)) return false;
            // 往上伸的手臂可以從看得到的牆頂越過去；很多碰撞牆比畫面上的殘牆高得多
            return direction.y <= 0f || hit.point.y < WorkshopSight.VisibleTop(hit.collider.name, hit.point) + Probe;
        }

        /// <summary>
        /// 工坊裡「看得到的形狀」和碰撞不一樣的地方（數字照 PetRuins 的建模）。
        /// 只給鏡頭用：碰撞牆為了擋人都做 3 m 高，屋頂、窯頂又沒有碰撞。
        /// </summary>
        private static class WorkshopSight
        {
            private const float RoofUnderside = 2.68f;   // 椽子的底
            private const float DoorLine = 4.9f;         // 東牆缺口的外緣
            private static readonly Bounds[] Solids =
            {
                Between(new Vector3(0.2f, 1.2f, 3.73f), new Vector3(3.3f, 1.44f, 4.55f)),    // 窯頂：往內收的磚層
                Between(new Vector3(0.6f, 1.44f, 3.8f), new Vector3(2.9f, 1.8f, 4.55f)),
                Between(new Vector3(1.15f, 1.8f, 4.15f), new Vector3(1.65f, 3.3f, 4.55f)),   // 煙囪
                Between(new Vector3(-0.1f, 2.2f, 3.45f), new Vector3(0.95f, 2.9f, 3.65f)),   // 吊著的乾草藥
                Between(new Vector3(-1.1f, 2.35f, 3.5f), new Vector3(-0.9f, 2.9f, 4.05f)),   // 破洞邊垂下來的斷椽
                Between(new Vector3(2.9f, 2.35f, -0.5f), new Vector3(3.1f, 2.9f, 0.05f)),
                Between(new Vector3(42.49f, 0.45f, -1.15f), new Vector3(42.81f, 1.45f, 1.8f)),   // 地窖隔間牆：洞口上方那段磚
            };

            private const float PropTop = 1.1f, CellarCeiling = 2.05f;
            /// <summary>矮家具：桌椅、箱子、架子、缸。鏡頭通常在它們上面，不要為了它們縮來縮去。</summary>
            public static bool IsProp(Collider collider) =>
                !(collider is MeshCollider) && (collider.bounds.max.y < PropTop || collider.name == "PillarCol") && !collider.name.StartsWith("CellarBlocks") && collider.name != "CellarFloor" && collider.name != "SafetyFloor";

            private static Bounds Between(Vector3 min, Vector3 max) { var b = new Bounds(); b.SetMinMax(min, max); return b; }

            public static float Limit(Vector3 origin, Vector3 direction, float reach, float margin)
            {
                // 還在屋裡時不要退進山洞：洞口的岩石沒有碰撞，會擋在鏡頭前
                if (direction.x > 0f && origin.x < DoorLine) reach = Mathf.Min(reach, (DoorLine - origin.x) / direction.x);
                if (direction.y > 0f) reach = Mathf.Min(reach, Mathf.Max(0f, ((PetRuins.InCellar(origin) ? CellarCeiling : RoofUnderside) - margin - origin.y) / direction.y));
                var ray = new Ray(origin, direction);
                foreach (var solid in Solids)
                {
                    var padded = solid; padded.Expand(margin * 2f);
                    if (!padded.Contains(origin) && padded.IntersectRay(ray, out float distance)) reach = Mathf.Min(reach, distance);
                }
                return reach;
            }

            public static float VisibleTop(string name, Vector3 at)
            {
                if (name.StartsWith("BaseEdge") || name == "LowWallLip") return float.NegativeInfinity;   // 看不見的擋板
                if (name.StartsWith("KilnFront") || name == "KilnMouth") return at.x > 0.8f && at.x < 2.75f ? 0.85f : 1.15f;
                if (name.StartsWith("Kiln")) return 1.4f;
                return float.PositiveInfinity;
            }
        }
    }
}