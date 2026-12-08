using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 提燈能量與雙態互動（2026-12-08，《提燈能量與雙態互動系統｜Unity 開發指令》）。
    /// 同一盞提燈（LanternRig）＋同一套放下／拿回（LanternV2Puzzles.PlaceLanternAt／PickUpLantern），只是多了能量：
    /// - EnergyEnabled＝false（正式遊戲目前的預設）：完全是舊行為，不耗能、沒有呼吸、不會熄。
    /// - 提燈能量 QA 場景會打開它（LanternEnergyQA＝true 時自動打開）。正式遊戲要不要開，等使用者在 QA 試過再決定。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        /// <summary>提燈能量 QA 場景（獨立場景勾選；正式遊戲不勾）：另外蓋一間暗房，從那裡開始、右上角顯示能量。</summary>
        public bool LanternEnergyQA;
        /// <summary>提燈能量開關（LanternEnergyQA 會自動打開）。正式遊戲目前關著。</summary>
        public bool EnergyEnabled;
        public readonly LanternEnergy Energy = new LanternEnergy();
        public LanternEnergyQA EnergyQA { get; private set; }
        /// <summary>第一次在「需要提燈的動作」中熄燈時說的一句（只會說一次，§16.4 純文字字幕）。</summary>
        public const string FirstDarkWho = "牧羊人", FirstDarkLine = "看不清了……";
        public const string FirstDarkEvent = "lantern.firstDark";
        /// <summary>能量不夠、點不亮時的提示。</summary>
        public const string TooWeakToast = "（燈芯還沒緩過來……再等一下）";
        public int RelightRefused { get; private set; }
        /// <summary>近看時記憶內容的可見程度（0＝淡掉、1＝清楚），平順變化。</summary>
        public float MemoryLayerAlpha { get; private set; } = 1f;
        private bool onWas = true;

        private void SetupEnergy()
        {
            if (LanternEnergyQA) EnergyEnabled = true;
            if (EnergyEnabled) Rig.Energy = Energy;
            if (LanternEnergyQA) EnergyQA = new LanternEnergyQA(this);
            onWas = Rig.On;
        }

        /// <summary>F：開關提燈。拿在手上或放在地上、桌上都可以開關（放著的燈不用先拿回來）。能量不夠時點不亮，給一句提示。</summary>
        public void ToggleLantern()
        {
            if (!Rig.On && Rig.Energy != null && !Rig.Energy.CanLight)
            {
                RelightRefused++;
                Flow?.ShowToast(TooWeakToast, 1.8f);
                Audio?.Play(LanternAudio.Toggle, 0.3f);
                return;
            }
            Rig.Toggle();
            Audio?.Play(LanternAudio.Toggle, 0.7f);
        }

        /// <summary>現在這一刻，提燈的光照得到正在近看的東西嗎（拿在手上＝照得到；放著＝要在光圈附近）。</summary>
        public bool InspectLit
        {
            get
            {
                if (!Rig.On || Rig.CurrentRadius < 0.2f) return false;
                if (!Rig.PlacedAt.HasValue) return true;
                return Vector3.Distance(Rig.PlacedAt.Value, Cam.transform.position) < Rig.CurrentRadius * 1.6f;
            }
        }

        /// <summary>現在在做「需要提燈」的事嗎（近看有記憶內容的東西、細部操作、站在沒錨定的記憶結構上）。</summary>
        public bool LanternDependentAction =>
            Inspecting != null && Inspecting.HasMemoryLayer || EnergyQA != null && EnergyQA.LanternDependent;

        private void StepEnergy(float dt, LanternActionInput act)
        {
            if (Rig.Energy != null)
            {
                int ev = Energy.Step(dt, Rig.On);
                if (ev == 1)
                {
                    // 耗盡：自動熄滅（光圈慢慢收合＋一聲輕輕的熄火聲；不閃、不震、不扣血）。
                    Rig.SetOn(false);
                    Audio?.Play(LanternAudio.LanternGutter, 0.55f);
                }
                else if (ev == 2)
                {
                    // 偏低：提一次（燈舉進畫面一下讓人看到它變弱＋一聲低低的嗡）。
                    Rig.ShowLantern(1.6f);
                    Audio?.Play(LanternAudio.LanternLow, 0.45f);
                }
            }
            // 第一次在需要提燈的動作中熄燈（手動關或耗盡都算）：說一句，只說一次。
            if (onWas && !Rig.On && LanternDependentAction && World.Events.Once(FirstDarkEvent))
                Subtitles.Say(FirstDarkWho, FirstDarkLine);
            onWas = Rig.On;
            // 近看中的記憶內容：有光＝慢慢浮現，沒光＝慢慢淡掉（約 0.6 秒）；看過的頁記下來（熄燈不會清掉）。
            bool lit = InspectLit;
            MemoryLayerAlpha = dt > 0f ? Mathf.MoveTowards(MemoryLayerAlpha, lit ? 1f : 0f, dt / 0.6f) : (lit ? 1f : 0f);
            if (Inspecting != null && Inspecting.HasMemoryLayer && MemoryLayerAlpha > 0.95f && InspectPage < 31)
                Inspecting.MemorySeenMask |= 1 << InspectPage;
            EnergyQA?.Step(dt, act);
        }

        /// <summary>近看頁面的文字：紙上的字＋（有記憶內容時）只在光下浮現的那幾行。</summary>
        public string InspectPageText(LanternInspectable ins, int page)
        {
            var baseText = ins.Pages.Length > 0 ? ins.Pages[Mathf.Clamp(page, 0, ins.Pages.Length - 1)] : "";
            if (!ins.HasMemoryLayer || page >= ins.MemoryPages.Length || string.IsNullOrEmpty(ins.MemoryPages[page])) return baseText;
            float a = MemoryLayerAlpha;
            string mem = a > 0.02f
                ? "<color=#E8C48A" + ((int)(Mathf.Clamp01(a) * 255f)).ToString("X2") + ">" + ins.MemoryPages[page] + "</color>"
                : "";
            string faded = a < 0.98f ? "<color=#9A968E" + ((int)((1f - Mathf.Clamp01(a)) * 200f)).ToString("X2") + ">" + ins.FadedText + "</color>" : "";
            return baseText + "\n\n" + (a >= 0.5f ? mem : faded);
        }
    }
}
