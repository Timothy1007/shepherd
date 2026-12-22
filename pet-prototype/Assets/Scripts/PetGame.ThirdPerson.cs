using UnityEngine;

namespace PetProto
{
    // 工坊第三人稱試玩（使用者 2026-12-22）：Editor 裡按 F9 開關，預設關閉。
    // 關閉時完全走原本的鏡頭；出洞的側視、滾動和高原都交回原鏡頭和輸入。
    public sealed partial class PetGame
    {
        private const KeyCode ThirdPersonKey = KeyCode.F9;   // F1–F8 已經有別的用途
        private const float LookDegrees = 1.2f;              // Mouse X/Y 一單位轉幾度（原本 1.8，使用者覺得晃，調慢）
        private const float LookMax = 25f;                   // 一幀最多轉這麼多：剛鎖住游標時會有一下很大的位移
        private const float ZoomShare = 0.05f;
        private const float ThirdPersonFar = 28f, CellarEdge = 34f;   // 地窖放在 40 m 外：平視時不要看到另一個房間

        private const float TunnelTurnFar = 18f;
        private const float ThirdPersonSight = 6.5f;         // 點火前的可見範圍：平視時只看得到 2.4 m 會像站在虛空裡
        private PetThirdPersonCamera third;
        private WorkshopScreens screens;
        private float farWas;
        private Color skyWas;
        private bool thirdLooking, thirdInCellar, cursorWasVisible;
        private CursorLockMode cursorWas;
        private GUIStyle sThird;

        public bool ThirdPerson => third != null;
        internal PetThirdPersonCamera ThirdPersonView => third;
        /// <summary>方向鍵的「上」對應的水平朝向。</summary>
        private float ViewYaw => third != null ? third.Yaw : Rig.Yaw;
        /// <summary>鏡頭到它看著的點有多遠（隧道側視從這裡接過去）。</summary>
        private float ViewRange => third != null ? third.Arm : Rig.Distance;
        /// <summary>鏡頭的遠近只看人在哪個場所。</summary>
        private float PlaceArm()
        {
            var at = Player.transform.position;
            if (InCellar) return at.x > PetRuins.GapPos.x - 0.1f ? PetThirdPersonCamera.NookArm : PetThirdPersonCamera.CellarArm;
            return InKilnRoom(at) ? PetThirdPersonCamera.KilnArm : PetThirdPersonCamera.HallArm;
        }

        private void PlaceThirdPerson(float dt, bool atOnce)
        {
            var at = Player.transform.position;
            third.Place(Rig.Camera, at, PlaceArm(), dt);
            if (tunW <= 0f) screens.Refresh(Rig.Camera.transform.position, at + Vector3.up * (Trio.Height * 0.5f), dt, atOnce);
        }

        internal bool SetThirdPerson(bool on)
        {
            if (on == ThirdPerson) return true;
            if (on)
            {
                if (!IsRuins || Trio == null || Stage == RuinStage.Leaving || RollingOut || tunW > 0f) return false;
                third = new PetThirdPersonCamera();
                third.Begin(Player.transform.eulerAngles.y);
                thirdInCellar = InCellar;
                TunnelCamBase(PetThirdPersonCamera.Fov, PetThirdPersonCamera.Near);
                cursorWas = Cursor.lockState;
                cursorWasVisible = Cursor.visible;
                ThirdPersonCursor(true);
                farWas = Rig.Camera.farClipPlane;
                Rig.Camera.farClipPlane = ThirdPersonFar;
                skyWas = Rig.Camera.backgroundColor;
                Rig.Camera.backgroundColor = PetRuins.ThirdPersonSky(InCellar);
                PetRuins.ShowThirdPersonDress(true);
                screens ??= new WorkshopScreens(ruin.Root);
                PlaceThirdPerson(0f, true);
                return true;
            }
            third = null;
            screens?.ShowAll();
            PetRuins.ShowThirdPersonDress(false);
            if (Rig.Camera != null) Rig.Camera.backgroundColor = skyWas;
            thirdLooking = false;
            if (Application.isPlaying) { Cursor.lockState = cursorWas; Cursor.visible = cursorWasVisible; }
            TunnelCamBase(WorkshopFov, 1f);
            if (Rig.Camera != null) { Rig.Camera.fieldOfView = WorkshopFov; Rig.Camera.nearClipPlane = 1f; Rig.Camera.farClipPlane = farWas; }
            Rig.Snap();
            if (tunW <= 0f) Rig.Follow(0f);   // 滾出山洞時畫面還是側視，不要閃一下原鏡頭
            return true;
        }

