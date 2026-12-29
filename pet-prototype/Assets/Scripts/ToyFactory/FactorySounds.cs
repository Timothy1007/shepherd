using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public enum FactorySound { Grab, PutDown, Throw, Success, Refuse, Cloth, Wood, Metal, Hurt }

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
            // 連續打同一個東西時音高略有變化，才不會像機器
            speaker.pitch = sound >= FactorySound.Cloth ? Random.Range(0.93f, 1.07f) : 1f;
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
                case FactorySound.Cloth: return Knock(sound, 0.13f, 150f, 95f, 0.3f, 0.12f, 0.9f);
                case FactorySound.Wood: return Knock(sound, 0.15f, 240f, 150f, 0.75f, 0.45f, 0.5f);
                case FactorySound.Metal: return Ring(sound, 0.26f);
                case FactorySound.Hurt: return Knock(sound, 0.28f, 430f, 150f, 0.6f, 0.1f, 0.8f);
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
            return Clip(sound, wave);
        }

        // 打擊聲：一個下滑的低音加上雜訊。bright 越大雜訊越清脆，像木頭；越小越悶，像布。
        private static AudioClip Knock(FactorySound sound, float seconds, float from, float to, float body, float bright, float noise)
        {
            var wave = new float[Mathf.CeilToInt(Rate * seconds)];
            var random = new System.Random((int)sound);
            float turn = 0f, soft = 0f;
            for (int i = 0; i < wave.Length; i++)
            {
                float t = (float)i / wave.Length;
                turn += 2f * Mathf.PI * Mathf.Lerp(from, to, t) / Rate;
                soft += ((float)random.NextDouble() * 2f - 1f - soft) * bright;
                float fade = Mathf.Min(1f, t * 40f) * (1f - t) * (1f - t);
                // 悶的雜訊被濾掉很多，補回音量
                wave[i] = Mathf.Clamp((Mathf.Sin(turn) * body + soft * noise / Mathf.Sqrt(bright)) * fade, -1f, 1f);
            }
            return Clip(sound, wave);
        }

        // 不成整數倍的幾個音疊在一起，聽起來就像鐵皮
        private static AudioClip Ring(FactorySound sound, float seconds)
        {
            var wave = new float[Mathf.CeilToInt(Rate * seconds)];
            for (int i = 0; i < wave.Length; i++)
            {
                float t = (float)i / wave.Length, angle = 2f * Mathf.PI * i / Rate;
                float tone = Mathf.Sin(angle * 830f) * 0.5f + Mathf.Sin(angle * 1370f) * 0.3f + Mathf.Sin(angle * 2210f) * 0.2f;
                wave[i] = tone * Mathf.Min(1f, t * 60f) * Mathf.Pow(1f - t, 3f);
            }
            return Clip(sound, wave);
        }

        private static AudioClip Clip(FactorySound sound, float[] wave)
        {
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
