using UnityEngine;

namespace PetProto.ToyFactory
{
    // 獨立尺度樣板。設計基準見 TOY_OPENING，單位均為公尺。
    public sealed class GiftShelfStudy : MonoBehaviour
    {
        public const float Width = 36, Depth = 30, RackHeight = 15, OpeningHeight = 7.5f;
        const int Bays = 9, Levels = 10, Variants = 24;
        const float Pitch = RackHeight / Levels, BayWidth = Width / Bays, RackZ = 14.1f;
        const float Arm = 3.9f, WallFront = RackZ - .91f;
        static readonly Vector3 StartAt = new Vector3(0,.03f,-10.45f);
        readonly ShelfOrbit view = new ShelfOrbit();
        bool captured;
        float height, riseSpeed, distance;
        const float PivotHeight = .73f, GroundClearance = .14f, ShelfClearance = .12f;
        const float JumpSmooth = .14f, PullBackSmooth = .15f;
        readonly FactoryFollow follow = new FactoryFollow();
        readonly FactoryBlocks blocks = new FactoryBlocks();
        readonly Material[] paints = new Material[3];
        public FactoryPlayer Player { get; private set; }
        public Camera Eye { get; private set; }
        public bool Wide { get; private set; }
        Transform kit;
        GameObject keepsake;

        void Awake()
        {
            Shader shader = Resources.Load<Shader>("Cozy/GiftPaper");
            for (int i=0; i<paints.Length; i++)
            {
                paints[i] = new Material(shader);
                paints[i].SetFloat("_Surface", i);
            }
            kit = Resources.Load<GameObject>("Cozy/GiftShelf").transform;
            Part("Hall", Vector3.zero);
            foreach (string module in new[] { "Aisles", "Outlook", "Hoist", "Dock", "DreamStudy" })
                Part(module, Vector3.zero);
            BuildShelf();
            Panel("Floor", new Vector3(0,-.1f,0), new Vector3(Width,.2f,Depth), 1);
            Wall("Floor",new Vector3(0,-.1f,0),new Vector3(Width,.2f,Depth));
            Wall("Shelf",new Vector3(0,7.5f,WallFront+1),new Vector3(Width,15,2));
            Wall("Back",new Vector3(0,2,-Depth/2+.23f),new Vector3(Width,6,1));
            foreach (int side in new[]{-1,1})
                Wall("Side",new Vector3(side*(Width/2-.23f),2,0),new Vector3(1,6,Depth));
            Player = FactoryPlayer.Create(transform,StartAt,blocks);
            Player.HandLeft.gameObject.SetActive(false);
            Player.HandRight.gameObject.SetActive(false);
            PinkGhost.Attach(Player);
            Eye = new GameObject("Study camera").AddComponent<Camera>();
            Eye.transform.SetParent(transform,false);
            Eye.tag = "MainCamera";
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(.115f,.106f,.205f);
            Eye.farClipPlane = 85;
            ResetView();
            Capture(true);
            Physics.SyncTransforms();
            Place(.02f);
        }

        void BuildShelf()
        {
            // 讓第六層開口有真實視差，其餘架位仍有背板。
            foreach (int side in new[] { -1, 1 })
                Panel("Backboard", new Vector3(side*9.36f,7.5f,14.94f), new Vector3(17.28f,15,.08f),2);
            Panel("Lower", new Vector3(0,3.75f,14.94f), new Vector3(1.44f,7.5f,.08f),2);
            Panel("Upper", new Vector3(0,11.9f,14.94f), new Vector3(1.44f,6.2f,.08f),2);
            for (int i=0;i<=Bays;i++)
                Part("Pier",new Vector3((i-Bays*.5f)*BayWidth,0,RackZ));
            for (int i=0;i<Bays;i++)
            {
                float x = (i-Bays/2)*BayWidth;
                Part("Label"+(i+1),new Vector3(x-1.76f,1.6f,RackZ));
                for (int j=0;j<=Levels;j++)
                {
                    Vector3 at = new Vector3(x,j*Pitch,RackZ);
                    Part("Shelf",at);
                    if (j==Levels) continue;
                    if (i==Bays/2 && j==Levels/2)
                    {
                        Part("Window",at);
                        Part("Badge",at);
                        keepsake = Part("Keepsake",at);
                        keepsake.SetActive(false);
                    }
                    else
                    {
                        // 每層打散，避免相鄰兩層重複同一組禮物。
                        int variant=(i*11+j*7+i*(j%3)*6+j*j*2+(j/3)*7)%Variants;
                        Part("Set"+variant.ToString("D2"),at);
                    }
                }
            }
        }

