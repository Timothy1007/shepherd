using UnityEngine;

namespace PetProto.ToyFactory
{
    // 互動回饋：選中的東西會亮、成功時彈一下、做不到時說原因，各有一個短音效。
    // 只看 FactoryHands 和機關發出的事件，不影響玩法；之後正式的特效和聲音整個換掉就好。
    public sealed partial class ToyFactoryGame
    {
        private const float ToastTime = 1.8f, PulseTime = 0.35f, PulseSize = 0.28f;
        private const float GlowRate = 5f, GlowLow = 0.25f, GlowHigh = 0.6f;   // 往白色混多少
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        /// <summary>畫面中間偏下的短訊息：丟中、裝好，或做不到的原因。</summary>
        public string Toast { get; private set; } = "";
        public bool ToastIsRefusal { get; private set; }
        /// <summary>現在亮著的東西，也就是按 E 會抓的那個。</summary>
        public Renderer Glowing { get; private set; }

        private float toastLeft, pulseLeft, glowClock;
        private Transform pulsing;
        private MaterialPropertyBlock glow;
        private FactorySounds sounds;

        private void ListenForFeedback()
        {
            glow = new MaterialPropertyBlock();
            sounds = new FactorySounds(gameObject);
            Hands.OnCue += Answer;
            World.Latch.OnFilled += () =>
            {
                Tell("裝好了，盒蓋打開了");
                Pulse(World.Button.transform);
                sounds.Play(FactorySound.Success);
            };
            foreach (var board in World.Boards)
                board.OnHit += () =>
                {
                    int hit = World.Boards.FindAll(one => one.Hit).Count;
                    Tell($"丟中了！（{hit}/{World.Boards.Count}）");
                    Pulse(board.Look);
                    sounds.Play(FactorySound.Success);
                };
        }

        private void Answer(HandCue cue)
        {
            if (cue != HandCue.Refuse && ToastIsRefusal) Toast = "";   // 已經做對了，紅字不用留著
            switch (cue)
            {
                case HandCue.Grab: sounds.Play(FactorySound.Grab); break;
                case HandCue.PutDown: sounds.Play(FactorySound.PutDown); break;
                case HandCue.Throw: sounds.Play(FactorySound.Throw); break;
                case HandCue.Refuse:
                    Tell(Hands.Refusal, true);
                    sounds.Play(FactorySound.Refuse);
                    break;
            }
        }

        private void Tell(string text, bool refusal = false)
        {
            Toast = text;
            ToastIsRefusal = refusal;
            toastLeft = ToastTime;
        }

        private void Pulse(Transform look)
        {
            if (pulsing != null) pulsing.localScale = Vector3.one;
            pulsing = look;
            pulseLeft = PulseTime;
        }

        private void ShowFeedback(float dt)
        {
            toastLeft -= dt;
            if (toastLeft <= 0f) Toast = "";
            if (pulsing != null)
            {
                pulseLeft = Mathf.Max(0f, pulseLeft - dt);
                pulsing.localScale = Vector3.one * (1f + PulseSize * Mathf.Sin(Mathf.PI * pulseLeft / PulseTime));
                if (pulseLeft <= 0f) pulsing = null;
            }

            var next = Hands.Target != null ? Hands.Target.GetComponent<Renderer>() : null;
            // 擋在鏡頭前面變半透明的東西由 FactorySightline 管顏色，兩邊不要搶
            if (next != null && Sightline.Fades(next)) next = null;
            if (Glowing != next)
            {
                if (Glowing != null && !Sightline.Fades(Glowing)) Glowing.SetPropertyBlock(null);
                Glowing = next;
                glowClock = 0f;
            }
            if (Glowing == null) return;
            glowClock += dt;
            float mix = Mathf.Lerp(GlowLow, GlowHigh, 0.5f + 0.5f * Mathf.Sin(glowClock * GlowRate));
            glow.SetColor(BaseColor, Color.Lerp(Glowing.sharedMaterial.color, Color.white, mix));
            Glowing.SetPropertyBlock(glow);
        }
    }
}
