using System.Collections.Generic;
using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 記憶中的東西（能力原型，見 docs/design/CORE_LOOP_AND_ABILITIES_V1.md 第 4 節）：
    /// 「照」——只存在於記憶中的東西，被提燈照到時看得到、踩得到、會擋路；光移開約 0.4 秒後消失。
    /// 「定」——被定住的記憶在沒有光的時候也維持住（看得到、踩得到），邊緣的光隨剩餘時間變弱。
    /// 有偏差的記憶（Biased）：在光裡會晃動、時有時無，而且定不住。
    /// </summary>
    public sealed class LanternMemory : MonoBehaviour
    {
        public string Label = "記憶中的東西";
        public bool Biased;
        public Collider Solid;
        public Vector3[] Probes = { Vector3.zero };
        public float HoldTime { get; private set; }
        public float HoldTotal { get; private set; } = 1f;
        public bool Lit { get; private set; }
        public bool Held => HoldTime > 0f || Anchored;
        /// <summary>
        /// 已錨定（提燈能量 QA，2026-12-08）：沒有光也一直維持（看得到、踩得到），直到解除。
        /// 預設 false＝舊行為；能力原型的「定」仍是有時間限制的 TryHold，兩者的關係待使用者決定（見能量 QA 文件）。
        /// </summary>
        public bool Anchored;
        /// <summary>
        /// 站在上面時的緩衝秒數（預設 0＝舊行為：光離開約 0.4 秒就消失）。
        /// 大於 0 時：玩家站在上面而光離開，結構先「不穩」（看得到、邊緣光變冷變弱）這麼久才消失，不會一下子掉下去。
        /// </summary>
        public float StandBuffer;
        /// <summary>玩家現在站在這個結構上嗎（StandBuffer 用；null＝不知道＝沒站）。</summary>
        public System.Func<bool> StoodOn;
        /// <summary>0＝穩定（有光或已錨定）～1＝即將消失。</summary>
        public float Instability => 1f - left;
        /// <summary>正在用站立緩衝撐著（沒有光、玩家站在上面、還沒消失）。</summary>
        public bool Buffering { get; private set; }
        private float left;   // 一開始不存在（和舊的 grace＝0 一樣）
        /// <summary>現在踩得到、擋得住。</summary>
        public bool Present => Solid != null && Solid.enabled;
        public const float Grace = 0.4f;

        private readonly List<Material> mats = new List<Material>();
        private float grace, seed, mode = -1f;
        private static readonly int ModeId = Shader.PropertyToID("_Mode");
        private static readonly int EdgeId = Shader.PropertyToID("_EmissionColor");

        /// <summary>把底下所有網格換成自己的材質副本（才能單獨切換「定住時沒有光也顯示」）。</summary>
        public void Init(Collider solid)
        {
            Solid = solid;
            seed = (transform.position.x * 13.1f + transform.position.z * 7.7f) % 100f;
            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                for (int i = 0; i < arr.Length; i++)
                {
                    if (arr[i] == null) continue;
                    arr[i] = new Material(arr[i]) { name = arr[i].name + "_Mem", hideFlags = HideFlags.DontSave };
                    mats.Add(arr[i]);
                }
                r.sharedMaterials = arr;
            }
            if (Solid != null) Solid.enabled = false;
            Apply(false);
        }

        public void Step(float dt, float time)
        {
            bool lit = false;
            foreach (var p in Probes) if (LanternReveal.IsReal(transform.TransformPoint(p))) { lit = true; break; }
            // 有偏差的記憶：照到了也時有時無（大約三成的時間會掉）。
            if (Biased && lit) lit = Mathf.PerlinNoise(time * 1.6f, seed) > 0.34f;
            Lit = lit;
            if (HoldTime > 0f) HoldTime = Mathf.Max(0f, HoldTime - dt);
            bool want = lit || HoldTime > 0f || Anchored;
            // left：1＝穩定、0＝消失。舊行為＝光離開後 Grace（0.4 秒）內從 1 降到 0（等同原本的 grace 倒數）。
            // 站在上面且 StandBuffer > 0：改用 StandBuffer 秒慢慢降（先不穩、看得到，最後才消失）。
            bool standing = !want && StandBuffer > 0f && left > 0f && StoodOn != null && StoodOn();
            left = want ? 1f : Mathf.Max(0f, left - dt / (standing ? StandBuffer : Grace));
            grace = left * Grace;
            Buffering = standing && left > 0f;
            if (Solid != null) Solid.enabled = left > 0f;
            Apply(HoldTime > 0f || Anchored);
        }

        private void Apply(bool held)
        {
            // 站立緩衝中：沒有光也要看得到（玩家才知道腳下在變不穩）。
            float m = held || Buffering ? (float)LanternReveal.Mode.AlwaysReal : (float)LanternReveal.Mode.RealOnly;
            if (m != mode) { foreach (var mat in mats) mat.SetFloat(ModeId, m); mode = m; }
            // 定住時邊緣有一圈淡淡的暖光，越接近結束越弱（倒數）；錨定＝穩定的暖光；站立緩衝＝冷掉、越來越弱的光。
            var glow = Anchored ? new Color(0.9f, 0.7f, 0.35f) * 0.4f
                : held ? new Color(0.9f, 0.7f, 0.35f) * (0.15f + 0.45f * (HoldTime / Mathf.Max(0.01f, HoldTotal)))
                : Buffering ? new Color(0.45f, 0.55f, 0.8f) * (0.05f + 0.4f * left)
                : Color.black;
            foreach (var mat in mats) mat.SetColor(EdgeId, glow);
        }

        /// <summary>試著定住。有偏差的記憶定不住（回傳 false）。</summary>
        public bool TryHold(float seconds)
        {
            if (Biased) return false;
            HoldTime = HoldTotal = seconds;
            grace = Grace;
            left = 1f;
            if (Solid != null) Solid.enabled = true;
            Apply(true);
            return true;
        }

        public void Release() { HoldTime = 0f; Anchored = false; Apply(false); }

        private void OnDestroy() { foreach (var m in mats) if (m != null) Object.DestroyImmediate(m); }
    }
}