        GameObject Part(string id, Vector3 at)
        {
            Transform source=kit.Find(id);
            var obj=new GameObject(id,typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition=at;
            obj.transform.localRotation=Quaternion.Euler(0,180,0)*source.rotation;
            obj.transform.localScale=source.lossyScale;
            obj.GetComponent<MeshFilter>().sharedMesh=source.GetComponent<MeshFilter>().sharedMesh;
            obj.GetComponent<MeshRenderer>().sharedMaterial=paints[0];
            return obj;
        }

        void Panel(string label, Vector3 at, Vector3 size, int surface)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name=label;
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition=at;
            obj.transform.localScale=size;
            obj.GetComponent<Collider>().enabled=false;
            obj.GetComponent<Renderer>().sharedMaterial=paints[surface];
        }

        void Wall(string label,Vector3 at,Vector3 size)
        {
            var obj=new GameObject(label+" boundary");
            obj.transform.SetParent(transform,false);
            obj.transform.localPosition=at;
            obj.AddComponent<BoxCollider>().size=size;
        }

        void ResetView()
        {
            Wide=false;
            view.Reset();
            follow.Reset(0);
            height = Player.transform.position.y;
            riseSpeed = 0;
            distance = Arm;
        }

        void Capture(bool active)
        {
            captured = active;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && captured) Capture(false);
        }

        void OnDisable()
        {
            if (captured) Capture(false);
        }

        static Vector2 Keys(KeyCode left, KeyCode right, KeyCode down, KeyCode up) =>
            new Vector2((Input.GetKey(right)?1:0)-(Input.GetKey(left)?1:0),(Input.GetKey(up)?1:0)-(Input.GetKey(down)?1:0));

        void Update()
        {
            float dt=Mathf.Min(.05f,Time.deltaTime);
            if(Input.GetKeyDown(KeyCode.R))
            {
                Player.Teleport(StartAt,0);
                ResetView();
            }
            if(Input.GetKeyDown(KeyCode.V)) Wide=!Wide;
            if(Input.GetKeyDown(KeyCode.G)) keepsake.SetActive(!keepsake.activeSelf);
            var move=Keys(KeyCode.A,KeyCode.D,KeyCode.S,KeyCode.W);
            bool released = Input.GetKeyDown(KeyCode.Escape) || Input.GetKey(KeyCode.LeftAlt);
            if (released || Wide) Capture(false);
            else if (Input.GetMouseButtonDown(0) || Input.GetKeyUp(KeyCode.LeftAlt) ||
                     Input.GetKeyDown(KeyCode.V) || Input.GetKeyDown(KeyCode.R)) Capture(true);

            if (!Wide)
            {
                Vector2 look = follow.KeyLook(Keys(KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.UpArrow),dt);
                if (captured && Cursor.lockState == CursorLockMode.Locked && !Input.GetMouseButtonDown(0))
                    look += new Vector2(Input.GetAxisRaw("Mouse X") * 1.6f, Input.GetAxisRaw("Mouse Y") * 1.25f);
                if (Input.GetKeyDown(KeyCode.C)) view.Centre(Player.transform.eulerAngles.y);
                view.Step(look, Input.mouseScrollDelta.y, dt);
            }
            var heading=Quaternion.Euler(0,Wide?0:view.Yaw,0)*new Vector3(move.x,0,move.y);
            float speed=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?FactoryPlayer.SprintSpeed:FactoryPlayer.RunSpeed;
            Player.Step(dt,Vector3.ClampMagnitude(heading,1),Input.GetKeyDown(KeyCode.Space),speed);
        }

