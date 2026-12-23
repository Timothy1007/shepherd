using UnityEngine;
using UnityEngine.Rendering;

namespace PetProto.ToyFactory
{
    public struct FactoryInput
    {
        public Vector2 Move, Look;
        public float Zoom;
        public bool Jump, Return;
    }

    /// <summary>這一圈走到哪裡。</summary>
    public enum FactoryLeg { ToVillage, ToYard, ToLine, ToTreasure, ToHome, Done }

    /// <summary>
    /// 舊玩偶王國灰盒的入口。掛在 Assets/Scenes/ToyFactoryGreybox.unity，按 Play 就會自己蓋好。
    /// 跟 PetPrototype、三顆陶土球完全分開，只借用固定距離的第三人稱鏡頭。
    /// </summary>
    public sealed partial class ToyFactoryGame : MonoBehaviour
    {
        // 戶外比工坊寬，拉遠一點才看得到路；盒子裡面維持工坊大廳的距離
        private const float OutdoorArm = 3.9f, HomeArm = 3.1f;
        private const float StartPitch = 9f;            // 比工坊平：一開場就看得到高處的寶物
        private const float LookDegrees = 1.2f, LookMax = 25f, ZoomShare = 0.05f;
        private const float PickupReach = 1.1f;
        private const float CarriedSize = 0.45f;         // 帶在身邊時縮小放旁邊，不擋鏡頭
        private const float LabelRange = 30f;
        private const float LongestFrame = 0.05f;       // 卡頓時不要一步跨太遠穿過薄板

        public FactoryWorld World { get; private set; }
        public FactoryPlayer Player { get; private set; }
        public FactorySightline Sightline { get; private set; }
        public PetThirdPersonCamera View { get; private set; }
        public Camera Eye { get; private set; }
        public FactoryLeg Leg { get; private set; }
        public bool HasTreasure { get; private set; }
        public bool HasSideTreasure { get; private set; }
        public float Clock { get; private set; }
        public int Returns { get; private set; }

        private Vector3 safeSpot;
        private float safeYaw;
        private bool looking;

        private void Awake() => Build();

        /// <summary>Awake 會呼叫；EditMode 測試沒有 Awake，自己呼叫。</summary>
        public void Build()
        {
            if (World != null) return;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.52f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.34f, 0.34f);
            World = new FactoryWorld(transform);
            Player = FactoryPlayer.Create(transform, FactoryWorld.Start, World.Blocks);
            Sightline = new FactorySightline(World.Blocks.Floors);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(52f, 35f, 0f);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.1f;
            sun.shadows = LightShadows.Soft;

            Eye = new GameObject("Factory camera") { tag = "MainCamera" }.AddComponent<Camera>();
            Eye.transform.SetParent(transform, false);
            Eye.gameObject.AddComponent<AudioListener>();
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(0.78f, 0.84f, 0.88f);
            Eye.farClipPlane = 120f;
            View = new PetThirdPersonCamera();
            FaceCamera(0f);
            Physics.SyncTransforms();
            Keep(FactoryWorld.Start, 0f);
            Aim(0f);
        }

        private void FaceCamera(float yaw)
        {
            View.Begin(yaw);
            View.Look(new Vector2(0f, PetThirdPersonCamera.StartPitch - StartPitch), 0f);
        }

        private void Update()
        {
            Step(Mathf.Min(Time.deltaTime, LongestFrame), ReadInput());
        }

