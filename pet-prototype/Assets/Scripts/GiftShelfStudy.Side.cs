using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class SideTraversal
    {
        // Configure before Awake so the standalone keyboard and camera never start.
        internal static SideTraversal Embed(Transform parent)
        {
            var root = new GameObject("Traversal rules");
            root.SetActive(false);
            root.transform.SetParent(parent,false);
            var route = root.AddComponent<SideTraversal>();
            route.standalone = false;
            root.SetActive(true);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.enabled = false;
            return route;
        }

        internal void Overlay(Camera camera)
        {
            Eye = camera;
            DrawHud(Screen.width,Screen.height);
            Eye = null;
        }
    }

    public sealed partial class GiftShelfStudy
    {
        [SerializeField] bool sideStudy;
        const float Lane = 5.4f, SideHeight = 6.25f, CameraRise = 2.04f;
        const float SideSpeed = SideTraversal.WalkSpeed, Ease = .085f, LookAhead = .38f;
        const float FirstX = -4.35f;
        float trackingX, trackingSpeed, previousX, preview, level, levelSpeed;
        public SideTraversal Route { get; private set; }
        Transform carriage;

        void OnGUI()
        {
            if (!Route) return;
            var matrix = GUI.matrix;
            Route.Overlay(Eye);
            GUI.matrix = matrix;
        }
        int facing;
        bool flat = true, useModel;
        SpriteRenderer character;

        SpriteRenderer Illustration(string resource, float width, int order)
        {
            Texture2D art = Resources.Load<Texture2D>("Cozy/" + resource);
            var layer = new GameObject(resource).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform,false);
            layer.sprite = Sprite.Create(art,new Rect(0,0,art.width,art.height),Vector2.one*.5f,
                                        art.width/width,0,SpriteMeshType.FullRect);
            layer.sortingOrder = order;
            return layer;
        }

        void ReleaseIllustrations()
        {
            ReleaseLayers();
            if (character) Destroy(character.sprite);
        }

        void BeginSide()
        {
            foreach (var m in paints) m.SetFloat("_Side",1);
            character = Illustration("SidePillow",.92f,1);
            BuildLayers();
            carriage = transform.Find("HoistCompact");
            Panel("Window step",new Vector3(0,7.409f,12.24f),new Vector3(1.44f,.18f,1.76f),2);
            Eye.nearClipPlane = .06f;
            Physics.SyncTransforms();
            ResetSide();
            FrameSide(0);
        }

        void ResetSide()
        {
            Route.Restart();
            level = levelSpeed = landed = stride = 0;
            inAir = false;
            trackingX = previousX = FirstX;
            preview = 0;
            trackingSpeed = 0;
            facing = 1;
            companionSide = 1;
            snapCompanion = true;
        }

        void StepSide(float dt)
        {
            if (Input.GetKeyDown(KeyCode.R)) { Wide = false; ResetSide(); }

            if (Input.GetKeyDown(KeyCode.Tab)) flat = !flat;
            if (Input.GetKeyDown(KeyCode.V)) Wide = !Wide;
            if (!flat && Input.GetKeyDown(KeyCode.M)) useModel = !useModel;
            float x = Mathf.Clamp(Keys(KeyCode.A,KeyCode.D,KeyCode.S,KeyCode.W).x +
                        Keys(KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.UpArrow).x,-1,1);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            Route.Play(new SideInput(x,y,Input.GetKeyDown(KeyCode.Space),Input.GetKeyDown(KeyCode.E)),dt);

        }

        void FrameSide(float dt)
        {
            facing = Route.Facing;
            Player.transform.rotation = Quaternion.Euler(0,142*facing,0);
            var pos = Player.transform.position;
            Vector2 offset = Route.Hoist.At - SideHoist.Bottom;
            if (carriage) carriage.localPosition = new Vector3(offset.x,offset.y,offset.y*.5f);
            lift.localPosition = offset;
            level = Mathf.SmoothDamp(level,Mathf.Clamp(Route.CameraLevel,0,7.5f),ref levelSpeed,.24f,10,dt);
            // The side rules use one collision lane. In perspective the rungs, deck and window recede.
            float depth = Mathf.Lerp(Lane,9.64f,level/3.3f);
            depth = Mathf.Lerp(depth,12.15f,Mathf.InverseLerp(3.3f,7.18f,level));
            // Pass in front of the work lamp on the maintenance deck, including the trailing companion.
            float deckBlend = Mathf.InverseLerp(1.6f,3.3f,level)*(1-Mathf.InverseLerp(3.3f,4.6f,level));
            float lampBlend = 1-Mathf.SmoothStep(0,1,Mathf.Abs(pos.x+5.62f)/2.1f);
            depth -= deckBlend*lampBlend*1.18f;
            pos.z = depth;
            Player.Visual.position = pos;
            paints[1].SetVector("_PillowFoot",pos);
            bool drawModel = !flat && useModel;
            if (Player.Visual.gameObject.activeSelf != drawModel) Player.Visual.gameObject.SetActive(drawModel);
            character.enabled = !drawModel;
            character.flipX = facing<0;
            character.transform.position = new Vector3(pos.x,pos.y,flat ? -12 : depth);
            character.transform.rotation = Quaternion.Euler(flat ? 0 : 8,0,0);

            Eye.farClipPlane = flat ? 12 : 85;
            float heightSpan = Mathf.Min(SideHeight,17.2f/Eye.aspect);
            // Follow actual displacement, including the moving lift. Ease only the look direction and the last part of travel.
            float motion = pos.x - previousX;
            previousX = pos.x;
            float lead = dt>0 ? LookAhead*Mathf.Clamp(motion/(dt*SideSpeed),-1,1) : 0;
            preview = Mathf.Lerp(preview,lead,1-Mathf.Exp(-dt*5));
            float bound = Mathf.Min(8.05f,15.3f-heightSpan*.5f*Eye.aspect);
            float target = Mathf.Clamp(pos.x+preview,-bound,bound);
            trackingX = Mathf.Clamp(trackingX + motion*.72f,-bound,bound);
            trackingX = Mathf.SmoothDamp(trackingX,target,ref trackingSpeed,Ease,9,dt);
            trackingX = Mathf.Clamp(Mathf.SmoothDamp(trackingX,target,ref trackingSpeed,Ease,8,dt),-bound,bound);
            // 全景只用來比較構圖，不因角色移動而切換或追焦。
            if (Wide) heightSpan = Mathf.Max(11.25f,20/Eye.aspect);
            Eye.orthographic = flat;
            Eye.orthographicSize = heightSpan*.5f;
            Eye.fieldOfView = 45;
            Quaternion angle = Quaternion.Euler(flat ? 0 : 8,0,0);
            float arm = flat ? 7 : heightSpan*.5f/Mathf.Tan(Eye.fieldOfView*.5f*Mathf.Deg2Rad);
            float centre = Wide ? 4.34f : CameraRise*heightSpan/SideHeight + level*.89f;
            var focus = new Vector3(Wide ? 0 : trackingX, centre, flat ? -12 : depth);
            AnimateSide(dt,focus.x);
            Eye.transform.SetPositionAndRotation(focus + angle*Vector3.back*arm,angle);
        }
    }
}
