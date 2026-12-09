using UnityEngine;

namespace Shepherd.Exploration.Lantern
{
    /// <summary>
    /// 地下室：艾琳的秘密研究室（使用者 2026-12-09；docs/level/CASE01_ROOM_CONTENT_PLAN_2026-12-09.md §3.1）。
    ///   1. 廚房地板的活板門卡得很緊：成年才掀得開 → 走下樓梯。之後誰都可以再蓋回去／掀開（蓋著時是平的地板，不擋走道）。
    ///   2. 南區中段的地板塌成一道坑；坑上的橋只存在於黑暗中（提燈照到就不見）：要主動關燈才走得過去。
    ///      粉筆箭頭也只在暗處看得到。掉進坑裡＝爬回坑邊、失序上升一點。
    ///   3. 對面是艾琳的研究桌：地圖、筆記、合照；檯燈打開＝一圈暖光（回溯點）。
    ///   4. 看完地圖之後，第一次出現失序體：暗處朝玩家飄過來；被提燈照到會退開、照久了散掉；碰到＝失序上升。
    ///      回去的路要過那座「只有暗處才有」的橋——要選擇什麼時候開燈逼退它、什麼時候關燈過橋。
    /// </summary>
    public sealed partial class LanternPrototypeQA
    {
        public const float HatchLidSeconds = 0.8f;
        public const float BlankSpeed = 1.05f, BlankDarkSpeed = 1.35f, BlankRetreatSpeed = 0.9f;
        public const float BlankLitToDisperse = 0.8f, BlankReform = 7f, BlankTouch = 0.75f, BlankTouchDisorder = 25f;
        public const float BasementFallDisorder = 8f;
        /// <summary>提燈開著時，離燈多近的橋會被照到（整片被照亮）：比走一步遠，所以開著燈踩不上去。</summary>
        public const float BridgeLightReach = 2.4f;
        /// <summary>提燈開著時，失序體離燈多近就算被照到（另外再加上光圈本身）。</summary>
        public const float BlankLightReach = 2.2f;

        /// <summary>提燈開著（手上或放著都算），而且光的中心離這一點夠近。</summary>
        private bool LanternNear(Vector3 p, float reach) => Rig != null && Rig.On && Rig.CurrentRadius > 0.2f && Vector3.Distance(Rig.RevealCenter, p) < reach;
        public const string BasementMapEvent = "inspected:basement.map";
        public const string BlankAppearsLine = "……樓梯那邊，有什麼東西在動。";

        public LanternGraybox.BasementProps Basement => World != null && World.Home != null ? World.Home.Basement : null;
        public int HatchState => Basement != null ? Basement.HatchState : -1;
        public bool BlankActive => Basement != null && Basement.Blank != null && Basement.Blank.gameObject.activeSelf && blankState == 1;
        public int BlankTouches { get; private set; }
        public int BasementFalls { get; private set; }

        private int blankState;          // 0＝沒出現、1＝在飄、2＝散掉了（等著重新聚起來）
        private float blankTimer, blankLit, blankTime;
        private Vector3 basementSafe;
        private bool basementSafeSet, blankAnnounced, trenchHinted;
        private float trenchLookTime;
        private LanternGraybox.BasementProps boundBasement;

        public bool InBasement(Vector3 feet)
        {
            var b = Basement;
            if (b == null) return false;
            var r = b.Room; r.Expand(new Vector3(0.2f, 0.6f, 0.2f));
            return r.Contains(feet + Vector3.up * 0.3f);
        }

        /// <summary>直接加失序（失序體碰到、掉進坑）。</summary>
        public void AddDisorder(float amount)
        {
            if (!ErasureActive || Returning) return;
            Disorder = Mathf.Min(100f, Disorder + amount);
            if (Disorder >= 100f) { whiteT = 0f; teleported = false; }
        }

