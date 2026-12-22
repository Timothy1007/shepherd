using UnityEngine;

namespace PetProto
{
    // Visual motion only. One cycle is a left/right pair, or two small-ball hops.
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
            // A short ground contact followed by a ballistic arc. Upper balls yield
            // after contact instead of adding a second full hop per layer.
            float lag = phase - .43f * layer;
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
            float side = swing * Mathf.Sin(lag) * motion * (1 + .32f * layer);
            return new Sample
            {
                Lift = arc * motion * (layer == 0 ? height : .008f * layer)
                    + curious * 4 * bounce * (1 - bounce) * (layer == 0 ? .066f : .016f),
                Press = press * motion * (layer == 0 ? .085f : .045f),
                Side = side,
                Pitch = (baseBall == 2 ? 10 - flight * 14 : 4 + 3 * press) * motion
                    - 10 * curious + (ball == 0 ? 4 * peek : 0),
                Roll = -side * 185 + (ball == 1 ? 11 * peek : -5 * curious),
                Breath = waiting * Mathf.Sin(idle * (1.45f + ball * .48f) - layer * .6f) * .017f
            };
        }
    }
}