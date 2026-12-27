using UnityEngine;

namespace PetProto.ToyFactory
{
    // 灰盒專用的鍵盤、暫用鏡頭和提示。GPT 整合時只要呼叫 Step，這個檔案的內容可以整個關掉。
    public sealed partial class SideTraversal
    {
        [SerializeField, Tooltip("關掉後不讀鍵盤、不開鏡頭、不畫提示，由外部場景呼叫 Step。")] private bool standalone = true;

        private const float ViewHeight = 6.25f, ViewRise = 2.04f;           // 跟 SideBySide 的取景一樣
        private const float DeadBand = 0.72f, EaseX = 0.19f, EaseY = 0.32f;
        private const float DesignHeight = 720f, KeySize = 30f;
        private Transform look;
        private SpriteRenderer pillow;
        private float viewX, viewY, speedX, speedY, toastLeft;
        private string toast = "";
        private GUIStyle keyStyle, wordStyle, toastStyle;

        public Camera Eye { get; private set; }

        private void BuildView()
        {
            Player.HandLeft.gameObject.SetActive(false);   // 舊的藍球不顯示，只留定位點
            Player.HandRight.gameObject.SetActive(false);
            BuildLadder();
            var art = Resources.Load<Texture2D>("Cozy/SidePillow");
            look = new GameObject("Pillow look").transform;
            look.SetParent(transform, false);
            pillow = look.gameObject.AddComponent<SpriteRenderer>();
            pillow.sprite = Sprite.Create(art, new Rect(0, 0, art.width, art.height), new Vector2(0.5f, 0.5f), art.width / 0.92f, 0, SpriteMeshType.FullRect);
            Player.Visual.gameObject.SetActive(false);
            foreach (float x in new[] { -1.32f, 1.32f })
                blocks.Slab(hoistLook, "Rope", new Vector3(x, 4.5f, 0.5f), new Vector3(0.06f, 9f, 0.06f), Quaternion.identity, BlockTone.Rail, false);
            // 出貨口後面亮亮的，第一眼就知道要去哪
            blocks.Slab(transform, "Exit glow", new Vector3(0f, ExitTop + 0.65f, Lane + 1.2f), new Vector3(1.44f, 1.3f, 0.05f), Quaternion.identity, BlockTone.Treasure, false);
            blocks.Slab(transform, "Backdrop", new Vector3(0f, 6f, Lane + 2f), new Vector3(20f, 14f, 0.1f), Quaternion.identity, BlockTone.Belt, false);
            if (!standalone) return;
            var sun = new GameObject("Light").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(35f, 20f, 0f);
            Eye = new GameObject("Trial camera").AddComponent<Camera>();
            Eye.transform.SetParent(transform, false);
            Eye.orthographic = true;
            Eye.orthographicSize = ViewHeight * 0.5f;
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(0.16f, 0.17f, 0.24f);
            Eye.gameObject.tag = "MainCamera";
        }

        private void BuildLadder()
        {
            foreach (float x in new[] { -0.65f, 0.65f })
                blocks.Slab(transform, "Ladder side", new Vector3(LadderX + x, 1.75f, Lane + 0.9f), new Vector3(0.12f, 3.5f, 0.1f), Quaternion.identity, BlockTone.Rail, false);
            for (int i = 0; i < 10; i++)
                blocks.Slab(transform, "Rung", new Vector3(LadderX, FirstRung + i * RungGap, Lane + 0.9f), new Vector3(1.3f, 0.09f, 0.1f), Quaternion.identity, BlockTone.Rail, false);
        }

        private void ReleaseView()
        {
            if (pillow == null || pillow.sprite == null) return;
            if (Application.isPlaying) Destroy(pillow.sprite); else DestroyImmediate(pillow.sprite);
        }

        private void ResetView()
        {
            viewX = Position.x;
            viewY = 0f;
            speedX = speedY = toastLeft = 0f;
            Frame(0f);
        }