        private void ThirdPersonCursor(bool looking)
        {
            thirdLooking = looking;
            if (!Application.isPlaying) return;
            Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !looking;
        }

        /// <summary>讀開關鍵和滑鼠（Update 呼叫）。</summary>
        private void ReadThirdPerson(ref PetInput input)
        {
            if (Application.isEditor && Input.GetKeyDown(ThirdPersonKey)) SetThirdPerson(!ThirdPerson);
            if (third == null) return;
            bool cutscene = tunW > 0f || RollingOut;
            if (thirdLooking && (cutscene || Input.GetKeyDown(KeyCode.Escape) || !Application.isFocused)) ThirdPersonCursor(false);
            else if (!thirdLooking && !cutscene && Input.GetMouseButtonDown(0)) ThirdPersonCursor(true);
            else if (thirdLooking)
                input.Look = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * LookDegrees, LookMax);
            // 游標鎖在畫面中間，點選畫面上的球沒有意義；換球用 Tab 或 1／2／3
            input.Primary = input.PrimaryHeld = false;
            input.SelectBall = Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) ? 1
                : Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2) ? 2
                : Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3) ? 3 : 0;
        }

        /// <summary>移動之前：轉鏡頭、決定方向鍵的「前」。滾輪由這裡用掉，原鏡頭的距離不會被改到。</summary>
        private void SteerThirdPerson(float dt, ref PetInput input)
        {
            if (third == null) return;
            if (RollingOut && tunW >= 1f) { SetThirdPerson(false); return; }
            bool cutscene = tunW > 0f || RollingOut;
            if (!cutscene) third.Look(input.Look, input.Zoom * ZoomShare);
            input.Zoom = 0f;
            input.Look = Vector2.zero;
        }

        /// <returns>false＝沒開，用原本的鏡頭。</returns>
        private bool FollowThirdPerson(float dt)
        {
            if (third == null) return false;
            bool movedRoom = thirdInCellar != InCellar;
            if (movedRoom)   // 上下地窖（畫面全黑時）：回到球的背後
            {
                thirdInCellar = InCellar;
                Rig.Camera.backgroundColor = PetRuins.ThirdPersonSky(InCellar);
                third.Begin(Player.transform.eulerAngles.y);
            }
            PlaceThirdPerson(dt, movedRoom);
            Rig.Camera.farClipPlane = tunW > 0f ? TunnelTurnFar : InCellar ? ThirdPersonFar : Mathf.Min(ThirdPersonFar, CellarEdge - Rig.Camera.transform.position.x);
            Rig.Camera.backgroundColor = Color.Lerp(PetRuins.ThirdPersonSky(InCellar), Color.black, tunW);   // 山洞的側視是全黑背景：慢慢接過去
            return true;
        }

        private void OnDisable()
        {
            if (third != null && Rig != null) SetThirdPerson(false);
        }

        private void DrawThirdPersonNote(float W)
        {
            if (third == null || RollingOut) return;
            if (sThird == null) sThird = new GUIStyle(sText) { fontSize = 13, alignment = TextAnchor.UpperRight };
            Shadow(new Rect(W - 512f, 10f, 500f, 22f),
                thirdLooking ? "第三人稱試玩　F9 關閉　Esc 放開滑鼠" : "第三人稱試玩　F9 關閉　點一下畫面繼續環視", new Color(1f, 1f, 1f, 0.6f), sThird);
        }
    }
}