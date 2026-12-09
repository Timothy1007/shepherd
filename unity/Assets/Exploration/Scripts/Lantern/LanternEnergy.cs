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
 RechargeSeconds = 30f, LowFraction = 0.15f, RelightMin = 0.1f;
        /// <summary>
        /// 餘燼（使用者 2026-12-09：自然恢復太快，燈不寶貴）：關燈只會慢慢回到 EmberCap（從空到餘燼要 RechargeSeconds 秒），
        /// 再往上只能靠「做事」：解開記憶、在錨定回來的暖光旁邊休息（Gain）。保底＝永遠夠錨定一次、夠照路，不會卡死。
        /// </summary>
        public float EmberCap = 0.25f;
        /// <summary>燈放在地上／桌上時的耗電倍率（省電模式：讓燈照著謎題，自己去做事）。</summary>
        public float PlacedDrainScale = 0.35f;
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
        /// <summary>燈火有多旺（給提燈本體的火焰、玻璃用）：滿＝1，越少越暗，餘燼那一截明顯黯淡。光圈不跟著變（顯形範圍要穩定）。</summary>
        public float FlameLevel => Mathf.Lerp(0.12f, 1f, Mathf.Clamp01(Value));
        /// <summary>提燈點光源的亮度倍率：燈火越少照得越暗（跟著能量慢慢變，不閃）；光圈＝顯形範圍不變。</summary>
        public float LightLevel => Mathf.Lerp(0.5f, 1f, Mathf.Clamp01(Value));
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
        public int Step(float dt, bool on, bool placed = false)
        {
            if (dt <= 0f) return 0;
            if (on)
            {
                offFor = 0f;
                Fading = false;
                bool wasLow = Low;
                Value = Mathf.Max(0f, Value - dt * (placed ? PlacedDrainScale : 1f) / Mathf.Max(0.1f, DrainSeconds));
                if (Value <= 0f) { Depletions++; Fading = true; return 1; }
                if (Low && !wasLow && !LowWarned) { LowWarned = true; LowWarnings++; return 2; }
                return 0;
            }
            offFor += dt;
            if (offFor >= RechargeDelay && Value < EmberCap) Value = Mathf.Min(EmberCap, Value + dt * EmberCap / Mathf.Max(0.1f, RechargeSeconds));
            if (!Low) LowWarned = false;
            return 0;
        }

        public void Refill() { Value = 1f; Fading = false; LowWarned = false; offFor = 0f; }

        /// <summary>花掉一截燈火（錨定等）。不夠就不花、回傳 false。</summary>
        public bool Spend(float amount)
        {
            if (Value + 1e-4f < amount) return false;
            Value = Mathf.Max(0f, Value - amount);
            return true;
        }

        /// <summary>補回燈火（解開記憶、在暖光旁休息）：可以超過餘燼、最多到滿。</summary>
        public void Gain(float amount)
        {
            if (amount <= 0f) return;
            Value = Mathf.Min(1f, Value + amount);
            if (!Low) LowWarned = false;
        }
    }
}
