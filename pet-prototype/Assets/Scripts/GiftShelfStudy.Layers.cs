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
        Transform lift;
        Sprite cog, glint, idle;
        readonly Sprite[] climbArt = new Sprite[6], flight = new Sprite[6];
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
            if (rate>1) sr.sharedMaterial = haze;
            return sr;
        }

        static readonly Color Ink = new Color(.056f,.04f,.12f);
        static readonly Color Plank = new Color(.135f,.105f,.24f);
        static readonly Color Rim = new Color(.64f,.57f,.82f);
        Transform wheel;

        void Rail(float x,float y,float w,float h,Color color,int order,Transform parent=null,float angle=0)
        {
            var part = Piece(glint,1,order,x,y,w,h,color,angle);
            if(parent) part.transform.SetParent(parent,false);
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
            var sky = Resources.Load<Texture2D>("Cozy/SortingHall");
            cog=Cut(props,.077f,.076f,.365f,.378f);
            var bench=Cut(props,.526f,.089f,.44f,.36f);
            var sewing=Cut(props,.009f,.62f,.46f,.273f);
            var scissors=Cut(props,.478f,.596f,.512f,.292f);
            glint=Cut(Texture2D.whiteTexture,0,0,1,1);
            Piece(Cut(sky,0,0,1,1),.2f,-80,0,5.34f,25.8f,14.6f,Color.white);
            var far = new Color(.64f,.67f,.91f,.7f);
            Piece(bench,.72f,-55,1f,1,3.8f,2.8f,far);
            Piece(bench,.72f,-55,6.45f,1.3f,5.2f,3.7f,far).flipX=true;
            foreach(float center in new[]{-6.2f,6f})
            {
                Piece(glint,.74f,-63,center,6.46f,4.4f,.21f,new Color(.14f,.12f,.24f));
                foreach(int sign in new[]{-1,1})
                    Piece(glint,.74f,-64,center+sign*1.92f,6.2f,.17f,14,new Color(.14f,.12f,.24f,.78f));
            }
            // Spool is on a different plane from the walkway, and winds only with the hoist.
            var frame = new Color(.12f,.11f,.22f,.78f);
            foreach (int sign in new[]{-1,1})
                Piece(glint,.65f,-58,-5.55f+sign*.86f,2.17f,.2f,5.35f,frame,sign*19);
            Piece(glint,.65f,-59,-3,4.22f,15,.19f,frame);
            wheel=Piece(cog,.65f,-56,-5.55f,4.22f,3.78f,3.78f,far).transform;
            for(int sign=-1;sign<=1;sign+=2)
            {
                Rail(sign*12.29f,5,6,17,Ink,-17);
                Rail(sign*9.35f,5,.15f,17,Plank,-16);
            }
            for (int sign=-1;sign<=1;sign+=2)
            {
                var dark=new Color(.46f,.4f,.58f);
                Piece(Cut(sky,.014f,.11f,.22f,.82f),1,-16,sign*12.12f,4.3f,5.46f,15,dark);
                Piece(sewing,1.04f,-14,sign*10.9f,.9f,3.5f,2.1f,dark);
                for(int k=0;k<4;k++)
                    Rail(sign*11.31f,.07f+k*3.13f,3.95f,.24f,Ink,-15);
            }
            Rail(0,-1.5f,21,3,Ink,-20);
            Rail(0,-.12f,21,.2f,Plank,-19);
            Rail(0,-.01f,21,.028f,Rim,-18);
            for(int j=-52;j<=52;j++) Rail(j*.18f,-.12f,.09f,.012f,new Color(.43f,.35f,.61f),-17);
            foreach (float x in new[]{-8.97f,-5.18f})
            {
                Rail(x,1.6f,.24f,3.2f,Ink,-33);
                Rail(x-.056f,1.6f,.04f,3.2f,Plank,-32);
                Rail(x-.26f,2.82f,.125f,.81f,Ink,-33,null,45);
                Rail(x+.26f,2.82f,.125f,.81f,Ink,-33,null,-45);
            }
            foreach(float x in new[]{-7.71f,-6.69f})
            {
                Rail(x,1.69f,.078f,3.38f,Ink,-25);
                Rail(x-.026f,1.69f,.019f,3.38f,Rim,-24);
            }
            for(int j=0;j<10;j++)
            {
                float y=.29f+j*.31f;
                Rail(-7.2f,y,1.01f,.077f,Ink,-26);
                Rail(-7.2f,y+.024f,1.01f,.021f,Rim,-25);
            }
            lift=new GameObject("Ribbon lift").transform;
            lift.SetParent(planes[1],false);
            foreach(float x in new[]{-4.32f,-1.68f})
            {
                Rail(x,8.3f,.05f,10,Ink,-29,lift);
                Rail(x-.013f,8.3f,.012f,10,Rim,-28,lift);
                Piece(cog,1,-24,x,3.75f,.2f,.2f,Color.white).transform.SetParent(lift,false);
            }
            Rail(-3,3.75f,2.64f,.065f,Plank,-27,lift);
            for(int j=0;j<6;j++) Rail(-4.1f+.44f*j,3.53f,.048f,.625f,Ink,-29,lift,j%2==0?45:-45);
            Deck(-7.1f,3.3f,4.8f);
            Deck(-3,3.3f,3,lift);
            Deck(2,7.18f,3.3f);
            foreach(float anchor in new[]{1.02f,3.22f})
            {
                Rail(anchor,6.65f,.14f,.99f,Plank,-42,null,32);
                Piece(cog,1,-41,anchor+.26f,6.24f,.38f,.38f,Color.white);
            }
            Deck(0,7.5f,1.44f);
            foreach(float x in new[]{-.78f,.78f}) Rail(x,8.19f,.14f,1.52f,Plank,-32);
            Rail(0,8.94f,1.7f,.14f,Plank,-32);

            Rail(0,8.19f,1.46f,1.39f,Rim,-36);
            Piece(glint,1,-35,0,8.19f,2.1f,2.1f,new Color(.87f,.72f,1,.48f)).sharedMaterial=haze;
            var near = new Color(.54f,.5f,.68f);
            foreach(float x in new[]{-10.75f,-1.7f,7.35f})
            {
                Piece(sewing,1.32f,5,x,-.53f,3.8f,2.17f,near);
                Piece(scissors,1.34f,5,x+5.1f,-.72f,4.4f,2.45f,near);
            }
            var random = new System.Random(244);
            for(int j=0;j<80;j++)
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
            var fly=Resources.Load<Texture2D>("Cozy/MofuFlight");
            float[] rows={0,.329f,.654f,1};
            for(int i=0;i<6;i++)
            {
                climbArt[i]=Cut(climb,(i%3)/3f+.002f,(i/3)*.5f+.006f,.329f,.488f);
                int row=i/2;
                flight[i]=Cut(fly,(i%2)*.5f+.004f,rows[row]+.002f,.492f,rows[row+1]-rows[row]-.004f);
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
            wheel.localRotation=Quaternion.Euler(0,0,-40*(lift.localPosition.x+lift.localPosition.y));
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
            bool climbing = Route.Pose == SidePose.Climb;
            bool supported = ridingCab || Route.Gripping || Route.Riding || Player.Grounded || dt == 0;
            if (supported && inAir) landed=.085f;
            inAir = !supported;
            landed = Mathf.Max(0,landed-dt);
            if (supported) stride = Mathf.Repeat(stride+dt*speed*5.15f,12);
            int pose = inAir ? (Player.Velocity.y>0 ? 7 : 8)
                : Route.Gripping || Route.Riding || speed < .14f ? -1 : (int)stride;
            resting=pose<0 && !Route.Gripping ? resting+dt : 0;
            var foot = character.transform.position;
            if (supported) foot.y -= .028f;
            if(lastPose==SidePose.Climb && !climbing && foot.y>3.23f) climbFinish=.17f;
            lastPose=Route.Pose;
            climbFinish=Mathf.Max(0,climbFinish-dt);
            if (pushing || (climbing && foot.y<2.73f) || inAir || (landed>0 && !Route.Gripping))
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
        const float CompanionWidth = 1.32f, HoverSpacing = 1.16f;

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

        // Build a strip once on load. Coordinates are pixels from the sprite rectangle's lower left.
        static void DividePlume(Sprite sprite)
        {
            const int strips=20;
            var points=new Vector2[2*(strips+1)];
            var indices=new ushort[strips*6];
            for(int i=0;i<=strips;i++)
            {
                float x=sprite.rect.width*(i/(float)strips);
                points[i*2]=new Vector2(x,0);
                points[i*2+1]=new Vector2(x,sprite.rect.height);
                if(i==strips) break;
                int n=i*6;
                ushort a=(ushort)(i*2);
                indices[n]=a;
                indices[n+1]=(ushort)(a+1);
                indices[n+2]=(ushort)(a+2);
                indices[n+3]=(ushort)(a+2);
                indices[n+4]=(ushort)(a+1);
                indices[n+5]=(ushort)(a+3);
            }
            sprite.OverrideGeometry(points,indices);
        }

        void BuildCompanion()
        {
            companion = new GameObject("Mofu").AddComponent<SpriteRenderer>();
            companion.transform.SetParent(transform,false);
            companion.sortingOrder=0;
            plume=new Material(haze);
            companion.sharedMaterial=plume;
            foreach(var sprite in flight) DividePlume(sprite);
            var atlas=Resources.Load<Texture2D>("Cozy/MofuTurn");
            for(int i=0;i<12;i++)
            {
                motionArt[i]=Cut(atlas,(i%4)*.25f,(i/4)/3f,.25f,1f/3);
                DividePlume(motionArt[i]);
            }
            pinkHalo = Halo("Rose",new Color(1,.24f,.49f,.32f),1.84f);
            aquaHalo = Halo("Dream",new Color(.14f,.69f,1,.27f),1.72f);
        }

        void FollowCompanion(float dt,Vector3 foot)
        {
            // Keep the hovering partner outside the ladder and lift hints. Cross over the ears on a turnaround.
            bool climb = Route.Pose == SidePose.Climb;
            if (climb || foot.x < (Room==0?-7.55f:Room*32+1.35f)) companionSide = 1;
            else if (foot.x > (Room==0?7.55f:Room==1?42.8f:Room*32+16.6f)) companionSide = -1;
            else if (Mathf.Abs(Player.Velocity.x)>.55f && Player.Grounded) companionSide = -facing;

            float phase = clock*3.35f;
            float height = climb ? 1.12f : .87f;
            Vector2 target = new Vector2(foot.x+companionSide*HoverSpacing,foot.y+height+.078f*Mathf.Sin(phase));
            if (snapCompanion || (hover-target).sqrMagnitude>16)
            {
                hover = target;
                hoverVelocity = Vector2.zero;
                turnTime=bank=0;
                plumeFacing=companionSide;
                cruising=false;
                snapCompanion = false;
            }
            hover = Vector2.SmoothDamp(hover,target,ref hoverVelocity,.16f,12,dt);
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
            var drawing=motionArt[(cruising?4:0)+beat];
            float width=cruising?1.36f:1.3f;
            if(turnTime>0)
            {
                float half=TurnDuration*.5f;
                float remaining=Mathf.Max(0,turnTime-dt);
                if(turnTime>half && remaining<=half) plumeFacing=-plumeFacing;
                turnTime=remaining;
                drawing=motionArt[8+Mathf.Clamp((int)(4*(1-Mathf.Abs(turnTime/half-1))),0,3)];
            }
            else if(cheer>0 || (!cruising && Mathf.Repeat(clock,4.8f)<.13f))
            {
                drawing=flight[cheer>0?5:1];
                width=CompanionWidth;
            }
            companion.sprite=drawing;
            float scale=width/drawing.bounds.size.x;
            companion.transform.localScale=new Vector3(plumeFacing*scale,scale*(1+.018f*Mathf.Sin(phase)),1);
            plume.SetFloat("_PlumePhase",clock*5.8f);
            plume.SetFloat("_PlumeStrength",cruising?.13f:.19f);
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
            foreach(var sprite in cuts) if(sprite) Destroy(sprite);
            if(haze) Destroy(haze);
            if(plume) Destroy(plume);


        }
    }
}