        private void BindBasement(LanternGraybox.BasementProps b)
        {
            if (b.Hatch.OnUse != null) return;
            b.Hatch.PromptFn = () =>
            {
                if (b.HatchAnim < 1f) return "";
                if (b.HatchState == 2) return OnKitchenFloor() ? "E 把木板蓋回去" : "";
                if (b.HatchState == 0 && Age != MemoryAge.Adult) return LanternGraybox.BasementHatchHeavy;
                return "E 掀開地上的木板";
            };
            b.Hatch.OnUse = () =>
            {
                if (b.HatchAnim < 1f) return;
                if (b.HatchState == 2)
                {
                    // 蓋回去（洞口開著會擋到流理台前的走道）。只能站在廚房地板上蓋，不會把自己關在下面。
                    if (!OnKitchenFloor()) return;
                    b.HatchOpening = false;
                    b.HatchAnim = 0f;
                    Audio?.Play(LanternAudio.Drop, 0.5f);
                    return;
                }
                if (b.HatchState == 0 && Age != MemoryAge.Adult) { Flow.ShowToast(LanternGraybox.BasementHatchHeavy, 2.5f); return; }
                b.HatchOpening = true;
                b.HatchAnim = 0f;
                Audio?.Play(LanternAudio.Grab, 0.5f);
            };
            b.DeskLamp.PromptFn = () => b.DeskLampOn ? "" : "E 打開檯燈";
            b.DeskLamp.OnUse = () =>
            {
                if (b.DeskLampOn) return;
                b.DeskLampOn = true;
                b.DeskLight.enabled = true;
                Audio?.Play(LanternAudio.Toggle, 0.6f);
                var spot = new Vector3(132.0f, b.FloorY, b.Research.min.z + 1.35f);
                Checkpoints.Add(new Checkpoint { Label = "艾琳的檯燈", Pos = spot, Yaw = 180f, Visual = null });
                World.Events.Mark("lit:basement.deskLamp");
                Flow.ShowToast("（檯燈還會亮。這一圈暖光裡，心比較靜得下來）", 3f);
            };
            foreach (var piece in b.Bridge)
            {
                var p = piece;
                p.NearLight = col => LanternNear(col.ClosestPoint(Rig.RevealCenter), BridgeLightReach);
                p.StoodOn = () =>
                {
                    if (Player == null || p.Solid == null) return false;
                    var f = Player.transform.position;
                    var sb = p.Solid.bounds;
                    return f.x > sb.min.x - 0.2f && f.x < sb.max.x + 0.2f && f.z > sb.min.z - 0.05f && f.z < sb.max.z + 0.05f && Mathf.Abs(f.y - b.FloorY) < 0.4f;
                };
            }
        }

        private void StepBasement(float dt)
        {
            var b = Basement;
            if (b == null || b.Hatch == null) return;
            if (b != boundBasement)
            {
                // 房子重建（重新開始）：地下室的狀態全部重來。
                boundBasement = b;
                blankState = 0; blankTimer = 0f; blankLit = 0f; basementSafeSet = false; blankAnnounced = false; trenchHinted = false; trenchLookTime = 0f;
            }
            BindBasement(b);
            StepHatch(b, dt);
            foreach (var piece in b.Bridge) piece.Step(dt);
            if (Player == null) return;
            var feet = Player.transform.position;
            bool inside = InBasement(feet);
            if (inside)
            {
                // 掉進坑裡：爬回最後站穩的坑邊，失序上升一點。
                if (feet.y < b.FloorY - 0.9f)
                {
                    BasementFalls++;
                    var back = basementSafeSet ? basementSafe : b.NorthLedge;
                    var face = (back.z > b.Trench.center.z ? -1f : 1f);
                    Player.Teleport(back + Vector3.up * 0.05f, face > 0f ? 0f : 180f, 0f);
                    Rig.Snap();
                    AddDisorder(BasementFallDisorder);
                    Flow.ShowToast("（腳下一空——摔進了坑裡。爬上來的時候，好像有什麼被抹淡了）", 3f);
                }
                else if (Player.Grounded && Mathf.Abs(feet.y - b.FloorY) < 0.15f && !b.Trench.Contains(new Vector3(feet.x, b.FloorY - 0.5f, feet.z)))
                {
                    // 記住最後站穩的坑邊（北邊或南邊）。
                    basementSafe = feet.z > b.Trench.center.z ? b.NorthLedge : b.SouthLedge;
                    basementSafe.x = Mathf.Clamp(feet.x, b.Trench.min.x + 0.5f, b.Trench.max.x - 0.5f);
                    basementSafeSet = true;
                }
                // 第一次在坑邊開著燈看了一陣子：提示燈關掉看看。
                if (!trenchHinted && Rig.On && feet.z > b.Trench.max.z && feet.z < b.Trench.max.z + 1.2f && Mathf.Abs(feet.y - b.FloorY) < 0.3f)
                {
                    trenchLookTime += dt;
                    if (trenchLookTime > 2.5f) { trenchHinted = true; Subtitles.Say("牧羊人", "地板塌了……可是剛才燈還沒照到的時候，那裡好像有東西。"); }
                }
            }
            StepBlank(b, dt, feet, inside);
        }

        private bool OnKitchenFloor() => Player != null && Player.transform.position.y > -0.25f;

        private void StepHatch(LanternGraybox.BasementProps b, float dt)
        {
            if (b.HatchAnim >= 1f) return;
            b.HatchAnim = Mathf.Min(1f, b.HatchAnim + dt / HatchLidSeconds);
            float k = Mathf.SmoothStep(0f, 1f, b.HatchAnim);
            b.HatchLid.localRotation = b.HatchOpening ? Quaternion.Slerp(b.LidClosed, b.LidOpen, k) : Quaternion.Slerp(b.LidOpen, b.LidClosed, k);
            Physics.SyncTransforms();
            if (b.HatchAnim < 1f) return;
            Audio?.Play(LanternAudio.Impact, 0.5f);
            if (b.HatchOpening)
            {
                bool first = b.HatchState == 0;
                b.HatchState = 2;
                b.HatchLight.enabled = true;
                if (first)
                {
                    World.Events.Mark("opened:kitchen.basementHatch");
                    Flow.ShowToast("（木板底下是往下的樓梯。下面很暗）", 3f);
                }
            }
            else
            {
                b.HatchState = 1;
                b.HatchLight.enabled = false;
            }
        }

