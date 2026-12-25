using UnityEngine;

namespace PetProto.ToyFactory
{
    // 獨立尺度樣板。設計基準見 TOY_OPENING，單位均為公尺。
    public sealed class GiftShelfStudy : MonoBehaviour
    {
        public const float Width = 36, Depth = 30, RackHeight = 15, OpeningHeight = 7.5f;
        const int Bays = 9, Levels = 10, Variants = 24;
        const float Pitch = RackHeight / Levels, BayWidth = Width / Bays, RackZ = 14.1f;
        const float Arm = 3.9f, Angle = 4, WallFront = RackZ - .91f;
        static readonly Vector3 StartAt = new Vector3(0,.03f,-10.45f);
        readonly PetThirdPersonCamera view = new PetThirdPersonCamera();
        readonly FactoryFollow follow = new FactoryFollow();
        readonly FactoryBlocks blocks = new FactoryBlocks();
        readonly Material[] paints = new Material[4];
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
            BuildShelf();
            Panel("Floor", new Vector3(0,-.1f,0), new Vector3(Width,.2f,Depth), 1);
            Wall("Floor",new Vector3(0,-.1f,0),new Vector3(Width,.2f,Depth));
            Wall("Shelf",new Vector3(0,7.5f,WallFront+1),new Vector3(Width,15,2));
            Wall("Back",new Vector3(0,2,-Depth/2-.5f),new Vector3(Width,6,1));
            foreach (int side in new[]{-1,1})
                Wall("Side",new Vector3(side*(Width/2+.5f),2,0),new Vector3(1,6,Depth));
            Player = FactoryPlayer.Create(transform,StartAt,blocks);
            Player.HandLeft.gameObject.SetActive(false);
            Player.HandRight.gameObject.SetActive(false);
            PinkGhost.Attach(Player);
            Eye = new GameObject("Study camera").AddComponent<Camera>();
            Eye.transform.SetParent(transform,false);
            Eye.tag = "MainCamera";
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(.36f,.405f,.51f);
            Eye.farClipPlane = 85;
            ResetView();
            Physics.SyncTransforms();
            Place(.02f);
        }

        void BuildShelf()
        {
            Panel("Backboard",new Vector3(0,7.5f,14.94f),new Vector3(Width,15,.08f),2);
            Panel("Daylight",new Vector3(0,OpeningHeight+.65f,14.85f),new Vector3(1.45f,1.30f,.04f),3);
            for (int i=0;i<=Bays;i++)
                Part("Pier",new Vector3((i-Bays*.5f)*BayWidth,0,RackZ));
            for (int i=0;i<Bays;i++)
            {
                float x = (i-Bays/2)*BayWidth;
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
                        int variant=(i*11+j*7+i*(j%3)*6+j*j*2)%Variants;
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
            view.Begin(0);
            view.Look(new Vector2(0,PetThirdPersonCamera.StartPitch-Angle),0);
            follow.Reset(0);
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
            Vector2 look=follow.KeyLook(Keys(KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.UpArrow),dt);
            if(Input.GetMouseButton(1)) look+=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y"))*1.2f;
            follow.ReadKeys(move,look,view.Yaw,false,dt);
            view.Look(look,Input.mouseScrollDelta.y*.06f);
            var heading=Quaternion.Euler(0,Wide?0:follow.MoveYaw,0)*new Vector3(move.x,0,move.y);
            float speed=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)?FactoryPlayer.SprintSpeed:FactoryPlayer.RunSpeed;
            Player.Step(dt,Vector3.ClampMagnitude(heading,1),Input.GetKeyDown(KeyCode.Space),speed);
            if(Input.GetKeyDown(KeyCode.C)) follow.Recentre(Player.transform.eulerAngles.y);
            view.Look(follow.Turn(Player.Velocity,view.Yaw,view.Pitch,Angle,false,dt),0);
            Place(dt);
        }

        void Place(float dt)
        {
            var at=Player.transform.position;
            paints[1].SetVector("_PillowFoot",at);
            if(Wide)
            {
                Eye.transform.SetPositionAndRotation(new Vector3(0,1.22f,-14.97f),Quaternion.Euler(-7,0,0));
                Eye.fieldOfView=50;
                return;
            }
            view.Place(Eye,at,Arm,dt);
            // 在貨架前轉身時將鏡頭留在外面。
            Vector3 pos=Eye.transform.position;
            if (pos.z>WallFront-.1f)
            {
                Vector3 pivot=at+Vector3.up*.66f;
                Eye.transform.position=Vector3.Lerp(pivot,pos,Mathf.InverseLerp(pivot.z,pos.z,WallFront-.1f));
            }
        }

        void OnDestroy()
        {
            blocks.Release();
            foreach (Material m in paints) if(m) Destroy(m);
        }
    }
}
