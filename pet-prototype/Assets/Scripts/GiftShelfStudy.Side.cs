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

        internal void Feedback(FactorySound sound) => sounds.Play(sound);

        internal void Overlay(Camera camera)
        {
            toastLeft=0;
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
        const float FirstX = -20.5f;
        float trackingX, trackingSpeed, previousX, preview, level, levelSpeed;
        public SideTraversal Route { get; private set; }

        void OnGUI()
        {
            if (!Route || AtTitle) return;
            var matrix = GUI.matrix;
            if(Room==0 && fade<=0 && PackingHint()==null) Route.Overlay(Eye);
            GUI.matrix=matrix;
            RoomHud();
            GUI.matrix = matrix;
        }
        int facing;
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
            character = Illustration("SidePillow",.92f,1);
            BuildLayers();
            BuildRooms();
            BuildDispatch();
            BuildPacking();
            BuildSwat();
            BuildEncounter();
            BuildWell();
            BuildStuffRoom();
            LightDressedRooms();
            BuildDust();
            BuildOpening();
            Eye.nearClipPlane = .06f;
            Physics.SyncTransforms();
            ResetSide();
            SaveReady();
            Vitals.enabled=false;
            BuildTitle();
            Vitals.OnWake+=WakeFeedback;
            FrameSide(0);
        }

        void ResetSide()
        {
            Route.Restart();
            ResetRooms();
            ResetDispatch();
            ResetPacking();
            ResetSwat();
            ResetWell();
            ResetStuffRoom();
            hitPulse=wakePulse=0;
            foreach(var mouse in mice) mouse.Reset();
            level = ChuteHeight-CameraRise;
            levelSpeed = landed = stride = 0;
            inAir = false;
            trackingX = previousX = FirstX;
            preview = 0;
            trackingSpeed = 0;
            facing = 1;
            companionSide = 1;
            snapCompanion = true;
            celebrated = false;
            cheer = climbFinish = 0;
            lastPose = SidePose.Walk;
        }

        void StepSide(float dt)
        {
            if(AtTitle) { TitleInput(dt); return; }
            if(Input.GetKeyDown(KeyCode.F5) || Input.GetKeyDown(KeyCode.F8))
            {
                Wide=false;
                Vitals.Restarted();
                if(Input.GetKeyDown(KeyCode.F5)) PreviewMill();
                else RestoreProgress(Vitals.Progress.Keys(),Vitals.Progress.AtLamp);
                return;
            }
            if (Input.GetKeyDown(KeyCode.F6))
            {
                RestoreProgress(new System.Collections.Generic.HashSet<string>{"curtain"},false);
                EnterRoom(2);
                PlaceAt(76.8f,0,1);
                return;
            }
            if (Input.GetKeyDown(KeyCode.F9)) { Vitals.Restarted(); EnterWell(); return; }
            if (Input.GetKeyDown(KeyCode.F3)) { Vitals.Restarted(); EnterOpening(); return; }
            if (Input.GetKeyDown(KeyCode.F4)) { Vitals.Restarted(); EnterStuffRoom(); return; }
            HoldJump(Input.GetKey(KeyCode.Space));
            if (Input.GetKeyDown(KeyCode.K)) SwapStuffing();
            if (Input.GetKeyDown(KeyCode.L)) TossFilling();
            if (Input.GetKeyDown(KeyCode.R)) { Wide = false; ResetSide(); }

            if (Room==0 && Input.GetKeyDown(KeyCode.V)) Wide = !Wide;
            float x = Mathf.Clamp(Keys(KeyCode.A,KeyCode.D,KeyCode.S,KeyCode.W).x +
                        Keys(KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.UpArrow).x,-1,1);
            float y = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1 : 0);
            bool attack=Input.GetKeyDown(KeyCode.J) || Input.GetMouseButtonDown(0);
            Travel(new SideInput(x,y,Input.GetKeyDown(KeyCode.Space),Input.GetKeyDown(KeyCode.E)),dt,attack);

        }

        void FrameSide(float dt)
        {
            if(AtTitle) { DrawTitle(); return; }
            // Being thrown back must not turn the hero around.
            if(recoil>0 || recoilStep) facing=-recoilDirection;
            Player.transform.rotation = Quaternion.Euler(0,142*facing,0);
            var pos = Player.transform.position;
            float desired=Room==0?MillCameraLevel():Route.CameraLevel;
            if(Room==0 && enteringChute)
            {
                // See the landing before contact, then ease into normal horizontal tracking.
                desired=Mathf.Max(0,pos.y-CameraRise);
                level=Mathf.SmoothDamp(level,desired,ref levelSpeed,.09f,22,dt);
            }
            else level=Mathf.SmoothDamp(level,desired,ref levelSpeed,.16f,17,dt);
            if(Room==0) level=Mathf.Clamp(level,pos.y-4.06f,pos.y+.73f);
            character.flipX = facing<0;
            character.transform.position = new Vector3(pos.x,pos.y,-12);
            character.transform.rotation = Quaternion.identity;

            Eye.farClipPlane = 12;
            float heightSpan = Mathf.Min(SideHeight,17.2f/Eye.aspect);
            // Follow actual displacement, including the moving lift. Ease only the look direction and the last part of travel.
            float motion = pos.x - previousX;
            previousX = pos.x;
            float lead = dt>0 ? LookAhead*Mathf.Clamp(motion/(dt*SideSpeed),-1,1) : 0;
            preview = Mathf.Lerp(preview,lead,1-Mathf.Exp(-dt*5));
            float vista=0;
            if(Room==0)
            {
                float approach=Mathf.SmoothStep(0,1,(pos.x+15.5f)/8);
                float exit=Mathf.SmoothStep(0,1,(12.5f-pos.x)/7);
                vista=approach*exit;
                heightSpan=Mathf.Min(17.2f/Eye.aspect,heightSpan*(1+.34f*vista));
                float upper=Mathf.SmoothStep(0,1,(level+6)/6);
                lead+=vista*upper*1.74f*Mathf.SmoothStep(0,1,(5-pos.x)/7);
            }
            float bound=17-heightSpan*.5f*Eye.aspect;
            float west=-24.9f+heightSpan*.5f*Eye.aspect;
            if(Room==0)
            {
                const float curtainSeconds=.38f;
                pocketOpen=Mathf.MoveTowards(pocketOpen,seal.Broken?1:0,dt/curtainSeconds);
            }
            float target = Mathf.Clamp(pos.x+preview,west,bound);
            trackingX = Mathf.Clamp(trackingX + motion*.72f,west,bound);
            trackingX = Mathf.Clamp(Mathf.SmoothDamp(trackingX,target,ref trackingSpeed,Ease,8,dt),west,bound);
            // 全景只用來比較構圖，不因角色移動而切換或追焦。
            if (Wide) heightSpan = Mathf.Max(16.6f,40/Eye.aspect);
            if (Room==StuffRoom) heightSpan = Mathf.Min(StuffView,17.2f/Eye.aspect);
            if (Room==BoxRoom) heightSpan = Mathf.Min(OpeningView(),17.2f/Eye.aspect);
            Eye.orthographic = true;
            Eye.orthographicSize = heightSpan*.5f;
            float centre = Wide ? -2.25f : CameraRise*heightSpan/SideHeight + level-.82f*vista;
            var focus = new Vector3(Wide ? -3 : trackingX, centre, -12);
            if(Room==WellRoom) WellCamera(ref focus,dt);
            else if(Room==StuffRoom) StuffCamera(ref focus,dt,heightSpan*Eye.aspect*.5f);
            else if(Room==BoxRoom) OpeningCamera(ref focus,dt,heightSpan*Eye.aspect*.5f);
            else if(Room!=0) AnnexCamera(ref focus,dt,heightSpan*Eye.aspect*.5f);
            MoveScenery(focus);
            MoveTown(dt);
            AnimateSide(dt,focus.x);
            AnimatePacking(dt,focus);
            ShapeBody(false);
            DrawWell(dt);
            DrawSwat();
            ShapeBody(true);
            DrawStuffRoom();
            DrawOpening(dt,focus);
            LightMill();
            DriftDust(dt,focus);
            DrawEncounter(focus);
            DrawImpact(dt);
            if(fade>0 && transitTube)
            {
                float phase=1-fade/(2*FadeTime);
                float pull=Mathf.Sin(phase*Mathf.PI);
                var body=character.transform;
                body.position=Vector3.Lerp(body.position,new Vector3(mouthX,pos.y+.92f,-12),pull);
                body.localScale*=1-.9f*pull;
                body.rotation=Quaternion.Euler(0,0,360*phase*facing);
                var friend=companion.transform;
                friend.position=Vector3.Lerp(friend.position,new Vector3(mouthX,pos.y+.96f,-12),pull);
                friend.localScale*=1-.9f*pull;
                aquaHalo.enabled=pinkHalo.enabled=false;
            }
            veil.transform.localPosition=new Vector3(focus.x,focus.y,0);
            veil.color=new Color(.05f,.04f,.1f,Mathf.SmoothStep(0,1,Mathf.Clamp01((1-Mathf.Abs(fade/FadeTime-1)*(transitTube?1.9f:1))*1.27f)));
            if(Room==0 && Route.ReturnFade>0) veil.color=new Color(.05f,.04f,.1f,Route.ReturnFade);
            if(Room==0 && enteringChute)
                veil.color=new Color(.006f,.004f,.018f,1-Mathf.SmoothStep(0,1,(chuteAge-ChuteBlack)/ChuteFade));
            if(Room==BoxRoom) veil.color=new Color(.006f,.004f,.018f,openingBlack);
            Eye.transform.SetPositionAndRotation(focus + Vector3.back*7,Quaternion.identity);
        }
    }
}
