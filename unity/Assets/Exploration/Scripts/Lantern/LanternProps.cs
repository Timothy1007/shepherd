using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>可以被穩定器牽引（浮起、搬動、蓄力丟出）的物件。</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class LanternTetherable : MonoBehaviour
    {
        public string Label = "物件";
        public Rigidbody Body { get; private set; }
        public bool Held { get; set; }
        /// <summary>被丟出後一小段時間內撞到練習靶會讓它暈眩。</summary>
        public float ThrownTimer { get; set; }
        /// <summary>牽引時離眼睛多遠（0＝依抓起時的距離，1.5～2.6 m）。小東西（改衣店的紙箱、凳子）拉近一點比較好控制。</summary>
        public float HoldDistance;

        /// <summary>原本的位置（掉出世界時回到這裡）。</summary>
        public Vector3 HomePosition;
        public Quaternion HomeRotation;

        public void Init(float mass)
        {
            HomePosition = transform.position;
            HomeRotation = transform.rotation;
            Body = GetComponent<Rigidbody>();
            Body.mass = mass;
            Body.drag = 0.2f;
            Body.angularDrag = 0.6f;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        public void Awake()
        {
            if (Body == null) Body = GetComponent<Rigidbody>();
        }
    }

    /// <summary>
    /// 可以被復原的物件：異域裡倒下／錯位（BrokenPose），持續施放後像倒帶一樣回到原位（FixedPose）。
    /// 中途放開會慢慢倒回去；完成後永久恢復，附近變成穩定區。
    /// </summary>
    public sealed class LanternRestorable : MonoBehaviour
    {
        public string Label = "物件";
        public Vector3 BrokenPosition, FixedPosition;
        public Quaternion BrokenRotation, FixedRotation;
        public float Seconds = 1.6f;
        public float Progress { get; private set; }
        public bool Done { get; private set; }
        public float AnchorRadius = 1.5f;
        /// <summary>手要伸到的高度（世界 y）；NegativeInfinity＝不檢查。小孩搆不到時要墊東西（例如 S1 電箱的拉桿）。</summary>
        public float ReachY = float.NegativeInfinity;
        /// <summary>true＝點一下 E 就自己完成（例如電箱的拉桿：拉下去就好，不用一直按著）。</summary>
        public bool TapToUse;
        /// <summary>點一下之後正在自己完成。</summary>
        public bool AutoRun { get; set; }

        /// <summary>QA／測試用：直接完成。</summary>
        public void ForceDone()
        {
            Progress = 1f;
            Done = true;
            Apply();
        }

        public void Init(Vector3 brokenPos, Quaternion brokenRot, Vector3 fixedPos, Quaternion fixedRot)
        {
            BrokenPosition = brokenPos;
            BrokenRotation = brokenRot;
            FixedPosition = fixedPos;
            FixedRotation = fixedRot;
            Apply();
        }

        /// <summary>推進一個影格；casting＝正在對它施放。回傳是否剛好完成。</summary>
        public bool Step(float dt, bool casting)
        {
            if (Done) return false;
            if (AutoRun) casting = true;
            Progress = Mathf.Clamp01(Progress + (casting ? dt / Seconds : -dt / (Seconds * 1.6f)));
            Apply();
            if (Progress >= 1f)
            {
                Done = true;
                if (AnchorRadius > 0f) LanternReveal.AddAnchor(FixedPosition + Vector3.up * 0.6f, AnchorRadius); // 0＝不留穩定區光圈
                return true;
            }
            return false;
        }

        private void Apply()
        {
            // 先慢後快、最後輕輕落定（倒帶感）。
            float k = Mathf.SmoothStep(0f, 1f, Progress);
            float lift = Mathf.Sin(Progress * Mathf.PI) * 0.12f;
            transform.position = Vector3.Lerp(BrokenPosition, FixedPosition, k) + Vector3.up * lift;
            transform.rotation = Quaternion.Slerp(BrokenRotation, FixedRotation, k);
        }
    }

    /// <summary>練習靶（簡化的失序體）：左右飄移；被穩定能量或丟出的物件打中會暈眩並出現干擾粒子。</summary>
    public sealed class LanternTarget : MonoBehaviour
    {
        public Vector3 A, B;
        public float Speed = 0.35f;
        public int Hits { get; private set; }
        public float StunTimer { get; private set; }
        public bool Stunned => StunTimer > 0f;
        public ParticleSystem Glitch;
        public Renderer[] Parts;
        private float phase;

        public void Hit(float strength)
        {
            Hits++;
            StunTimer = Mathf.Lerp(1.2f, 2.6f, Mathf.Clamp01(strength));
            if (Glitch != null) Glitch.Emit(Mathf.RoundToInt(Mathf.Lerp(18f, 50f, strength)));
        }

        public void Step(float dt, float time)
        {
            if (StunTimer > 0f)
            {
                StunTimer -= dt;
                // 暈眩：抖動、身上一塊塊閃過「正常」的樣子（由 shader 的撞擊泡泡負責），停止移動。
                transform.localRotation = Quaternion.Euler(Mathf.Sin(time * 70f) * 4f, phase * 40f, Mathf.Cos(time * 63f) * 4f);
                return;
            }
            phase += dt * Speed;
            float k = (Mathf.Sin(phase * Mathf.PI) + 1f) * 0.5f;
            transform.position = Vector3.Lerp(A, B, k) + Vector3.up * Mathf.Sin(time * 1.7f) * 0.06f;
            transform.localRotation = Quaternion.Euler(0f, phase * 40f, 0f);
        }
    }

    /// <summary>只存在於異域的牆：被照成真實（提燈靠近或穩定能量打中）時可以穿過，真實的門洞就在後面。</summary>
    public sealed class LanternAnomalyBlocker : MonoBehaviour
    {
        public Collider Solid;
        public Vector3 Probe;
        /// <summary>其他檢查點（例如門洞的另一側）：任何一點是真實，牆就打開——走到一半不會被關在中間。</summary>
        public Vector3[] ExtraProbes;

        public bool Open => Solid != null && !Solid.enabled;

        public void Refresh()
        {
            if (Solid == null) return;
            bool real = LanternReveal.IsReal(Probe);
            if (!real && ExtraProbes != null) foreach (var p in ExtraProbes) if (LanternReveal.IsReal(p)) { real = true; break; }
            Solid.enabled = !real;
        }
    }

    /// <summary>地上的凹痕：把對的物件放在上面就「放對了」。</summary>
    public sealed class LanternPlacementSpot : MonoBehaviour
    {
        public LanternTetherable Expected;
        public float Tolerance = 0.3f;
        public bool Solved { get; private set; }
        public Light Glow;
        /// <summary>玩家正抓著對的物件時，這裡會微微發光（提示該放哪）。</summary>
        public bool Highlight;
        public string Hint = "";

        public void UpdateHighlight(float time)
        {
            if (Glow == null || Solved) return;
            Glow.enabled = Highlight;
            if (Highlight) Glow.intensity = 0.6f;   // 固定亮度，不一閃一閃
        }

        public bool Check()
        {
            if (Solved || Expected == null || Expected.Held) return false;
            var p = Expected.transform.position;
            var flat = new Vector2(p.x - transform.position.x, p.z - transform.position.z);
            bool upright = Vector3.Dot(Expected.transform.up, Vector3.up) > 0.85f;
            if (flat.magnitude < Tolerance && upright && Expected.Body.velocity.magnitude < 0.3f)
            {
                Solved = true;
                if (Glow != null) { Glow.enabled = true; Glow.intensity = 0.9f; }
                LanternReveal.AddAnchor(transform.position + Vector3.up * 0.6f, 1.3f);
                return true;
            }
            return false;
        }
    }

    /// <summary>不會召喚失序體的生活互動：開關抽屜、冰箱門、窗簾、電視、檯燈。E 切換。</summary>
    public sealed class LanternToggle : MonoBehaviour
    {
        public enum Kind { Slide, Rotate, Light }
        public Kind Type;
        public string Label = "東西";
        public string OpenVerb = "打開", CloseVerb = "關上";
        public Transform Moving;
        public Vector3 ClosedLocal, OpenLocal;
        public Quaternion ClosedRot = Quaternion.identity, OpenRot = Quaternion.identity;
        public Light[] Lights;
        public Renderer Screen;
        /// <summary>要有電才會亮（立燈）；Powered 由住宅每個影格更新。</summary>
        public bool RequiresPower;
        /// <summary>被推開一條縫的程度（推門拉鋸時使用，0～1 的開門比例）。</summary>
        public float Ajar;
        public bool Powered = true;
        /// <summary>一樓共用互動（2026-12-08）：事件 ID（開關時記 opened:／closed:）、裝在哪個容器裡（容器打開才碰得到）、手要伸到的高度。</summary>
        public string EventId;
        public LanternToggle Inside;
        public float ReachY = float.NegativeInfinity;
        public bool IsOpen { get; private set; }
        public int Toggles { get; private set; }
        private float k;

        /// <summary>
        /// 2026-12-08 第一輪試玩回饋：門往「離開玩家」的那一邊開（不然門會把玩家擠開）。
        /// 只有 Rotate、而且整扇門關著（沒有半開、不是推門拉鋸中）的時候才重新決定方向；SwingAngle 是開門的角度大小。
        /// </summary>
        public bool SwingAway;
        public float SwingAngle = 100f;

        /// <summary>從 who（玩家的位置）這一側打開／關上。</summary>
        public void ToggleFrom(Vector3 who)
        {
            if (SwingAway && Type == Kind.Rotate && !IsOpen && k <= 0.001f && Ajar <= 0.001f && Moving != null)
            {
                // 門板從鉸鍊往外伸的方向（關著時）：門板（這個物件，中心在門板中間）相對鉸鍊。
                // 不用碰撞盒的 bounds：剛關上的那一刻 bounds 可能還沒同步。
                var parentRot = Moving.parent != null ? Moving.parent.rotation : Quaternion.identity;
                var closedWorld = parentRot * ClosedRot;
                var leafNow = transform != Moving ? transform.position - Moving.position : Moving.rotation * Vector3.right;
                var L = closedWorld * Quaternion.Inverse(Moving.rotation) * leafNow; L.y = 0f;
                // 繞 y 轉正角度時，門板尖端往 P＝(L.z, 0, -L.x) 那邊走。玩家在 P 那側就轉負角度。
                var P = new Vector3(L.z, 0f, -L.x);
                float side = Vector3.Dot(who - Moving.position, P);
                OpenRot = ClosedRot * Quaternion.Euler(0f, side > 0f ? -SwingAngle : SwingAngle, 0f);
            }
            Toggle();
        }

        public void Toggle()
        {
            IsOpen = !IsOpen;
            Toggles++;
            if (Lights != null) foreach (var l in Lights) if (l != null) l.enabled = IsOpen && (!RequiresPower || Powered);
        }

        public void Step(float dt, float time)
        {
            k = Mathf.MoveTowards(k, IsOpen ? 1f : 0f, dt * 3.5f);
            if (RequiresPower && Lights != null) foreach (var l in Lights) if (l != null) l.enabled = IsOpen && Powered;
            float e = Mathf.Max(Mathf.SmoothStep(0f, 1f, k), Ajar);
            if (Moving != null)
            {
                if (Type == Kind.Slide) Moving.localPosition = Vector3.Lerp(ClosedLocal, OpenLocal, e);
                else if (Type == Kind.Rotate) Moving.localRotation = Quaternion.Slerp(ClosedRot, OpenRot, e);
            }
            if (Screen != null && IsOpen && Lights != null)
                foreach (var l in Lights) if (l != null) l.intensity = 0.5f + Mathf.PerlinNoise(time * 9f, 0.3f) * 0.6f;
        }

        public string Prompt => RequiresPower && !Powered ? "E 按" + Label + "的開關（沒有電）" : "E " + (IsOpen ? CloseVerb : OpenVerb) + Label;
    }

    /// <summary>
    /// 可以拿到眼前細看的東西（共用近看系統）：文件可翻頁、照片可翻面、物件可旋轉。
    /// 關閉近看時才算「看完」（線索會在這時完成，異域反撲在放下之後才開始）。
    /// </summary>
    public sealed class LanternInspectable : MonoBehaviour
    {
        public enum Kind { Pages, Image, Object }
        public Kind Type;
        public string Title = "";
        [TextArea] public string[] Pages = new string[0];
        public Texture Front, Back;
        public string BackText = "";
        public bool Seen { get; set; }
        public int Opened { get; set; }
        public LanternReadable Completes;
        /// <summary>藏起來的記憶碎片（可選）：第一次看完時計入。</summary>
        public bool Secret;
        /// <summary>一樓共用互動（2026-12-08）：事件 ID（看完時記 inspected:）、裝在哪個容器裡、手要伸到的高度。</summary>
        public string EventId;
        public LanternToggle Inside;
        public float ReachY = float.NegativeInfinity;
        public string Id => string.IsNullOrEmpty(EventId) ? name : EventId;
        /// <summary>
        /// 雙態（提燈能量 QA，2026-12-08）：每一頁「只在提燈光下才浮現」的記憶內容（可選；null＝沒有）。
        /// 紙上原本的字（Pages）不管有沒有光都看得到；熄燈時記憶內容淡出、換成 FadedText，燈亮回來從同一頁接著看，進度不丟。
        /// </summary>
        public string[] MemoryPages;
        public string FadedText = "（那幾行字淡得看不清了……）";
        /// <summary>在光下看過的記憶頁（位元）。熄燈不會清掉。</summary>
        public int MemorySeenMask { get; set; }
        public bool HasMemoryLayer => MemoryPages != null && MemoryPages.Length > 0;
    }

    /// <summary>
    /// 推門（對抗）：門的另一邊像有人抵著。使用者 2026-12-08 改版：
    /// 連續快按 E，每按一下門被推開一點；同時一直有一股力把門推回來，而且門越開推回來的力越大。
    /// 按得夠快才贏得過（開頭約每秒 3 下、最後約每秒 5～6 下）；按住不放沒有用，停下來門會慢慢被推回去。
    /// 推開之後就是一扇普通的門（LanternToggle）。
    /// （舊版「等指針到亮的那段再推」太難判斷，而且對準角度一偏就閃，所以拿掉了。）
    /// </summary>
    public sealed class LanternStruggle : MonoBehaviour
    {
        public string Label = "門";
        public LanternToggle Door;
        public Light GapLight;
        /// <summary>每按一下推開多少。</summary>
        public float PerPress = 0.075f;
        /// <summary>推回來的力（每秒）：基本值＋門越開越大。</summary>
        public float PushBackBase = 0.2f, PushBackOpen = 0.2f;
        public float Progress { get; private set; }
        public bool Done { get; private set; }
        /// <summary>最近有在推（0.6 秒內按過）。</summary>
        public bool Pushing => sincePress < 0.6f && !Done;
        public int Presses { get; private set; }
        private float sincePress = 9f;

        /// <summary>每個影格：pressed＝玩家對著它（或剛剛推過、還站在門前）這一格按下 E。回傳是否剛推開。</summary>
        public bool Step(float dt, bool holding, bool pressed)
        {
            sincePress += dt;
            if (GapLight != null)
            {
                // 門縫的光跟著門開的程度慢慢變亮（不閃、不呼吸）。
                GapLight.intensity = Mathf.Lerp(GapLight.intensity, Done ? 1.2f : 0.3f + Progress * 1.2f, 1f - Mathf.Exp(-6f * dt));
            }
            if (Done) return false;
            if (pressed) { Progress += PerPress; Presses++; sincePress = 0f; }
            if (Progress > 0f) Progress -= (PushBackBase + PushBackOpen * Progress) * dt;
            Progress = Mathf.Clamp01(Progress);
            if (Door != null) Door.Ajar = Progress * 0.25f;
            if (Progress >= 1f)
            {
                Done = true;
                if (Door != null) { Door.Ajar = 0f; if (!Door.IsOpen) Door.Toggle(); }
                return true;
            }
            return false;
        }

        public string Prompt => !Pushing ? "連續快按 E 推開" + Label : Progress > 0.75f ? "快開了——再快一點！" : "推……（按快一點，門那邊也在推）";
    }

    /// <summary>可以「使用」的東西（謎題用）：對準時顯示提示，按 E 執行。例如縫紉機、撿起一捲紅線。</summary>
    public sealed class LanternUsable : MonoBehaviour
    {
        public string Label = "東西";
        public System.Func<string> PromptFn;
        public System.Action OnUse;
        public int Uses { get; private set; }
        public string Prompt => PromptFn != null ? PromptFn() : "E 使用" + Label;
        public void Use() { Uses++; OnUse?.Invoke(); }
    }
}