        private void StepBlank(LanternGraybox.BasementProps b, float dt, Vector3 feet, bool inside)
        {
            var blank = b.Blank;
            if (blank == null) return;
            blankTime += dt;
            if (blankState == 0)
            {
                if (!World.Events.Has(BasementMapEvent) || Inspecting != null) return;
                // 看完地圖：第一次出現（在拱門那一側，回去的路上）。
                blankState = 1;
                blank.transform.position = b.BlankSpawns[0];
                blank.Visible = 0f;
                blank.gameObject.SetActive(true);
                if (!blankAnnounced) { blankAnnounced = true; Subtitles.Say("牧羊人", BlankAppearsLine); Audio?.Play(LanternAudio.EnemyWarn, 0.5f); }
            }
            if (!inside)
            {
                // 玩家離開地下室：它不會跟上來。
                blank.Visible = Mathf.MoveTowards(blank.Visible, 0f, dt * 2f);
                blank.Animate(blankTime);
                return;
            }
            if (blankState == 2)
            {
                blankTimer -= dt;
                blank.Visible = Mathf.MoveTowards(blank.Visible, 0f, dt * 3f);
                blank.Animate(blankTime);
                if (blankTimer > 0f) return;
                // 在離玩家最遠的地方重新聚起來。
                var far = b.BlankSpawns[0];
                foreach (var s in b.BlankSpawns) if ((s - feet).sqrMagnitude > (far - feet).sqrMagnitude) far = s;
                blank.transform.position = far;
                blankState = 1;
                blankLit = 0f;
            }
            var pos = blank.transform.position;
            var target = feet + Vector3.up * 1.1f;
            var to = target - pos;
            bool lit = Rig.On && (LanternReveal.IsReal(pos) || LanternNear(pos, BlankLightReach));
            blank.Visible = Mathf.MoveTowards(blank.Visible, lit ? 0.55f : 1f, dt * 1.5f);
            if (lit)
            {
                blankLit += dt;
                var away = -to; away.y = 0f;
                if (away.sqrMagnitude < 1e-4f) away = Vector3.forward;
                pos += away.normalized * BlankRetreatSpeed * dt;
                if (blankLit >= BlankLitToDisperse) Disperse(BlankReform);
            }
            else
            {
                blankLit = Mathf.Max(0f, blankLit - dt * 0.25f);
                float speed = Rig.On ? BlankSpeed : BlankDarkSpeed;
                if (to.magnitude > 0.05f) pos += to.normalized * Mathf.Min(to.magnitude, speed * dt);
            }
            // 只在地下室裡飄（可以飄過坑）。
            var r = b.Room;
            pos.x = Mathf.Clamp(pos.x, r.min.x + 0.3f, r.max.x - 0.3f);
            pos.z = Mathf.Clamp(pos.z, r.min.z + 0.3f, r.max.z - 0.3f);
            pos.y = Mathf.Clamp(pos.y, b.FloorY + 0.6f, b.FloorY + 1.9f);
            blank.transform.position = pos;
            blank.Animate(blankTime);
            if (blankState == 1)
            {
                var flat = feet - pos; flat.y = 0f;
                if (flat.magnitude < BlankTouch && Mathf.Abs(feet.y + 1f - pos.y) < 1.6f)
                {
                    BlankTouches++;
                    AddDisorder(BlankTouchDisorder);
                    Audio?.Play(LanternAudio.Hurt, 0.6f);
                    Flow.ShowToast("（冷冷的、白白的東西穿過身體——好像有什麼被抹掉了一塊）", 3f);
                    Disperse(BlankReform - 1f);
                }
            }
        }

        private void Disperse(float reform)
        {
            blankState = 2;
            blankTimer = reform;
            blankLit = 0f;
        }

        /// <summary>測試、除錯用：直接把活板門打開（米袋搬開、木板掀開）。</summary>
        public void DebugOpenHatch()
        {
            var b = Basement;
            if (b == null) return;
            BindBasement(b);
            if (b.HatchState == 2) return;
            b.HatchOpening = true;
            b.HatchAnim = 0f;
            for (int i = 0; i < 200 && b.HatchAnim < 1f; i++) StepHatch(b, 1f / 30f);
        }

        /// <summary>測試用：失序體目前的位置（沒出現＝null）。</summary>
        public Vector3? BlankPosition => Basement != null && Basement.Blank != null && Basement.Blank.gameObject.activeSelf ? Basement.Blank.transform.position : (Vector3?)null;
        public int BlankState => blankState;
    }
}
