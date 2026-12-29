using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float WellFrameWidth=1.16f, PixelsToMetres=WellFrameWidth/400;
        const float PullbackTime=.36f, TailSettle=.48f;
        readonly Sprite[] caughtArt=new Sprite[4], escapeArt=new Sprite[4], liftArt=new Sprite[4], carriedArt=new Sprite[4];
        readonly Sprite[] knotArt=new Sprite[3];
        readonly float[] cutAge=new float[3];
        readonly Vector3[] lastEnd=new Vector3[3];
        readonly SpriteRenderer[] ropes=new SpriteRenderer[3];
        readonly SpriteRenderer[] unravelling=new SpriteRenderer[2];
        Sprite tautCord, looseCord;
        SpriteRenderer wellWindow, wellGuides, wellCables;
        float beatTime;
        int gripDirection;

        void PaintWell()
        {
            Sprite Sheet(string name) => Cut(Resources.Load<Texture2D>("Cozy/"+name),0,0,1,1);
            wellWindow=Piece(Sheet("WellWindow"),1,-58,WellMiddle,6.6f,16.5f,22,Color.white);
            wellGuides=Piece(Sheet("WellGuides"),1,-48,WellMiddle,6.6f,12,20.48f,Color.white);
            wellCables=Piece(Sheet("WellCables"),1,9,WellMiddle,7,12,20.48f,Color.white);
            wellWindow.sharedMaterial=wellCables.sharedMaterial=haze;

            void Frames(string name,Sprite[] frames)
            {
                var atlas=Resources.Load<Texture2D>("Cozy/"+name);
                for(int i=0;i<4;i++) frames[i]=Cut(atlas,i*.25f,0,.25f,1);
            }
            Frames("MofuBound",caughtArt);
            Frames("MofuFree",escapeArt);
            Frames("MofuCarry",liftArt);
            Frames("PillowCarried",carriedArt);
            var wool=Resources.Load<Texture2D>("Cozy/WellYarn");
            for(int i=0;i<3;i++) knotArt[i]=Cut(wool,i/3f,0,1f/3,2f/3);
            tautCord=Cut(wool,0,2f/3,1,1f/3);
            var rig=Resources.Load<Texture2D>("Cozy/WellRigging");
            looseCord=Cut(rig,0,.5f,1,.5f);
            var lug=Cut(rig,.59375f,0,.1875f,.5f);
            var loops=Cut(rig,.78125f,0,.21875f,.5f);
            // The crossmember runs behind both hubs even at the upper door's parallax limit.
            Piece(Cut(rig,0,0,.58594f,.5f),1,-52,WellMiddle,13.41f,5.24f,1.30f,Color.white);
            for(int i=0;i<2;i++)
            {
                float x=i==0?WellLeft:WellLeft+WellWidth;
                Piece(lug,1,-10,x,SideThreadY+.45f,.55f,.73f,Color.white).flipX=i==1;
                unravelling[i]=Piece(loops,1,2,WellMiddle,0,.45f,.52f,Color.white);
            }
            for(int i=0;i<3;i++)
            {
                ropes[i]=Piece(tautCord,1,-3,WellMiddle,0,1,.56f,Color.white);
                boundThreads[i]=ropes[i].transform;
            }
            mofuKnot=Piece(knotArt[0],1,2,WellMiddle,0,WellFrameWidth,WellFrameWidth,Color.white);
        }

        readonly SpriteRenderer[] sheaves=new SpriteRenderer[2], windowLint=new SpriteRenderer[13];
        Transform tornCable;
        float shaftClock, sheaveTurn;
        const float SheaveSeconds=1.65f; // Let the first ascent bring the coasting wheels into view.

        void DressFreight()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/WellFreight");
            Sprite Part(float x,float y,float width,float height) => Cut(atlas,x/1600,y/1600,width/1600,height/1600);
            var dusk=new Color(.68f,.61f,.79f);
            var shadow=new Color(.47f,.43f,.62f);
            for(int i=0;i<wellLedges.Length;i++)
            {
                var ledge=wellLedges[i];
                float width=ledge.right-ledge.left, height=i==5?.98f:i==8?.69f:i==0?.73f:1;
                // The painted rim starts ten pixels below the crop, exactly on the solid.
                var board=Part(360*(i%3),200*(i/3),360,200);
                Piece(board,1,-16,WellLeft+(ledge.left+ledge.right)*.5f,ledge.top-.45f*height,width,height,Color.white);
            }
            Piece(Part(8,605,1568,290),1,-15,WellMiddle,-.97f,11.12f,2.08f,dusk);
            Piece(Part(8,905,787,290),1,-15,WellLeft+11.5f,WellExit-1,5.05f,2.15f,Color.white);
            Piece(Part(850,905,620,290),1,-19,WellLeft+10.49f,WellExit+.63f,2.8f,1.32f,dusk);
            var arch=StudioCut(522,0,528,625);
            Piece(arch,1,-13,WellLeft+.04f,.84f,1.36f,1.81f,Color.white).flipX=true;
            Piece(glint,1,-12,WellLeft+.05f,.64f,1.44f,2.25f,new Color(.76f,.52f,1,.48f)).sharedMaterial=haze;
            // Recess these clamps below the rim so they never read as an extended landing.
            var clamp=Part(1106,449,476,117);
            Piece(clamp,1,-33,WellMiddle,wellLedges[5].top-.51f,3.42f,.62f,dusk);
            Piece(clamp,1,-33,WellMiddle,wellLedges[8].top-.37f,3.54f,.51f,dusk);
            Piece(arch,1,-22,WellLeft+12.52f,WellExit+1.41f,2.03f,2.97f,new Color(1,.81f,.73f));
            Piece(glint,1,-21,WellLeft+12.6f,WellExit+.93f,2.6f,3.8f,new Color(1,.59f,.23f,.54f)).sharedMaterial=haze;

            // Buckle the roof towards the snapped cable, retaining the mill car's diamond and sill.
            var mill=Resources.Load<Texture2D>("Cozy/WellWreck");
            var car=Cut(mill,0,0,1,1);
            Piece(car,1,-34,WellMiddle+.16f,.51f,2.83f,2.15f,dusk,-14);
            var wreck=Part(0,1200,506,310);
            Piece(wreck,1,-32,WellMiddle-.76f,.7f,2.74f,1.62f,dusk);
            Piece(wreck,1,-31,WellMiddle+1.56f,.56f,1.84f,1.29f,shadow,-8).flipX=true;
            Piece(Part(540,1220,1010,380),1,-37,WellMiddle,1.08f,7.92f,2.62f,shadow);
            var wheel=Part(1130,12,260,260);
            for(int i=0;i<2;i++) sheaves[i]=Piece(wheel,1,-50,WellMiddle,13,2.6f,2.6f,Color.white);
            tornCable=Group("Frayed hoist line",WellLeft+7.83f,12.96f);
            Piece(Part(1400,4,158,428),1,-46,.31f,-1.38f,1.05f,2.85f,dusk).transform.SetParent(tornCable,false);
            var tuft=Part(1180,365,96,70);
            for(int i=0;i<windowLint.Length;i++)
            {
                float size=.049f+.022f*(i%4);
                windowLint[i]=Piece(tuft,1,-51,WellMiddle,11,size,size*.72f,new Color(1,.92f,1,.49f));
            }
        }

        void MoveFreight(float dt)
        {
            shaftClock+=dt;
            if(!Rescued) sheaveTurn=0;
            else if(roomY>5 || sheaveTurn>0) sheaveTurn=Mathf.Min(1,sheaveTurn+dt/SheaveSeconds);
            float angle=180*Mathf.SmoothStep(0,1,sheaveTurn);
            for(int i=0;i<2;i++)
            {
                var wheel=sheaves[i];
                wheel.transform.localPosition=wellGuides.transform.localPosition+
                    new Vector3(i==0?-2.53f:2.53f,i==0?6.65f:6.22f,0);
                wheel.transform.localRotation=Quaternion.Euler(0,0,i==0?-8-angle:16+angle);
                wheel.color=wellGuides.color;
            }
            tornCable.localPosition=sheaves[1].transform.localPosition+new Vector3(.94f,-.12f,0);
            tornCable.localRotation=Quaternion.Euler(0,0,3*Mathf.Sin(shaftClock*1.7f));
            for(int i=0;i<windowLint.Length;i++)
            {
                float t=Mathf.Repeat(shaftClock*(.042f+.011f*(i%3))+i*.38197f,1);
                float x=WellMiddle+((i*17)%13-6)*.38f-.96f*t+.29f*Mathf.Sin(i+9*t);
                windowLint[i].transform.localPosition=new Vector3(x,14.4f-6.5f*t,0);
                windowLint[i].transform.localRotation=Quaternion.Euler(0,0,360*t+i*64);
                windowLint[i].color=new Color(1,.92f,1,.67f*Mathf.Sin(Mathf.PI*t));
            }
        }

        void ScrollWell()
        {
            float travel=roomY-5.5f, pan=roomX-WellMiddle;
            wellWindow.transform.localPosition=new Vector3(WellMiddle+.28f*pan,6.45f+travel*.18f,0);
            wellGuides.transform.localPosition=new Vector3(WellMiddle+.06f*pan,6.48f+travel*.04f,0);
            wellCables.transform.localPosition=new Vector3(WellMiddle-.08f*pan,7-travel*.11f,0);
            // The frame at the top right is open to the counterweight room.
            wellCables.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,pan));
            wellGuides.color=Color.Lerp(new Color(.49f,.43f,.66f),new Color(.92f,.92f,1),roomY/WellExit);
        }

        void PoseMofu(Sprite pose,int sign,Vector2 at,float tilt)
        {
            plume.SetFloat("_IdlePose",0);
            companion.sprite=pose;
            // Select the sharp character pass without bending the hand-drawn poses.
            plume.SetFloat("_PlumeStrength",.00001f);
            float scale=WellFrameWidth/pose.bounds.size.x;
            companion.transform.localScale=new Vector3(scale*sign,scale,1);
            PutMofu(at,tilt);
        }

        void DrawRescueRopes(float dt)
        {
            for(int i=0;i<3;i++)
            {
                bool overhead=i==2;
                bool cut=Rescued || (!overhead && threadCut[i]);
                float side=i==0?1:-1;
                var anchor=overhead?new Vector3(WellMiddle,13,0)
                    :new Vector3(i==0?WellLeft:WellLeft+WellWidth,SideThreadY+.45f,0);
                Vector3 end;
                if(!cut)
                {
                    var at=companion.transform.position;
                    lastEnd[i]=end=new Vector3(at.x-.27f,at.y+(overhead?.12f:-.09f),0);
                }
                else
                {
                    float age=cutAge[i]=Mathf.Min(PullbackTime+TailSettle,cutAge[i]+dt);
                    float pull=Mathf.Clamp01(age/PullbackTime);
                    float swing=Mathf.Sin(age*15)*Mathf.Exp(-4*age);
                    Vector3 rest=overhead?new Vector3(swing,-1.54f,0):new Vector3(side*(.21f+swing),-.66f,0);
                    end=Vector3.Lerp(lastEnd[i],anchor+rest,1-Mathf.Pow(1-pull,3));
                }
                ropes[i].sprite=cut && cutAge[i]>.18f?looseCord:tautCord;
                ropes[i].color=cut?Color.Lerp(Color.white,new Color(.37f,.36f,.58f),cutAge[i]/PullbackTime):Color.white;
                Span(boundThreads[i],anchor,end,.02f);
            }
        }

        void DrawBoundMofu()
        {
            float time=Mathf.Repeat(clock,2.6f);
            bool struggling=time<.56f || threadTug>0;
            float twitch=struggling?Mathf.Sin(clock*38)*.035f:0;
            int frame=struggling?1+(int)(clock*11)%3:0;
            var at=mofuAt+Vector2.right*twitch;
            float tilt=mofuSpeed.x*7+twitch*160;
            PoseMofu(caughtArt[frame],1,at,tilt);
            hover=at;
            hoverVelocity=Vector2.zero;
            mofuKnot.sprite=knotArt[Mathf.Min(knotHits,2)];
            mofuKnot.transform.localPosition=new Vector3(at.x,at.y,0);
            mofuKnot.transform.localRotation=Quaternion.Euler(0,0,tilt);
        }

        void DrawFreed()
        {
            float t=1-freedTime/FreedSeconds;
            // The last two coils spring apart from the knot, independently of the overhead line.
            float uncoil=Mathf.Clamp01(t*4.5f);
            for(int i=0;i<2;i++)
            {
                float side=i==0?-1:1;
                var loop=unravelling[i];
                loop.enabled=uncoil<1;
                loop.color=new Color(1,1,1,1-uncoil*uncoil);
                loop.transform.localPosition=new Vector3(mofuAt.x-.16f+side*.88f*uncoil,
                    mofuAt.y+uncoil*(2.05f-2.29f*uncoil),0);
                loop.transform.localRotation=Quaternion.Euler(0,0,side*uncoil*173);
            }
            float ease=Mathf.SmoothStep(0,1,t);
            float shake=Mathf.Sin(51*t)*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t*2));
            var lift=new Vector2(Mathf.Sin(t*Mathf.PI*2)*.84f+.047f*shake,Mathf.Sin(t*Mathf.PI)*1.5f);
            int pose=t<.12f?0:t<.41f?1:t<.63f?2:3;
            PoseMofu(escapeArt[pose],1,Vector2.Lerp(mofuAt,hover,ease)+lift,shake*14-12*Mathf.Sin(t*Mathf.PI*2));
        }

        void DrawCarry(float dt)
        {
            // Approach before lift takes over. Keep all visual anticipation outside the movement controller.
            const float catchSeconds=.14f, releaseSeconds=.22f;
            bool reaching=Rescued && holdingJump && !Player.Grounded && flightLeft>0 && recoil<=0 && Player.Velocity.y>0;
            float target=Flying?1:reaching?.58f:0;
            // Tiny steering corrections near a landing should not flip the plume across both ears.
            if(flightLean<.28f && target>0) gripDirection=facing;
            flightLean=Mathf.MoveTowards(flightLean,target,dt/(target>flightLean?catchSeconds:releaseSeconds));
            if(flightLean<=0) { beatTime=0; return; }
            if(Flying) beatTime+=dt;
            float reach=Mathf.SmoothStep(0,1,flightLean);
            var foot=Player.transform.position;
            const float earY=35, pawY=288, soleY=360;
            const float carryWidth=1.02f, unit=carryWidth/400;
            float pulse=Mathf.Sin(beatTime*11);
            float extension=7+6*pulse;
            float bodyY=foot.y+(soleY-200)*PixelsToMetres+.013f*pulse;
            // The paws overlap the ear fabric. Move Mofu by the exact amount the arms stretch.
            var held=new Vector2(foot.x,bodyY+(200-earY)*PixelsToMetres+(pawY+extension-200)*unit);
            var at=Vector2.Lerp(companion.transform.position,held,reach);
            if(swing>0 || flightLean<.28f)
            {
                PutMofu(at,0);
                return;
            }
            if(Flying || flightLean>.85f)
            {
                int pose=(int)(beatTime*8)%4;
                float scale=WellFrameWidth/carriedArt[pose].bounds.size.x;
                character.sprite=carriedArt[pose];
                character.flipX=gripDirection<0;
                character.transform.localScale=new Vector3(scale,scale,1);
                character.transform.position=new Vector3(foot.x,bodyY,-12);
            }
            companion.sortingOrder=2;
            var grip=liftArt[1];
            PoseMofu(grip,gripDirection,at,0);
            companion.transform.localScale*=carryWidth/WellFrameWidth;
            plume.SetVector("_PlumeHalfSize",new Vector4(grip.rect.width*.5f,grip.rect.height*.5f,0,0));
            plume.SetVector("_Grip",new Vector4(1,reach,extension,clock*7));
        }

        void DrawWell(float dt)
        {
            bool here=Room==WellRoom;
            foreach(var loop in unravelling) loop.enabled=false;
            companion.sortingOrder=0;
            foreach(var thread in boundThreads) thread.gameObject.SetActive(here);
            mofuKnot.enabled=here && !Rescued;
            if(!MofuPresent) return;
            if(!Rescued) DrawBoundMofu();
            else if(freedTime>0 && here) DrawFreed();
            if(here)
            {
                ScrollWell();
                MoveFreight(dt);
                DrawRescueRopes(dt);
            }
            DrawCarry(dt);
            const float spentGlow=.29f, caughtGlow=1.8f;
            aquaHalo.transform.localScale=haloSize*(Rescued?Mathf.Lerp(spentGlow,1,flightLeft/FlightSeconds):caughtGlow);
        }
    }
}
