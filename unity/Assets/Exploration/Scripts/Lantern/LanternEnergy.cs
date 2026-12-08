using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 提燈能量（2026-12-08，《提燈能量與雙態互動系統》）：能量屬於「這一盞」提燈，不跟著拿起、放下、換房間重置。
    /// - 開著就消耗（拿在手上、放在地上、放在桌上都一樣）；關著才恢復（關燈後稍等一下才開始回）。
    /// - 歸零自動熄滅（不會死亡、不會卡關）；恢復到 RelightMin 以上才能再點亮，避免一亮一滅來回閃。
    /// - 低於 LowFraction 是「偏低」：光圈慢慢收一點（單向，不會忽大忽小）、玻璃的呼吸明顯一點、提醒一次。
    /// 這是純數值，不碰場景；LanternPrototypeQA 依 EnergyEnabled 決定要不要用（正式遊戲目前不開，見設計文件）。
    /// </summary>
    public sealed class LanternEnergy
    {
        /// <summary>QA 參數（都可以調）：從滿到空的秒數、從空到滿的秒數、偏低門檻、可以重新點亮的最低能量。</summary>
        public float DrainSeconds = 45f,   // 使用者 2026-12-08：30 秒太趕，改 45 秒
 RechargeSeconds = 10f, LowFraction = 0.15f, RelightMin = 0.2f;
        /// <summary>關燈後過多久才開始恢復（秒）。</summary>
        public float RechargeDelay = 0.6f;
        /// <summary>偏低時光圈最多收到多少（1＝不收）。只在偏低時單向變小，回到 LowFraction 以上就是 1。</summary>
        public float LowRadius = 0.82f;

        /// <summary>0～1。</summary>
        public float Value { get; set; } = 1f;
        public bool Low => Value < LowFraction;
        /// <summary>0＝不偏低、1＝快沒了。</summary>
        public float LowBlend => LowFraction <= 0f ? 0f : 1f - Mathf.Clamp01(Value / LowFraction);
        public float RadiusFactor => Mathf.Lerp(LowRadius, 1f, 1f - LowBlend);
        public bool CanLight => Value >= RelightMin;
        /// <summary>剛剛因為沒能量熄掉：光圈慢慢收合（下次點亮時清掉）。</summary>
        public bool Fading { get; private set; }
        /// <summary>這次點亮之後已經提醒過「偏低」了（重新點亮、恢復到門檻以上才會再提醒）。</summary>
        public bool LowWarned { get; private set; }
        public int Depletions { get; private set; }
        public int LowWarnings { get; private set; }
        private float offFor;

        /// <summary>
        /// 每個影格呼叫。on＝提燈現在開著（不論放在哪裡）。
        /// 回傳：1＝這一格剛耗盡（呼叫的人要把燈關掉）、2＝這一格剛變成偏低（提醒一次）、0＝沒事。
        /// </summary>
        public int Step(float dt, bool on)
        {
            if (dt <= 0f) return 0;
            if (on)
            {
                offFor = 0f;
                Fading = false;
                bool wasLow = Low;
                Value = Mathf.Max(0f, Value - dt / Mathf.Max(0.1f, DrainSeconds));
                if (Value <= 0f) { Depletions++; Fading = true; return 1; }
                if (Low && !wasLow && !LowWarned) { LowWarned = true; LowWarnings++; return 2; }
                return 0;
            }
            offFor += dt;
            if (offFor >= RechargeDelay) Value = Mathf.Min(1f, Value + dt / Mathf.Max(0.1f, RechargeSeconds));
            if (!Low) LowWarned = false;
            return 0;
        }

        public void Refill() { Value = 1f; Fading = false; LowWarned = false; offFor = 0f; }
    }
}