        private FactoryInput ReadInput()
        {
            var input = new FactoryInput
            {
                Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
                Zoom = Input.mouseScrollDelta.y,
                Jump = Input.GetKeyDown(KeyCode.Space),
                Return = Input.GetKeyDown(KeyCode.R),
            };
            if (looking && (Input.GetKeyDown(KeyCode.Escape) || !Application.isFocused)) HoldCursor(false);
            else if (!looking && Input.GetMouseButtonDown(0)) HoldCursor(true);
            else if (looking)
                input.Look = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * LookDegrees, LookMax);
            return input;
        }

        private void HoldCursor(bool hold)
        {
            looking = hold;
            Cursor.lockState = hold ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !hold;
        }

        public void Step(float dt, FactoryInput input)
        {
            if (Leg != FactoryLeg.Done) Clock += dt;
            View.Look(input.Look, input.Zoom * ZoomShare);
            var heading = Quaternion.Euler(0f, View.Yaw, 0f) * new Vector3(input.Move.x, 0f, input.Move.y);
            Player.Step(dt, Vector3.ClampMagnitude(heading, 1f), input.Jump);
            if (input.Return || Player.transform.position.y < FactoryWorld.FallLevel) GoBack();
            Progress();
            CarryPrizes(dt);
            Aim(dt);
        }

        /// <summary>回到上一個記住的位置。</summary>
        private void GoBack()
        {
            Returns++;
            Player.Teleport(safeSpot, safeYaw);
            FaceCamera(safeYaw);
        }

        private void Keep(Vector3 at, float yaw)
        {
            safeSpot = at + Vector3.up * 0.05f;
            safeYaw = yaw;
        }

        private void Progress()
        {
            var at = Player.transform.position;
            if (!HasTreasure && Reached(at, FactoryWorld.TreasureAt, PickupReach))
            {
                HasTreasure = true;
                World.Treasure.localScale = Vector3.one * CarriedSize;
                Leg = FactoryLeg.ToHome;   // 不管前面怎麼走，拿到就是要回家
                Keep(FactoryWorld.TreasureAt + Vector3.left * 1.2f, 180f);
            }
            if (!HasSideTreasure && Reached(at, FactoryWorld.SideTreasureAt, PickupReach))
            {
                HasSideTreasure = true;
                World.SideTreasure.localScale = Vector3.one * CarriedSize;
            }

            switch (Leg)
            {
                case FactoryLeg.ToVillage when Reached(at, FactoryWorld.Plaza, 5f):
                    Advance(FactoryWorld.Plaza + Vector3.up * 0.05f, 90f);
                    break;
                case FactoryLeg.ToYard when at.x > 36f && at.y < FactoryWorld.YardLevel + 1f:
                    Advance(new Vector3(38f, FactoryWorld.YardLevel, 20f), 90f);
                    break;
                case FactoryLeg.ToLine when Reached(at, FactoryWorld.LineTop, 2.5f):
                    Advance(new Vector3(22f, FactoryWorld.LineLevel, 36f), 180f);
                    break;
                case FactoryLeg.ToHome when FactoryWorld.InHome(at):
                    Leg = FactoryLeg.Done;
                    Keep(FactoryWorld.Start, 0f);
                    break;
            }
        }

        private void Advance(Vector3 safe, float yaw)
        {
            Leg++;
            Keep(safe, yaw);
        }

        // 高度也要對：站在寶物正下方的廣場上不能算拿到
        private static bool Reached(Vector3 at, Vector3 goal, float reach)
        {
            var away = at - goal;
            return Mathf.Abs(away.y) < 1.4f && new Vector2(away.x, away.z).sqrMagnitude < reach * reach;
        }

        private void CarryPrizes(float dt)
        {
            const float turn = 60f;
            World.Treasure.Rotate(Vector3.up, turn * dt, Space.World);
            World.SideTreasure.Rotate(Vector3.up, turn * dt, Space.World);
            var back = Player.transform;
            if (Leg == FactoryLeg.Done)
            {
                World.Treasure.localScale = Vector3.one;
                World.Treasure.position = FactoryWorld.HomeSpot + Vector3.up * 1.05f;
                if (HasSideTreasure) World.SideTreasure.position = FactoryWorld.HomeSpot + new Vector3(-0.8f, 0.45f, 0.3f);
                return;
            }
            float ease = 1f - Mathf.Exp(-8f * dt);
            if (HasTreasure) World.Treasure.position = Vector3.Lerp(World.Treasure.position, back.position + back.right * 0.6f + Vector3.up * 0.95f, ease);
            if (HasSideTreasure) World.SideTreasure.position = Vector3.Lerp(World.SideTreasure.position, back.position - back.right * 0.55f + Vector3.up * 0.95f, ease);
        }

        private void Aim(float dt)
        {
            var at = Player.transform.position;
            float above = at.y - Player.GroundLevel;
            if (!Player.Grounded && above > 0f && above < FactoryPlayer.JumpHeight + 0.1f) at.y = Player.GroundLevel;
            View.Place(Eye, at, FactoryWorld.InHome(at) ? HomeArm : OutdoorArm, dt);
            Sightline.Refresh(Eye.transform.position, Player.transform.position + Vector3.up * FactoryPlayer.Height * 0.6f, dt);
            foreach (var words in World.Labels)
            {
                words.transform.rotation = Eye.transform.rotation;
                words.gameObject.SetActive((words.transform.position - at).sqrMagnitude < LabelRange * LabelRange);
            }
        }

        private void OnDisable()
        {
            if (looking) HoldCursor(false);
        }

        private void OnDestroy()
        {
            Sightline?.Release();
            World?.Blocks.Release();
        }
    }
}
