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
        // 手臂長 = 底 + 每公尺身高：單球（0.28 m）約 2.2 m、三球（約 1 m）約 5 m。單球拉近，才看得清楚。
        private const float ArmBase = 1.1f, ArmPerHeight = 3.9f;
        private const float FootDrop = 0.2f;            // 腳底在畫面中心下方多少畫高（0.5 + 0.2 = 70%）
        private const float Probe = 0.12f;              // 大於近裁切面的半對角線（約 0.05 m），貼牆不會切進去
        private const float ArmReturnSpeed = 2.4f;      // 縮短是立刻，放長是平滑
        // 手臂短於「全長 × 0.4 − 0.35 m」就抬高鏡頭找空間：單球約 0.55 m、三球約 1.7 m。單球再要求更長，牆邊會變成正上方俯看
        private const float ComfortShare = 0.4f, ComfortLess = 0.35f;
        private const float LiftStep = 10f, LiftMax = 80f, LiftedPitchMax = 84f, LiftSmooth = 0.3f;   // 牆角只剩正上方有空間
        // 自動跟隨：只在斜前方走的時候慢慢轉過去；正側移、倒退、短按都不轉。
        private const float FollowDelay = 0.25f, LookHold = 1.2f, FollowSmooth = 0.7f, FollowMaxSpeed = 60f;
        private const float SideSharpness = 22f, UpSharpness = 8f, HeightSmooth = 0.4f;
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
        private float height, heightVelocity, lift, liftVelocity, yawVelocity, heldSeconds, sinceLook = 99f;
        private Vector2 keys;
        private bool snapped;
        private static readonly RaycastHit[] hits = new RaycastHit[32];

        /// <summary>回到球的正後方。</summary>
        public void Begin(float facingYaw)
        {
            Yaw = MoveYaw = facingYaw;
            Pitch = StartPitch;
            keys = Vector2.zero;
            heldSeconds = yawVelocity = 0f;
            sinceLook = 99f;
            snapped = false;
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
            if (!snapped || (at - foot).sqrMagnitude > JumpCut * JumpCut) foot = at;
            else
            {
                float side = 1f - Mathf.Exp(-SideSharpness * dt), up = 1f - Mathf.Exp(-UpSharpness * dt);
                foot = new Vector3(Mathf.Lerp(foot.x, at.x, side), Mathf.Lerp(foot.y, at.y, up), Mathf.Lerp(foot.z, at.z, side));
            }
            height = snapped ? Mathf.SmoothDamp(height, stackHeight, ref heightVelocity, HeightSmooth, Mathf.Infinity, dt) : stackHeight;
            FullArm = (ArmBase + ArmPerHeight * height) * Zoom;

            var origin = foot + Vector3.up * Mathf.Max(Probe + 0.03f, height * 0.5f);
            float wantLift = 0f, best = -1f;
            for (float extra = 0f; extra <= LiftMax && Pitch + extra <= Mathf.Max(Pitch, LiftedPitchMax); extra += LiftStep)
            {
                float reach = Reach(origin, Offset(Pitch + extra), player);
                if (reach > best + 0.05f) { best = reach; wantLift = extra; }
                if (reach >= FullArm * ComfortShare - ComfortLess) break;
            }
            lift = snapped ? Mathf.SmoothDamp(lift, wantLift, ref liftVelocity, LiftSmooth, Mathf.Infinity, dt) : wantLift;

            var offset = Offset(Pitch + lift);
            float free = Reach(origin, offset, player);
            Arm = !snapped || free < Arm ? free : Mathf.MoveTowards(Arm, free, ArmReturnSpeed * dt);
            snapped = true;
            camera.fieldOfView = Fov;
            camera.nearClipPlane = Near;
            camera.transform.SetPositionAndRotation(origin + offset.normalized * Arm, Quaternion.Euler(Pitch + lift, Yaw, 0f));
        }

        /// <summary>從球的中段到手臂全長時的鏡頭位置。</summary>
        private Vector3 Offset(float pitch)
        {
            float raise = 2f * FootDrop * FullArm * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) - height * 0.5f;
            return Vector3.up * raise + Quaternion.Euler(pitch, Yaw, 0f) * Vector3.back * FullArm;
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
            if (hit.collider.transform.IsChildOf(player)) return false;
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
                Between(new Vector3(0.2f, 1.2f, 2.33f), new Vector3(3.3f, 1.44f, 3.15f)),    // 窯頂：往內收的磚層
                Between(new Vector3(0.6f, 1.44f, 2.4f), new Vector3(2.9f, 1.8f, 3.15f)),
                Between(new Vector3(1.15f, 1.8f, 2.75f), new Vector3(1.65f, 3.3f, 3.15f)),   // 煙囪
                Between(new Vector3(-0.1f, 2.2f, 2.05f), new Vector3(0.95f, 2.9f, 2.25f)),   // 吊著的乾草藥
                Between(new Vector3(-1.1f, 2.35f, 2.1f), new Vector3(-0.9f, 2.9f, 2.65f)),   // 破洞邊垂下來的斷椽
                Between(new Vector3(2.9f, 2.35f, -0.5f), new Vector3(3.1f, 2.9f, 0.05f)),
            };

            private static Bounds Between(Vector3 min, Vector3 max) { var b = new Bounds(); b.SetMinMax(min, max); return b; }

            public static float Limit(Vector3 origin, Vector3 direction, float reach, float margin)
            {
                // 還在屋裡時不要退進山洞：洞口的岩石沒有碰撞，會擋在鏡頭前
                if (direction.x > 0f && origin.x < DoorLine) reach = Mathf.Min(reach, (DoorLine - origin.x) / direction.x);
                if (direction.y > 0f) reach = Mathf.Min(reach, Mathf.Max(0f, (RoofUnderside - margin - origin.y) / direction.y));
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
                if (name == "WallCol")
                {
                    if (at.z < -2.8f) return 0.8f + Mathf.Max(0f, (at.x + 4.5f) / 9f - 0.75f) * 6f;        // 南牆：東邊升高
                    if (at.x < -4.1f) return 0.8f + 2.2f * Mathf.Pow(Mathf.Clamp01((at.z + 3.2f) / 6.6f), 3f); // 西牆：北邊升高
                    return float.PositiveInfinity;
                }
                if (name.StartsWith("KilnFront") || name == "KilnMouth") return at.x > 0.8f && at.x < 2.75f ? 0.85f : 1.15f;
                if (name.StartsWith("Kiln")) return 1.4f;
                if (name == "CellarS") return 1f;
                if (name == "CellarN" || name == "CellarE" || name == "CellarW") return 1.65f;
                return float.PositiveInfinity;
            }
        }
    }
}