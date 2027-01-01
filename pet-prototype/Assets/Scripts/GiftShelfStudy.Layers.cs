using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // All artwork moves relative to the same camera, with the walkable surfaces at ratio 1.
    public sealed partial class GiftShelfStudy
    {
        readonly List<Sprite> cuts = new List<Sprite>();
        readonly List<SpriteRenderer> dust = new List<SpriteRenderer>();
        readonly Dictionary<float,Transform> planes = new Dictionary<float,Transform>();
        GameObject theatre;
        Sprite cog, glint, idle;
        readonly Sprite[] climbArt = new Sprite[6];
        SidePose lastPose;
        bool celebrated;
        float cheer, climbFinish;

        readonly Sprite[] acts=new Sprite[12];
        readonly Sprite[] rest=new Sprite[12], dash=new Sprite[12];
        float resting;
        void ReadCycles()
        {
            var action=Resources.Load<Texture2D>("Cozy/PillowActs");
            int[] bounds={
                56,39,306,333,402,24,710,282,778,48,1054,300,1126,114,1410,333,
                64,392,316,689,406,395,694,680,750,413,1058,668,1110,440,1422,665,
                56,778,316,1054,408,772,676,1051,770,763,1020,1039,1130,748,1392,1027};
            var a=Resources.Load<Texture2D>("Cozy/PillowRest");
            var b=Resources.Load<Texture2D>("Cozy/PillowDash");
            // Painted extrema in sheet pixels, with a small transparent gutter on each side.
            int[] boxes={
                34,42,330,342,378,45,694,336,730,60,1078,324,1098,96,1436,309,
                28,440,356,674,386,413,704,680,750,395,1054,662,1108,380,1416,641,
                28,760,332,1039,382,778,696,1042,740,763,1044,1045,1120,754,1418,1057};
            for(int i=0;i<12;i++)
            {
                int k=i*4;
                acts[i]=Cut(action,(bounds[k]-6)/1448f,(bounds[k+1]-6)/1086f,
                    (bounds[k+2]-bounds[k]+12)/1448f,(bounds[k+3]-bounds[k+1]+12)/1086f);
                dash[i]=Cut(b,(boxes[k]-6)/1448f,(boxes[k+1]-6)/1086f,
                    (boxes[k+2]-boxes[k]+12)/1448f,(boxes[k+3]-boxes[k+1]+12)/1086f);
                rest[i]=Cut(a,i%4*.25f,i/4/3f,.25f,1f/3);
            }
        }
        float clock, stride, landed;
        bool inAir;
        Material haze;

        Sprite Cut(Texture2D source, float x, float top, float w, float h)
        {
            var rect = new Rect(source.width*x,source.height*(1-top-h),source.width*w,source.height*h);
            var sprite = Sprite.Create(source,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            cuts.Add(sprite);
            return sprite;
        }

        SpriteRenderer Piece(Sprite sprite, float rate, int order, float x, float y,
                             float width, float height, Color tint, float angle=0)
        {
            if(paintingMill)
            {
                sprite=Redraw(sprite,width,height,rate,order);
                if(rate>1 && sprite.texture.name.StartsWith(RoomSheet)) tint=NearTint;
            }
            if (!planes.TryGetValue(rate,out Transform plane))
            {
                plane = new GameObject("Travel "+rate).transform;
                plane.SetParent(theatre.transform,false);
                planes.Add(rate,plane);
            }
            var sr = new GameObject(sprite.texture.name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(plane,false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = tint;
            sr.transform.localPosition = new Vector3(x,y,0);
            sr.transform.localRotation = Quaternion.Euler(0,0,angle);
            sr.transform.localScale = new Vector3(width/sprite.bounds.size.x,height/sprite.bounds.size.y,1);
            if(paintingMill)
                sr.sharedMaterial=rate>1?nearInk:order<=-30?farInk:floorInk;
            else if (rate>1) sr.sharedMaterial = haze;
            return sr;
        }

        static readonly Color Ink = new Color(.056f,.04f,.12f);
        static readonly Color Plank = new Color(.135f,.105f,.24f);
        static readonly Color Rim = new Color(.64f,.57f,.82f);

        void Rail(float x,float y,float w,float h,Color color,int order,Transform parent=null,float angle=0)
        {
            // A slanted strip needs soft sides; the plain white quad leaves stair steps.
            var part = angle==0 ? Piece(glint,1,order,x,y,w,h,color)
                : Piece(SoftStrip(true),1,order,x,y,w*2,h,color,angle);
            if(parent) part.transform.SetParent(parent,false);
        }

        readonly Sprite[] softStrips=new Sprite[2];

        // White core with a clear margin on both long sides. The core is half the drawn thickness,
        // so callers pass twice the width they want. Mip levels keep hair-thin threads smooth.
        Sprite SoftStrip(bool upright)
        {
            int kind=upright?0:1;
            if(softStrips[kind]) return softStrips[kind];
            const int across=64, along=4;
            var art=new Texture2D(upright?across:along,upright?along:across,TextureFormat.RGBA32,true)
                {name="Soft strip",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear};
            var pixels=new Color[across*along];
            for(int p=0;p<pixels.Length;p++)
            {
                int side=upright?p%across:p/along;
                pixels[p]=new Color(1,1,1,side>=across/4 && side<across*3/4?1:0);
            }
            art.SetPixels(pixels);
            art.Apply();
            return softStrips[kind]=Cut(art,0,0,1,1);
        }

        void Deck(float x,float top,float width,Transform parent=null)
        {
            Rail(x,top-.098f,width,.196f,Ink,-23,parent);
            Rail(x,top-.076f,width-.04f,.104f,Plank,-22,parent);
            Rail(x,top-.012f,width,.024f,Rim,-21,parent);
            for(int sign=-1;sign<=1;sign+=2)
                Piece(cog,1,-20,x+sign*(width*.5f-.12f),top-.096f,.16f,.16f,new Color(1,.88f,.79f))
                    .transform.SetParent(parent ? parent : planes[1],false);
        }

        void BuildLayers()
        {
            theatre = new GameObject("Paper stage");
            theatre.transform.SetParent(transform,false);
            theatre.transform.localPosition = new Vector3(0,0,-11);
            haze = new Material(Resources.Load<Shader>("Cozy/NearPaper"));
            var props = Resources.Load<Texture2D>("Cozy/SewingProps");
            cog=Cut(props,.077f,.076f,.365f,.378f);
            glint=Cut(Texture2D.whiteTexture,0,0,1,1);
            var ink=Resources.Load<Shader>("Cozy/MillPaper");
            floorInk=new Material(ink);
            farInk=new Material(ink);
            nearInk=new Material(ink);
            farInk.SetFloat("_Depth",-1);
            nearInk.SetFloat("_Depth",1);
            paintingMill=true;
            PreparePackingArt();
            paintingMill=false;
            var random = new System.Random(244);
            for(int j=0;j<14;j++)
            {
                float size = .04f+.105f*(float)random.NextDouble();
                var p = Piece(glint,j%2==0?.56f:1.12f,j%2==0?-48:4,(float)random.NextDouble()*22-11,0,
                              size,size,new Color(1,.79f,1,.52f));
                p.sharedMaterial=haze;
                dust.Add(p);
            }
            idle=character.sprite;
            ReadCycles();
            var climb=Resources.Load<Texture2D>("Cozy/PillowClimb");
            for(int i=0;i<6;i++)
            {
                climbArt[i]=Cut(climb,(i%3)/3f+.002f,(i/3)*.5f+.006f,.329f,.488f);
            }
            BuildCompanion();

        }

        void AnimateSide(float dt, float cameraX)
        {
            clock+=dt;
            AnimateScenery(dt,cameraX);
            AnimatePillow(dt);
        }

        void AnimateScenery(float dt,float cameraX)
        {
            foreach(var pair in planes)
                pair.Value.localPosition = Vector3.right*cameraX*(1-pair.Key);
            for(int j=0;j<dust.Count;j++)
            {
                var t=dust[j].transform;
                t.localPosition=new Vector3(t.localPosition.x,
                    Mathf.Repeat(j*4.076f+clock*(.065f+.033f*(j%5)),11)-1,0);
            }
        }

        void AnimatePillow(float dt)
        {
            float speed = Mathf.Abs(Player.Velocity.x);
            if(millRiding) speed=Mathf.Abs(carWalk);
            bool climbing = Route.Pose == SidePose.Climb;
            bool supported = millRiding || ridingCab || Route.Gripping || Route.Riding || Player.Grounded || dt == 0;
            if (supported && inAir) landed=.085f;
            inAir = !supported;
            landed = Mathf.Max(0,landed-dt);
            if (supported) stride = Mathf.Repeat(stride+dt*speed*5.15f,12);
            int pose = inAir ? (Player.Velocity.y>0 ? 7 : 8)
                : Route.Gripping || speed < .14f ? -1 : (int)stride;
            resting=pose<0 && !Route.Gripping ? resting+dt : 0;
            var foot = character.transform.position;
            if (supported) foot.y -= .028f;
            if(lastPose==SidePose.Climb && !climbing && foot.y>3.23f) climbFinish=.17f;
            lastPose=Route.Pose;
            climbFinish=Mathf.Max(0,climbFinish-dt);
            bool falling=Room==0 && (enteringChute || (inAir && !climbing && !springAir && Player.Velocity.y< -1.7f));
            descentTime=falling?descentTime+dt:0;
            bool cushion=Room==0 && supported && landingLint>LintSeconds-.16f && speed<.14f;
            if(falling || cushion) DrawDescent(foot,cushion);
            else if (pushing || (climbing && foot.y<2.73f) || inAir || (landed>0 && !Route.Gripping))
            {
                int drawing=pushing ? 4+(int)Mathf.PingPong(clock*9,3.99f)
                    : climbing ? 8+(int)Mathf.Repeat(foot.y/.155f,4)
                    : !inAir ? 3 : Player.Velocity.y>1.7f ? 0 : Player.Velocity.y< -1.7f ? 2 : 1;
                character.sprite=acts[drawing];
                character.flipX=!climbing && facing<0;
                float h=Mathf.Lerp(.78f,character.sprite.bounds.size.y*.28f,.65f);
                character.transform.localScale=new Vector3(.28f,h/character.sprite.bounds.size.y,1);
                character.transform.position=foot+Vector3.up*(h*.48f);
            }
            else if (Route.Gripping || (climbFinish>0 && supported) || (landed>0 && speed<.14f))
            {
                int frame=5;
                if (climbing)
                {
                    float phase=Mathf.Repeat(foot.y/.31f,2);
                    frame=foot.y>3.01f ? 4 : foot.y>2.76f ? 3 : phase<.72f ? 0 : phase<1 ? 1 : phase<1.72f ? 2 : 1;
                }
                else if(Route.Pose==SidePose.Mantle) frame=Route.MantleProgress<.32f ? 3 : Route.MantleProgress<.85f ? 4 : 5;
                character.flipX=frame>=4 && facing<0;
                character.sprite=climbArt[frame];
                float width=frame==5 ? .96f : .9f;
                character.transform.localScale=Vector3.one*(width/character.sprite.bounds.size.x);
                character.transform.position=foot+Vector3.up*(frame==5 ? .371f : frame==4 ? .386f : .39f);
                if (climbing)
                {
                    float shift = Mathf.Sin(clock*3+foot.y*10);
                    character.transform.Rotate(0,0,shift*2);
                    character.transform.position+=Vector3.up*(shift*.011f);
                }
            }
            else if (pose < 0)
            {
                float time=Mathf.Repeat(resting,6.4f);
                float breath=.5f-.5f*Mathf.Cos(resting*2.945f);
                int index=Mathf.RoundToInt(breath*3);
                if(time>=1.8f && time<2.12f) index=4+Mathf.Min(3,(int)((time-1.8f)*12.5f));
                if(time>=4.1f && time<5.3f) index=8+Mathf.Min(3,(int)((time-4.1f)/.3f));
                character.sprite=rest[index];
                float height=.89f+.026f*breath;
                character.transform.localScale=new Vector3(.91f-.009f*breath,height,1)/3.62f;
                character.transform.position=foot+Vector3.up*(height*(index>=8?.434f:.43f));
            }
            else
            {
                character.sprite=dash[pose];
                float height=Mathf.Lerp(.78f,character.sprite.bounds.size.y*.28f,.46f);
                character.transform.localScale=new Vector3(.277f,height/character.sprite.bounds.size.y,1);
                character.transform.position=foot+Vector3.up*(height*.48f+.028f*Mathf.Abs(Mathf.Sin(stride*.524f)));
            }
            FollowCompanion(dt,foot);
        }

        SpriteRenderer companion, pinkHalo, aquaHalo;
        Vector2 hover, hoverVelocity;
        int companionSide, plumeFacing=1;
        const float TurnDuration=.32f;
        float turnTime, paddle, bank;
        bool cruising;
        readonly Sprite[] motionArt=new Sprite[12];
        bool snapCompanion;
        const float HoverSpacing = .986f;

        SpriteRenderer Halo(string label, Color tint, float diameter)
        {
            var halo = new GameObject(label).AddComponent<SpriteRenderer>();
            halo.transform.SetParent(transform,false);
            halo.sprite = glint;
            halo.sortingOrder = -2;
            halo.sharedMaterial = haze;
            halo.color = tint;
            halo.transform.localScale = Vector3.one*(diameter/glint.bounds.size.x);
            return halo;
        }

        Material plume;

        void BuildCompanion()
        {
            companion = new GameObject("Mofu").AddComponent<SpriteRenderer>();
            companion.transform.SetParent(transform,false);
            companion.sortingOrder=0;
            plume=new Material(haze);
            companion.sharedMaterial=plume;
            var atlas=Resources.Load<Texture2D>("Cozy/MofuBody");
            for(int i=0;i<12;i++)
            {
                motionArt[i]=Cut(atlas,(i%4)*.25f,(i/4)/3f,.25f,1f/3);
            }
            BuildMofuTail();
            pinkHalo = Halo("Rose",new Color(1,.24f,.49f,.32f),1.84f);
            aquaHalo = Halo("Dream",new Color(.14f,.69f,1,.27f),1.204f);
        }

        void FollowCompanion(float dt,Vector3 foot)
        {
            // Keep the hovering partner outside the ladder and lift hints. Cross over the ears on a turnaround.
            bool climb = Route.Pose == SidePose.Climb;
            if (climb || foot.x < (Room==0?-12.9f:RoomLeft(Room)+1.35f)) companionSide = 1;
            else if (foot.x > (Room==0?15.5f:Room==1?42.8f:Room==WellRoom && foot.y<WellExit-.5f?WellLeft+7.7f:Room==StuffRoom?StuffLeft+StuffWidth-1.4f:RoomLeft(Room)+RoomWide(Room)-1.4f)) companionSide = -1;
            else if (Mathf.Abs(Player.Velocity.x)>.55f && Player.Grounded) companionSide = -facing;

            float phase = clock*3.35f;
            float height = climb ? 1.12f : .87f;
            Vector2 target = new Vector2(foot.x+companionSide*HoverSpacing,foot.y+height+.0585f*Mathf.Sin(phase));
            if (snapCompanion || (hover-target).sqrMagnitude>16)
            {
                hover = target;
                hoverVelocity = Vector2.zero;
                turnTime=bank=0;
                plumeFacing=companionSide;
                cruising=false;
                snapCompanion = false;
            }
            // Stay inside the chute while falling at terminal velocity.
            bool descending=Room==0 && enteringChute;
            hover = Vector2.SmoothDamp(hover,target,ref hoverVelocity,descending ? .08f : .16f,descending ? 22 : 12,dt);
            float gap = hover.x-foot.x;
            float arch = 1-Mathf.SmoothStep(0,1,Mathf.Abs(gap)/HoverSpacing);
            float y = Mathf.Max(foot.y+.62f,hover.y) + arch*.69f;
            int desired = Mathf.Abs(gap)>.24f ? (gap<0?-1:1) : plumeFacing;
            if(turnTime<=0 && desired!=plumeFacing) turnTime=TurnDuration;
            var at = new Vector3(hover.x,y,foot.z);
            if(Route.Arrived && !celebrated) { cheer=1.15f; celebrated=true; }
            cheer=Mathf.Max(0,cheer-dt);
            // Different entry and exit thresholds keep a changing pace from flashing between poses.
            float speed=Mathf.Abs(hoverVelocity.x);
            cruising=speed>(cruising?1.55f:2.75f);
            paddle=Mathf.Repeat(paddle+dt*(cruising?12:7),6);
            int beat=(int)paddle;
            if(beat>3) beat=6-beat;
            var drawing=cruising?motionArt[4+beat]:hoverBody;
            float width=cruising?.884f:.845f;
            if(turnTime>0)
            {
                float half=TurnDuration*.5f;
                float remaining=Mathf.Max(0,turnTime-dt);
                if(turnTime>half && remaining<=half) plumeFacing=-plumeFacing;
                turnTime=remaining;
                drawing=motionArt[8+Mathf.Clamp((int)(4*(1-Mathf.Abs(turnTime/half-1))),0,3)];
            }
            else if(cheer>0)
            {
                drawing=happyBody;
                width=PoseWidth;
            }
            // Blink over the complete idle drawing without changing its silhouette.
            const float blinkPeriod=4.8f, closeSeconds=.072f, openSeconds=.095f, blinkSeconds=.20f;
            float blink=Mathf.Repeat(clock,blinkPeriod);
            float lid=Mathf.SmoothStep(0,1,blink/closeSeconds)*Mathf.SmoothStep(0,1,(blinkSeconds-blink)/openSeconds);
            plume.SetFloat("_IdlePose",drawing==hoverBody?1:0);
            plume.SetFloat("_Blink",lid);
            companion.sprite=drawing;
            float scale=width/drawing.bounds.size.x;
            companion.transform.localScale=new Vector3(plumeFacing*scale,scale*(1+.018f*Mathf.Sin(phase)),1);
            // The same head centre crosses over the pillow even when the atlas flips.
            if(drawing!=hoverBody)
            {
                float centre=drawing==happyBody?-.13f:cruising && turnTime<=0?-.25f:-.17f;
                at.x-=plumeFacing*width*centre;
                at.x-=Mathf.Clamp(gap/HoverSpacing,-1,1)*.13f;
                at.y-=drawing==happyBody?.12f:cruising && turnTime<=0?.05f:.075f;
            }
            plume.SetVector("_PlumeHalfSize",new Vector4(drawing.rect.width*.5f,drawing.rect.height*.5f,0,0));
            plume.SetFloat("_PlumeStrength",.00001f);
            companion.transform.position=at;
            float slope=Mathf.Clamp(hoverVelocity.y*4,-21,21);
            bank=Mathf.Lerp(bank,-plumeFacing*slope-hoverVelocity.x*1.25f,1-Mathf.Exp(-dt*12));
            companion.transform.rotation=Quaternion.Euler(0,0,bank+2*Mathf.Sin(phase-.6f));
            pinkHalo.transform.position = foot + Vector3.up*.39f;
            aquaHalo.transform.position = at;
            pinkHalo.transform.rotation = aquaHalo.transform.rotation = Quaternion.Euler(0,0,0);
        }

        void ReleaseLayers()
        {
            if(character && idle) character.sprite=idle;
            foreach(var strip in softStrips) if(strip) Destroy(strip.texture);
            foreach(var sprite in cuts) if(sprite) Destroy(sprite);
            if(haze) Destroy(haze);
            if(tailMesh) Destroy(tailMesh);
            if(tailInk) Destroy(tailInk);
            if(plume) Destroy(plume);
            if(floorInk) Destroy(floorInk);
            if(farInk) Destroy(farInk);
            if(distanceInk) Destroy(distanceInk);
            if(enamelInk) Destroy(enamelInk);
            if(nearInk) Destroy(nearInk);
            ReleaseImpact();
            ReleaseOpening();


        }
    }
}
