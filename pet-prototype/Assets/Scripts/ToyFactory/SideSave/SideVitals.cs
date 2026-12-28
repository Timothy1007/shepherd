using System;
using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    /// <summary>
    /// 把縫線、存檔和重生接到橫版場景。排在場景的 Update 之後、鏡頭的 LateUpdate 之前：
    /// 受傷可能發生在移動到一半時，等那一步走完再換位置，才不會被後半段的移動蓋掉。
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class SideVitals : MonoBehaviour
    {
        private Action<ISet<string>, bool> restore;
        private Func<bool> busy;
        private bool restoring;

        public SideLife Life { get; } = new SideLife();
        public SideProgress Progress { get; private set; }
        /// <summary>歸零後醒來的那一刻，給畫面和聲音用。</summary>
        public event Action OnWake;

        /// <param name="restoreScene">把場景還原成這些旗標；true 代表站在燈旁，false 是包裝間起點。</param>
        /// <param name="isBusy">換房等演出中不受傷。</param>
        public void Begin(SideProgress progress, Action<ISet<string>, bool> restoreScene, Func<bool> isBusy)
        {
            Progress = progress;
            restore = restoreScene;
            busy = isBusy;
            Life.Refill();
            if (!Progress.Empty) Restore();
        }

        public void Record(string key)
        {
            // 還原場景時機關會被擺成完成的樣子，那不是玩家做到的
            if (!restoring) Progress.Add(key);
        }

        /// <summary>敵人或危險機械碰到時呼叫，每幀呼叫也只扣一格。普通失足不要呼叫。</summary>
        public bool Hurt() => !busy() && Life.Hurt();

        /// <summary>重開試玩：補滿縫線，不碰存檔。</summary>
        public void Restarted() => Life.Refill();

        public void Step(float dt)
        {
            Life.Step(dt);
            if (!Life.Empty) return;
            Life.Wake();
            Restore();
            OnWake?.Invoke();
        }

        private void Restore()
        {
            restoring = true;
            try { restore(Progress.Keys(), Progress.AtLamp); }
            finally { restoring = false; }
        }

        private void Update()
        {
            if (Progress == null) return;
            // R 從包裝間、F6 從岔路重開試玩，場景自己處理位置，這裡只補滿縫線
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.F6)) Restarted();
#if UNITY_EDITOR
            // 敵人還沒做好之前，用這個鍵試受傷和重生
            if (Input.GetKeyDown(KeyCode.F7)) Hurt();
#endif
            Step(Time.deltaTime);
        }

        // 暫用提示，滿血時不顯示。正式外觀換好後拿掉這段即可
        private void OnGUI()
        {
            if (Progress == null || Life.Stitches == SideLife.Full) return;
            GUI.Box(new Rect(16f, 30f, 130f, 30f), "縫線　" + new string('●', Life.Stitches) + new string('○', SideLife.Full - Life.Stitches));
        }
    }
}