        void LateUpdate()
        {
            Place(Mathf.Min(.05f, Time.deltaTime));
        }

        void Place(float dt)
        {
            var at=Player.transform.position;
            paints[1].SetVector("_PillowFoot",at);
            if(Wide)
            {
                Eye.transform.SetPositionAndRotation(new Vector3(0,1.22f,-14.35f),Quaternion.Euler(-7,0,0));
                Eye.fieldOfView=50;
                return;
            }
            height = Mathf.SmoothDamp(height, at.y, ref riseSpeed, JumpSmooth, Mathf.Infinity, dt);
            Vector3 pivot = new Vector3(at.x, height + PivotHeight, at.z);
            Quaternion rotation = Quaternion.Euler(view.Pitch, view.Yaw, 0);
            Vector3 back = rotation * Vector3.back;
            // 牆面和立柱也會遮住粉寶。靠近時立即避開，離開再緩慢拉遠。
            float limit = ShelfOrbit.Clearance(pivot, back, WallFront - ShelfClearance, GroundClearance);
            const float frameDepth = .72f;
            if (!Mathf.Approximately(back.x, 0))
                limit = Mathf.Min(limit, (Width / 2 - frameDepth - Mathf.Sign(back.x)*pivot.x) / Mathf.Abs(back.x));
            if (back.z < 0) limit = Mathf.Min(limit, (Depth / 2 - frameDepth + pivot.z) / -back.z);
            limit = Mathf.Max(.1f, limit);
            float wanted = Mathf.Min(Arm * view.Zoom, limit);
            distance = Mathf.Min(limit, Mathf.Lerp(distance, wanted, 1 - Mathf.Exp(-dt / PullBackSmooth)));
            Eye.nearClipPlane = PetThirdPersonCamera.Near;
            Eye.fieldOfView = PetThirdPersonCamera.Fov;
            Eye.transform.SetPositionAndRotation(pivot + back * distance, rotation);
        }

        void OnDestroy()
        {
            blocks.Release();
            foreach (Material m in paints) if(m) Destroy(m);
        }
    }

    // 走路只移動支點，不改玩家選的觀看方向。
    public sealed class ShelfOrbit
    {
        const float StartPitch = 4, MinPitch = -42, MaxPitch = 70;
        const float CentreTime = .115f, ZoomStep = .075f;
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = StartPitch;
        public float Zoom { get; private set; } = 1;
        float target, speed;
        bool centring;

        public void Reset()
        {
            Yaw = speed = 0;
            Pitch = StartPitch;
            Zoom = 1;
            centring = false;
        }

        public void Centre(float facing)
        {
            centring = true;
            speed = 0;
            target = facing;
        }

        public void Step(Vector2 degrees, float scroll, float dt)
        {
            if (degrees.sqrMagnitude > .0001f) centring = false;
            if (centring)
            {
                Yaw = Mathf.SmoothDampAngle(Yaw, target, ref speed, CentreTime, Mathf.Infinity, dt);
                Pitch = Mathf.Lerp(Pitch, StartPitch, 1 - Mathf.Exp(-dt / CentreTime));
                centring = Mathf.Abs(Mathf.DeltaAngle(Yaw, target)) + Mathf.Abs(Pitch - StartPitch) > .1f;
            }
            Yaw = Mathf.Repeat(Yaw + degrees.x, 360);
            Pitch = Mathf.Clamp(Pitch - degrees.y, MinPitch, MaxPitch);
            Zoom = Mathf.Clamp(Zoom - scroll * ZoomStep, .65f, 1.4f);
        }

        public static float Clearance(Vector3 pivot, Vector3 back, float wall, float floor)
        {
            float limit = float.PositiveInfinity;
            if (back.z > 0) limit = (wall - pivot.z) / back.z;
            if (back.y < 0) limit = Mathf.Min(limit, (pivot.y - floor) / -back.y);
            return Mathf.Max(.01f, limit);
        }
    }
}
