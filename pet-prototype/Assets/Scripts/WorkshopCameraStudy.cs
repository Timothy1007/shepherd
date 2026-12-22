using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 工坊鏡頭試玩副本（Assets/Scenes/WorkshopCameraStudy.unity）的開關。只有這個場景掛了它，正式版完全不會走到。
    /// 做法：遊戲照原版算完鏡頭，畫面顯示前才把鏡頭視角收窄（朝向、滾輪縮放、特殊鏡頭都不動），下一幀開始前還原。
    /// 也負責同一個副本裡的兩個一次性提示（PetGame.WorkshopStudy.cs）。
    /// </summary>
    public sealed class WorkshopCameraStudy : MonoBehaviour
    {
        /// <summary>A 原版、B、C 的放大倍數。</summary>
        public static readonly float[] Zooms = { 1f, 1.4f, 1.7f };
        private static readonly string[] Names = { "A　原版", "B　放大 1.4 倍", "C　放大 1.7 倍" };
        public const KeyCode SwitchKey = KeyCode.V;   // 遊戲沒用到的鍵；不用 C，免得跟「鏡頭 C」搞混

        private const float SwitchSeconds = 0.35f;    // 按鍵切換時從一種滑到另一種
        private const float ReturnSeconds = 1.8f;     // 過場結束後慢慢推近，不要突然跳
        private const float PivotJump = 12f;          // 下地窖之類的瞬間移動：直接跟過去，不要從舊位置滑過來
        private const float FirstMarkerSeconds = 9f, MarkerSeconds = 4f, MarkerFade = 0.6f;

        public static WorkshopCameraStudy Active { get; private set; }

        public int Mode { get; private set; }
        /// <summary>現在真的套用在畫面上的倍數（特殊鏡頭時是 1）。</summary>
        public float AppliedZoom { get; private set; } = 1f;

        private PetGame game;
        private float zoom = 1f, returnWeight = 1f, markerLeft;
        private Vector3 pivot;
        private bool hasPivot, lensOn, stepped;
        private Camera lensCamera;
        private Vector3 lensPosition;
        private float lensFov, gameFov;
        private GUIStyle markerStyle;

        private void OnEnable() { Active = this; markerLeft = FirstMarkerSeconds; }

        private void OnDisable()
        {
            RestoreLens();
            if (Active == this) Active = null;
        }

        private void Start()
        {
            // PetGame.Boot 只認得正式場景的名字，副本自己從工坊開場
            if (FindObjectOfType<PetGame>() != null) return;
            var oldGround = GameObject.Find("Ground");
            if (oldGround != null) oldGround.SetActive(false);
            PetGame.CreateRuins(true);
        }

        private void Update()
        {
            markerLeft = Mathf.Max(0f, markerLeft - Time.deltaTime);
            if (Input.GetKeyDown(SwitchKey)) Select((Mode + 1) % Zooms.Length);
        }

        public void Select(int mode)
        {
            Mode = Mathf.Clamp(mode, 0, Zooms.Length - 1);
            markerLeft = MarkerSeconds;
        }

        /// <summary>PetGame.Step 的第一行：先把遊戲自己的視角還回去，隧道、木筏、大景才會讀到原本的數字。</summary>
        public void BeginStep(PetGame stepping)
        {
            game = stepping;
            stepped = true;
            RestoreLens();
        }

        private void LateUpdate()
        {
            if (game == null || !game.isActiveAndEnabled) { game = FindObjectOfType<PetGame>(); hasPivot = false; }
            if (game != null) Apply(game, Time.deltaTime);
        }

        /// <summary>遊戲這一幀算完之後呼叫（測試直接呼叫）。</summary>
        public void Apply(PetGame current, float dt)
        {
            var cam = current.Rig != null ? current.Rig.Camera : null;
            if (cam == null || current.Player == null) return;
            if (stepped) { current.StepStudyHints(dt); stepped = false; }

            zoom = Mathf.MoveTowards(zoom, Zooms[Mode], dt * (Zooms[Zooms.Length - 1] - 1f) / SwitchSeconds);
            returnWeight = current.StudyCutscene ? 0f : Mathf.MoveTowards(returnWeight, 1f, dt / ReturnSeconds);
            var want = current.Player.transform.position + Vector3.up * 0.5f;
            bool jumped = !hasPivot || (want - pivot).sqrMagnitude > PivotJump * PivotJump;
            // 跟原版鏡頭同樣的平滑速度：拆分、換球、一跳一跳時不會跟著抖
            pivot = jumped ? want : Vector3.Lerp(pivot, want, 1f - Mathf.Exp(-PetCameraRig.FollowSharpness * dt));
            hasPivot = true;

            bool alreadyMine = lensOn && lensCamera == cam && cam.fieldOfView == lensFov && cam.transform.position == lensPosition;
            if (alreadyMine) return;   // 遊戲這一幀沒有重擺鏡頭，再套一次會越推越近
            float weight = Mathf.Min(Mathf.SmoothStep(0f, 1f, returnWeight), current.StudyFreeView);
            AppliedZoom = Mathf.Lerp(1f, zoom, weight);
            if (AppliedZoom <= 1.0001f) { lensOn = false; return; }

            // 遊戲剛換場景時會自己重設視角；只有還是我上次設的值才沿用舊的原始視角
            if (!lensOn || lensCamera != cam || cam.fieldOfView != lensFov) gameFov = cam.fieldOfView;
            lensCamera = cam;
            lensPosition = LensPosition(cam.transform.position, cam.transform.rotation, pivot, AppliedZoom);
            lensFov = LensFov(gameFov, AppliedZoom);
            cam.transform.position = lensPosition;
            cam.fieldOfView = lensFov;
            lensPosition = cam.transform.position;
            lensFov = cam.fieldOfView;
            lensOn = true;
        }

        private void RestoreLens()
        {
            if (lensOn && lensCamera != null && lensCamera.fieldOfView == lensFov) lensCamera.fieldOfView = gameFov;
            lensOn = false;
        }

        public static float LensFov(float fov, float magnify) =>
            2f * Mathf.Atan(Mathf.Tan(fov * Mathf.Deg2Rad * 0.5f) / magnify) * Mathf.Rad2Deg;

        /// <summary>
        /// 平移鏡頭，讓主角留在原版畫面上的同一個位置。原版工坊鏡頭只跟主角三成，直接放大的話走到牆邊就會出畫面；
        /// 這樣主角永遠看得到，靠牆時畫面也仍然偏向房間中央（目標通常在那一邊）。
        /// </summary>
        public static Vector3 LensPosition(Vector3 position, Quaternion rotation, Vector3 keep, float magnify)
        {
            var local = Quaternion.Inverse(rotation) * (keep - position);
            return position + rotation * new Vector3(local.x, local.y, 0f) * (1f - 1f / magnify);
        }

        /// <summary>
        /// 操控中那一疊佔畫面高度的比例。每顆當成橢球投影（不含耳朵、帽子之類的突出物）。
        /// </summary>
        public static float StackScreenHeight(PetTrio trio, Camera cam)
        {
            if (trio == null || cam == null) return 0f;
            float top = float.MinValue, bottom = float.MaxValue;
            float slope = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f);
            var up = cam.transform.up;
            foreach (int ball in trio.Active.M)
            {
                var centre = trio.BallTransform(ball).position - cam.transform.position;
                float depth = Vector3.Dot(centre, cam.transform.forward);
                if (depth <= 0.01f) continue;
                float radius = PetTrio.Radius(ball), half = trio.BallHalf(ball);
                float reach = Mathf.Sqrt(radius * radius * (up.x * up.x + up.z * up.z) + half * half * up.y * up.y);
                float middle = Vector3.Dot(centre, up);
                top = Mathf.Max(top, (middle + reach) / (depth * slope));
                bottom = Mathf.Min(bottom, (middle - reach) / (depth * slope));
            }
            return top > bottom ? (top - bottom) * 0.5f : 0f;
        }

        private void OnGUI()
        {
            if (markerLeft <= 0f || game == null || game.Rig == null) return;
            if (markerStyle == null) markerStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontSize = 18 };
            float alpha = Mathf.Clamp01(markerLeft / MarkerFade);
            float share = StackScreenHeight(game.Trio, game.Rig.Camera) * 100f;
            string text = "鏡頭 " + Names[Mode] + "\n角色高度約佔畫面 " + share.ToString("0") + "%\n按 V 換下一個";
            var area = new Rect(Screen.width - 422f, 16f, 400f, 90f);
            GUI.color = new Color(0f, 0f, 0f, 0.8f * alpha);
            GUI.Label(new Rect(area.x + 1f, area.y + 1f, area.width, area.height), text, markerStyle);
            GUI.color = new Color(1f, 0.96f, 0.84f, alpha);
            GUI.Label(area, text, markerStyle);
            GUI.color = Color.white;
        }
    }
}
