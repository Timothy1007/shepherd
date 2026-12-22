using UnityEngine;

namespace PetProto
{
    // Visual motion only. One cycle is a left/right pair, or two small-ball hops.
    public sealed class ClayRest
    {
        // 只移動外觀。起跳和回座分開計時，讓玩家能在半空中直接起跑。
        const float Wait = 6f, OutTime = .52f, ReturnTime = .36f, Stay = 3.5f;
        const float Distance = .62f, MaxStep = .09f;
        readonly Vector3[] landing = new Vector3[3], start = new Vector3[3];
        float clock, returning;
        int next, act;
        bool playing, home;
        public float PlayLift { get; private set; }

        static bool FindFloor(Transform body, Vector3 direction, out Vector3 spot)
        {
            spot = direction * Distance;
            int mask = ~(1 << PetTrio.SelfLayer);
            Vector3 target = body.TransformPoint(spot);
            if (!Physics.Raycast(target + Vector3.up * .35f, Vector3.down, out var hit, .55f, mask, QueryTriggerInteraction.Ignore)
                || Mathf.Abs(hit.point.y - body.position.y) > MaxStep || hit.normal.y < .93f) return false;
            spot.y = hit.point.y - body.position.y;
            return !Physics.CheckCapsule(hit.point + Vector3.up * .21f, hit.point + Vector3.up * .88f,
                .18f, mask, QueryTriggerInteraction.Ignore);
        }

        public void Step(float dt, bool together, bool quiet, Transform body, Transform friend, Transform middle, Transform small)
        {
            PlayLift = 0;
            if (!together) { playing = false; clock = 0; return; }
            if (!playing)
            {
                clock = quiet ? clock + dt : 0;
                if (clock < Wait) return;
                clock = 0;
                act = next;
                Vector3 dir = Vector3.right;
                if (act == 2)
                {
                    if (!friend || Vector3.Distance(friend.position, body.position) > 2.6f) act = 0;
                    else dir = PetPhys.Flat(body.InverseTransformPoint(friend.position)).normalized;
                }
                if (dir.sqrMagnitude < .5f || !FindFloor(body, dir, out landing[2]))
                {
                    if (!FindFloor(body, -Vector3.right, out landing[2])) return;
                    dir = -Vector3.right;
                    act = 0;
                }
                if (act == 1 && !FindFloor(body, -dir, out landing[1])) act = 0;
                next = (next + 1) % 3;
                playing = true;
                home = false;
            }
            clock += dt;
            if (!home && (!quiet || clock >= Stay))
            {
                start[1] = middle.localPosition;
                start[2] = small.localPosition;
                home = true;
                returning = 0;
            }
            if (home)
            {
                returning += dt;
                if (returning >= ReturnTime) { playing = false; clock = 0; }
            }
            else if (act == 2) PlayLift = Hop(clock - .85f) + Hop(clock - 1.75f);
        }

        static float Hop(float t)
        {
            float u = Mathf.Clamp01(t / .48f);
            return 4 * u * (1 - u);
        }

        public void Pose(int layer, float floor, ref Vector3 pos, ref float pitch, ref float roll, ref float yaw)
        {
            if (!playing) return;
            float weight = Mathf.SmoothStep(0, 1, clock / OutTime) * (home ? 1 - returning / ReturnTime : 1);
            if (layer == 0 || (layer == 1 && act != 1))
            {
                yaw += Mathf.Atan2(landing[2].x, landing[2].z) * Mathf.Rad2Deg * weight * .72f;
                pitch += weight * (act == 1 ? 19 : 12);
                return;
            }
            if (home)
            {
                float u = Mathf.Clamp01(returning / (layer == 1 ? .26f : ReturnTime));
                pos = Vector3.Lerp(start[layer], pos, u) + Vector3.up * (4 * u * (1 - u) * .34f);
                roll += 12 * Mathf.Sin(u * Mathf.PI * 2);
                return;
            }
            float t = clock - (layer == 1 ? .56f : 0);
            float down = Mathf.Clamp01(t / OutTime);
            float hop = act == 1 ? 0 : Hop(t - .85f) + Hop(t - 1.75f);
            pos = Vector3.Lerp(pos, landing[layer] + Vector3.up * floor, down);
            pos.y += 4 * down * (1 - down) * .33f + hop * (act == 2 ? .42f : .18f);
            pitch += act == 1 ? down * (17 + 8 * Mathf.Sin(t * 3)) : -28 * hop;
            roll += down * Mathf.Sin(t * 4) * 10;
            yaw += down * Mathf.Atan2(landing[layer].x, landing[layer].z) * Mathf.Rad2Deg * (act == 2 ? 1 : -.6f);
        }
    }

    public static class ClayGait
    {
        public struct Sample
        {
            public float Lift, Press, Side, Pitch, Roll, Breath;
        }

        public static float Rate(int baseBall, int count, float speed)
        {
            float cadence = baseBall == 2 ? 2.95f : baseBall == 1 ? 4.7f : 3.35f;
            return Mathf.PI * cadence * Mathf.Lerp(.62f, 1f, speed) / (1f + .075f * (count - 1));
        }

        public static Sample Evaluate(int baseBall, int ball, int layer, float phase, float motion, float idle)
        {
            // 上層延後離開支點，頂球在中球回落時仍在空中。
            float lag = phase - .60f * layer;
            float cycle = Mathf.Repeat(lag / Mathf.PI, 1);
            float contact = baseBall == 2 ? .24f : baseBall == 1 ? .12f : .32f;
            float flight = Mathf.InverseLerp(contact, 1, cycle);
            float arc = 4 * flight * (1 - flight);
            float press = Mathf.Sin(Mathf.PI * Mathf.Clamp01(cycle / contact));
            float height = baseBall == 2 ? .128f : baseBall == 1 ? .036f : .049f;
            float swing = baseBall == 2 ? .009f : baseBall == 1 ? .030f : .014f;
            float waiting = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, 1.1f, idle));
            float beat = Mathf.Repeat(idle - 1.5f, 5.8f);
            float peek = waiting * Mathf.Sin(Mathf.PI * Mathf.Clamp01(beat / 1.2f));
            float bounce = Mathf.Clamp01((beat - .46f) / .36f);
            float curious = ball == 2 ? peek : 0;
            float side = (swing + .013f * layer) * Mathf.Sin(lag) * motion;
            float separation = ball == 2 ? .155f : .068f;
            return new Sample
            {
                Lift = arc * motion * (layer == 0 ? height : separation)
                    + curious * 4 * bounce * (1 - bounce) * (layer == 0 ? .066f : .105f),
                Press = press * motion * (layer == 0 ? .085f : .12f),
                Side = side,
                Pitch = (baseBall == 2 ? 10 - flight * 14 : 4 + 3 * press) * motion
                    - 10 * curious + (ball == 0 ? 4 * peek : 0) - layer * arc * motion * 7,
                Roll = -side * 185 + (ball == 1 ? 11 * peek : -5 * curious),
                Breath = waiting * Mathf.Sin(idle * (1.45f + ball * .48f) - layer * .6f) * .017f
            };
        }
    }
}
