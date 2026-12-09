using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 廚房側院門前那座倒下來的高櫃（使用者 2026-12-09 第二輪）：
    ///   橫躺在門前 → E 扶起來（青春期以後；幼年扶不動），立回門邊的角落 → 櫃子後面的牆慢慢變回一扇門（RevealKitchenYardPassage）。
    /// 外面（側院）那一側一直是牆：從外面進不來，只能從廚房這邊把櫃子扶起來。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        public const float YardCabinetLiftSeconds = 1.2f;
        public const string YardCabinetTooHeavy = "（櫃子好重……現在的你扶不動它）";

        public int YardCabinetState => World.Home != null && World.Home.YardCabinet != null ? World.Home.YardCabinetState : -1;
        public bool YardCabinetMoving => World.Home != null && World.Home.YardCabinetAnim < 1f;

        private void BindYardCabinet(LanternGraybox.GroundFloorProps h)
        {
            var u = h.YardCabinetUse;
            if (u == null || u.OnUse != null) return;
            u.PromptFn = () =>
            {
                if (h.YardCabinetAnim < 1f || h.YardCabinetState >= 2) return "";
                if (Age == MemoryAge.Child) return YardCabinetTooHeavy;
                return "E 把倒下的櫃子扶起來";
            };
            u.OnUse = () =>
            {
                if (h.YardCabinetAnim < 1f || h.YardCabinetState >= 2) return;
                if (Age == MemoryAge.Child) { Flow.ShowToast(YardCabinetTooHeavy, 2.5f); return; }
                h.YardCabinetState = 1;   // 扶起來的途中
                h.YardCabinetAnim = 0f;
                Audio?.Play(LanternAudio.Grab, 0.5f);
            };
        }

        private void StepYardCabinet(float dt)
        {
            var h = World.Home;
            if (h == null || h.YardCabinet == null) return;
            BindYardCabinet(h);
            if (h.YardCabinetAnim >= 1f) return;
            h.YardCabinetAnim = Mathf.Min(1f, h.YardCabinetAnim + dt / YardCabinetLiftSeconds);
            float k = Mathf.SmoothStep(0f, 1f, h.YardCabinetAnim);
            // 先抬起來（轉回直立），一邊挪回門邊的角落。
            h.YardCabinet.SetPositionAndRotation(Vector3.Lerp(h.YardCabinetLeanPos, h.YardCabinetPushedPos, k), Quaternion.Slerp(h.YardCabinetLeanRot, h.YardCabinetUprightRot, k));
            Physics.SyncTransforms();
            if (h.YardCabinetAnim < 1f) return;
            Audio?.Play(LanternAudio.Impact, 0.6f);
            h.YardCabinetState = 2;
            World.Events.Mark("moved:kitchen.yardCabinet");
            World.RevealKitchenYardPassage();
            Flow.ShowToast("（櫃子立回角落了。它剛才倒著擋住的地方……原本是一扇門）", 3f);
        }

        /// <summary>測試、除錯用：直接把倒下的櫃子扶起來（門照常慢慢出現）。</summary>
        public void DebugClearYardCabinet()
        {
            var h = World.Home;
            if (h == null || h.YardCabinet == null) return;
            BindYardCabinet(h);
            if (h.YardCabinetState >= 2) return;
            h.YardCabinetState = 1;
            h.YardCabinetAnim = 0f;
            for (int i = 0; i < 200 && h.YardCabinetAnim < 1f; i++) StepYardCabinet(1f / 30f);
        }
    }
}
