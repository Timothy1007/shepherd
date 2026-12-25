using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public enum FactorySound { Grab, PutDown, Throw, Success, Refuse }

    /// <summary>灰盒用的短音，用程式算出來，不需要音檔。之後有正式音效就換掉這個類別。</summary>
    public sealed class FactorySounds
    {
        private const int Rate = 22050;
        private const float Volume = 0.22f;
        private readonly GameObject owner;
        private readonly Dictionary<FactorySound, AudioClip> clips = new Dictionary<FactorySound, AudioClip>();
        private AudioSource speaker;

        public FactorySounds(GameObject owner) { this.owner = owner; }

        public void Play(FactorySound sound)
        {
            if (!Application.isPlaying) return;   // EditMode 測試不需要聲音
            if (speaker == null)
            {
                speaker = owner.AddComponent<AudioSource>();
                speaker.playOnAwake = false;
                speaker.spatialBlend = 0f;
            }
            if (!clips.TryGetValue(sound, out var clip)) clips[sound] = clip = Make(sound);
            speaker.PlayOneShot(clip, Volume);
        }

        // 從哪個音高滑到哪個音高、多長（秒）
        private static AudioClip Make(FactorySound sound)
        {
            switch (sound)
            {
                case FactorySound.Grab: return Tone(sound, 420f, 640f, 0.09f);
                case FactorySound.PutDown: return Tone(sound, 260f, 150f, 0.12f);
                case FactorySound.Throw: return Tone(sound, 700f, 300f, 0.16f);
                case FactorySound.Success: return Tone(sound, 660f, 990f, 0.28f);
                default: return Tone(sound, 170f, 140f, 0.16f);
            }
        }

        private static AudioClip Tone(FactorySound sound, float from, float to, float seconds)
        {
            var wave = new float[Mathf.CeilToInt(Rate * seconds)];
            float turn = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float t = (float)i / wave.Length;
                turn += 2f * Mathf.PI * Mathf.Lerp(from, to, t) / Rate;
                wave[i] = Mathf.Sin(turn) * Mathf.Min(1f, t * 20f) * (1f - t) * (1f - t);   // 頭尾收小，才不會有啪的雜音
            }
            var clip = AudioClip.Create("Greybox " + sound, wave.Length, 1, Rate, false);
            clip.SetData(wave, 0);
            return clip;
        }

        public void Release()
        {
            foreach (var clip in clips.Values) Object.Destroy(clip);
            clips.Clear();
        }
    }
}