        private void Update()
        {
            if (!standalone) return;
            if (Input.GetKeyDown(KeyCode.R)) Restart();
            float Axis(KeyCode less, KeyCode less2, KeyCode more, KeyCode more2) =>
                (Input.GetKey(more) || Input.GetKey(more2) ? 1f : 0f) - (Input.GetKey(less) || Input.GetKey(less2) ? 1f : 0f);
            var input = new SideInput(Axis(KeyCode.A, KeyCode.LeftArrow, KeyCode.D, KeyCode.RightArrow),
                Axis(KeyCode.S, KeyCode.DownArrow, KeyCode.W, KeyCode.UpArrow), Input.GetKeyDown(KeyCode.Space), Input.GetKeyDown(KeyCode.E));
            Play(input, Mathf.Min(0.05f, Time.deltaTime));
        }

        /// <summary>規則加上灰盒畫面走一步。</summary>
        public void Play(SideInput input, float dt)
        {
            bool before = Arrived;
            Step(input, dt);
            if (Arrived && !before) { toast = "到了！這裡就是出貨口。按 R 可以從頭再玩"; toastLeft = 6f; }
            toastLeft -= dt;
            Frame(dt);
        }

        private void Frame(float dt)
        {
            if (look == null) return;
            look.position = new Vector3(Position.x, Position.y + 0.401f, Lane - 1f);
            pillow.flipX = Facing < 0;
            if (Eye == null) return;
            float half = ViewHeight * 0.5f * Eye.aspect, limit = Mathf.Max(0f, 9.82f - half);
            float off = Position.x - viewX, want = Mathf.Clamp(viewX + off - Mathf.Clamp(off, -DeadBand, DeadBand), -limit, limit);
            if (dt > 0f)
            {
                viewX = Mathf.SmoothDamp(viewX, want, ref speedX, EaseX, 8f, dt);
                viewY = Mathf.SmoothDamp(viewY, CameraLevel, ref speedY, EaseY, 12f, dt);
            }
            else viewX = want;
            Eye.transform.position = new Vector3(viewX, viewY + ViewRise, Lane - 10f);
        }

        private void OnGUI()
        {
            if (standalone) DrawHud(Screen.width, Screen.height);
        }

        public void DrawHud(float width, float height)
        {
            float scale = height / DesignHeight, wide = width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            if (keyStyle == null)
            {
                keyStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
                keyStyle.normal.textColor = new Color(0.15f, 0.12f, 0.1f);
                wordStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
                wordStyle.normal.textColor = Color.white;
                toastStyle = new GUIStyle(wordStyle) { alignment = TextAnchor.MiddleCenter };
            }
            string verb = UseHint(out var at);
            if (verb != null && Eye != null)
            {
                var point = Eye.WorldToViewportPoint(at);
                float x = Mathf.Clamp(point.x * wide - KeySize, 10f, wide - 100f), y = Mathf.Clamp((1f - point.y) * DesignHeight, 10f, DesignHeight - 90f);
                Fill(new Rect(x - 6f, y - 6f, KeySize + 62f, KeySize + 12f), new Color(0.08f, 0.09f, 0.12f, 0.72f), 8f);
                Fill(new Rect(x, y, KeySize, KeySize), new Color(0.95f, 0.93f, 0.88f), 5f);
                GUI.Label(new Rect(x, y, KeySize, KeySize), "E", keyStyle);
                GUI.Label(new Rect(x + KeySize + 8f, y, 60f, KeySize), verb, wordStyle);
            }
            string keys = Pose == SidePose.Climb ? "W／S 上下爬　空白鍵 放手" : "A／D 走　空白鍵 跳　E 互動　R 重來";
            Fill(new Rect(10f, DesignHeight - 48f, 400f, 38f), new Color(0.08f, 0.09f, 0.12f, 0.72f), 8f);
            GUI.Label(new Rect(22f, DesignHeight - 48f, 380f, 38f), keys, wordStyle);
            if (toastLeft > 0f)
            {
                Fill(new Rect(wide * 0.5f - 260f, 60f, 520f, 48f), new Color(0.12f, 0.36f, 0.2f, 0.88f), 8f);
                GUI.Label(new Rect(wide * 0.5f - 260f, 60f, 520f, 48f), toast, toastStyle);
            }
            if (ReturnFade > 0f) Fill(new Rect(0f, 0f, wide, DesignHeight), new Color(0.05f, 0.05f, 0.09f, ReturnFade), 0f);
        }

        private static void Fill(Rect at, Color colour, float round) =>
            GUI.DrawTexture(at, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, colour, 0f, round);
    }
}