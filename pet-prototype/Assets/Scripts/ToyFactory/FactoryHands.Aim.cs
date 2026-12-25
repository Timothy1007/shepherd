using UnityEngine;

namespace PetProto.ToyFactory
{
    // 滑鼠精瞄（選用）和丟。鏡頭不拉近也不換位置，只多一個準星和落點。不用滑鼠的投擲在 FactoryHands.Toss。
    public sealed partial class FactoryHands
    {
        public const float ThrowSpeed = 10f;
        public const float MaxLift = 16f;             // 鏡頭最低只能平視，再往上看改成準星往上移（度）
        private const float BaseLift = 6f;            // 準星在頭頂上方，不會被自己擋住
        private const float AimRange = 14f, FlightStep = 0.04f, FlightTime = 2.4f;

        public bool Aiming { get; private set; }
        public float Lift { get; private set; }
        /// <summary>準星在畫面上的位置（0–1，左下角是原點）。</summary>
        public Vector2 Crosshair { get; private set; }
        public Vector3 Landing { get; private set; }
        public Vector3 LandingFace { get; private set; } = Vector3.up;

        /// <summary>鏡頭已經到最低還繼續往上看，多出來的角度拿來移準星。回傳鏡頭該用的角度。</summary>
        public Vector2 TakeLook(Vector2 look, float pitch, bool aim)
        {
            Aiming = aim && Small != null;
            if (!Aiming) { Lift = 0f; return look; }
            if (look.y > 0f) Lift = Mathf.Min(MaxLift, Lift + Mathf.Max(0f, look.y - (pitch - PetThirdPersonCamera.MinPitch)));
            else
            {
                float back = Mathf.Min(Lift, -look.y);
                Lift -= back;
                look.y += back;
            }
            return look;
        }

        /// <summary>鏡頭擺好之後才算準星和落點，並處理丟出。</summary>
        public void Aim(Camera eye, float arm, bool release)
        {
            if (!Aiming || Small == null) return;
            float high = 0.5f + Mathf.Tan((BaseLift + Lift) * Mathf.Deg2Rad) / (2f * Mathf.Tan(eye.fieldOfView * 0.5f * Mathf.Deg2Rad));
            Crosshair = new Vector2(0.5f, high);
            // 不用 ViewportPointToRay：它吃畫面長寬比，準星在正中間那一直線上，自己算就好
            var way = eye.transform.rotation * Quaternion.Euler(-(BaseLift + Lift), 0f, 0f) * Vector3.forward;
            var from = eye.transform.position + way * (arm + 0.3f);
            var goal = Cast(from, way * AimRange, out var hit) ? hit.point : from + way * AimRange;
            var start = ThrowFrom(player.transform.forward);
            TryLaunch(goal - start, out var speed);
            Predict(start, speed);
            if (release) Throw(Right.Held != null ? HandSide.Right : HandSide.Left, speed);
        }

        public void Throw(HandSide side, Vector3 velocity)
        {
            var hand = Hand(side);
            if (hand.Held == null || hand.Held == Load) return;
            var item = hand.Held;
            hand.Held = null;
            item.transform.position = ThrowFrom(new Vector3(velocity.x, 0f, velocity.z).normalized);
            item.Release(player.Shape, velocity);
            item.Body.angularVelocity = player.transform.right * 8f;
            hand.Stretch = 1f;
            hand.StretchTo = Chest + velocity.normalized * 0.8f;
            Aiming = false;
            OnCue?.Invoke(HandCue.Throw);
        }

        // 前面貼著牆就從身體中間丟，東西才不會跑到牆的另一邊
        private Vector3 ThrowFrom(Vector3 toward)
        {
            var ahead = toward * 0.3f + Vector3.up * 0.35f;
            return Wall(Chest, ahead) ? Chest : Chest + ahead;
        }

        // 力道固定，算出打得到目標的仰角；太遠就用 45 度盡量丟，並回傳 false
        private static bool TryLaunch(Vector3 away, out Vector3 speed)
        {
            float pull = -Physics.gravity.y, fast = ThrowSpeed * ThrowSpeed;
            var flat = new Vector3(away.x, 0f, away.z);
            float far = Mathf.Max(flat.magnitude, 0.01f);
            float inside = fast * fast - pull * (pull * far * far + 2f * away.y * fast);
            float slope = inside < 0f ? 1f : (fast - Mathf.Sqrt(inside)) / (pull * far);
            speed = (flat / far + Vector3.up * slope).normalized * ThrowSpeed;
            return inside >= 0f;
        }

        private void Predict(Vector3 at, Vector3 speed)
        {
            for (float t = 0f; t < FlightTime; t += FlightStep)
            {
                if (Cast(at, speed * FlightStep, out var hit))
                {
                    Landing = hit.point;
                    LandingFace = hit.normal;
                    return;
                }
                at += speed * FlightStep;
                speed += Physics.gravity * FlightStep;
            }
            Landing = at;
            LandingFace = Vector3.up;
        }

        // 忽略自己和手上的東西，找最近的一個
        private bool Cast(Vector3 from, Vector3 way, out RaycastHit best, float radius = 0f)
        {
            best = default;
            float nearest = float.MaxValue;
            const int layers = Physics.DefaultRaycastLayers;
            int count = radius > 0f
                ? Physics.SphereCastNonAlloc(from, radius, way.normalized, hits, way.magnitude, layers, QueryTriggerInteraction.Ignore)
                : Physics.RaycastNonAlloc(from, way.normalized, hits, way.magnitude, layers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var item = FactoryItem.Of(hits[i].collider);
                if (hits[i].collider == player.Shape || (item != null && item.Held) || hits[i].distance >= nearest) continue;
                if (radius > 0f && hits[i].distance <= 0f) continue;   // 一開始就碰到的（貼著牆站）沒有命中點，不算
                best = hits[i];
                nearest = hits[i].distance;
            }
            return nearest < float.MaxValue;
        }
    }
}
