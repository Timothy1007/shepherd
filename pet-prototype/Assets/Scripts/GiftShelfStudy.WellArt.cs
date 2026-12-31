using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float WellFrameWidth=240/WellPixels;
        // Route the line under the high ledge to the original reachable release knot.
        const float GuideHeight=2.95f, TieHeight=SideThreadY+.45f, TieInset=.45f;
        readonly SpriteRenderer[] bindings=new SpriteRenderer[3], releaseTies=new SpriteRenderer[2];
        SpriteRenderer guideLine, cocoonLining;
        const float PullbackTime=.36f, TailSettle=.48f;
        readonly Sprite[] knotArt=new Sprite[5];
        readonly float[] cutAge=new float[3];
        readonly Vector3[] lastEnd=new Vector3[3];
        readonly SpriteRenderer[] rescueCordTufts=new SpriteRenderer[3];
        readonly SpriteRenderer[] ropes=new SpriteRenderer[3];
        readonly SpriteRenderer[] unravelling=new SpriteRenderer[2];
        const float BraidScale=100f/WellPixels; // Sprite pixels per unit to 1080p artwork.
        SpriteRenderer wellWindow, wellGuides, wellCables;
        const float YarnSeconds=.39f;
        readonly SpriteRenderer[] yarnTips=new SpriteRenderer[4];
        float yarnAge;
        Vector2 yarnOrigin;
        SpriteRenderer bellyThread;

        void PaintWell()
        {
            Sprite Sheet(string name) => Cut(Resources.Load<Texture2D>("Cozy/"+name),0,0,1,1);
            wellWindow=Piece(Sheet("WellWindow"),1,-58,WellMiddle,6.6f,16.5f,22,Color.white);
            wellGuides=WellPanel("Runway",-48,WellMiddle,RunwayCentre);
            wellCables=Piece(Sheet("WellCables"),1,9,WellMiddle,7,12,20.48f,Color.white);
            wellWindow.sharedMaterial=wellCables.sharedMaterial=haze;

            var wool=Resources.Load<Texture2D>("Cozy/WellStudyKnots");
            for(int i=0;i<knotArt.Length;i++) knotArt[i]=Cut(wool,i/5f,0,1f/5,1);
            cocoonLining=WellPanel("Lining",-2,WellMiddle,BoundHeight);
            var braid=Sheet("WellStudyTwist");
            var binding=Sheet("WellStudyBinding");
            var tie=Sheet("WellStudyTie");
            guideLine=Piece(braid,1,-4,WellLeft+TieInset,(GuideHeight+TieHeight)/2,1,1,Color.white,90);
            guideLine.drawMode=SpriteDrawMode.Tiled;
            guideLine.transform.localScale=Vector3.one*BraidScale;
            guideLine.size=new Vector2((GuideHeight-TieHeight)/BraidScale,braid.bounds.size.y);
            var rig=Resources.Load<Texture2D>("Cozy/WellRigging");
            var tuft=Sheet("WellStudyTuft");
            var wrap=Sheet("WellStudyWrap");
            var lug=Cut(rig,.59375f,0,.1875f,.5f);
            var loops=Sheet("WellStudyLoop");
            for(int i=0;i<yarnTips.Length;i++)
            {
                yarnTips[i]=Piece(loops,1,4,WellMiddle,0,.14f,.22f,Color.white);
                yarnTips[i].enabled=false;
            }
            bellyThread=Piece(wrap,1,2,WellMiddle,0,.42f,.21f,Color.white);
            for(int i=0;i<2;i++)
            {
                float x=i==0?WellLeft+TieInset:WellLeft+WellWidth;
                Piece(lug,1,-10,x,i==0?GuideHeight:TieHeight,.55f,.73f,Color.white).flipX=i==1;
                releaseTies[i]=Piece(tie,1,-1,i==0?x:x-TieInset,TieHeight,96/WellPixels,96/WellPixels,Color.white);
                unravelling[i]=Piece(loops,1,2,WellMiddle,0,.45f,.52f,Color.white);
            }
            for(int i=0;i<3;i++)
            {
                ropes[i]=Piece(braid,1,-3,WellMiddle,0,1,1,Color.white);
                ropes[i].drawMode=SpriteDrawMode.Tiled;
                ropes[i].tileMode=SpriteTileMode.Continuous;
                ropes[i].transform.localScale=Vector3.one*BraidScale;
                boundThreads[i]=ropes[i].transform;
                bindings[i]=Piece(binding,1,-2,WellMiddle,0,86/WellPixels,102/WellPixels,Color.white);
                rescueCordTufts[i]=Piece(tuft,1,-2,WellMiddle,0,84/WellPixels,54/WellPixels,Color.white);
                rescueCordTufts[i].transform.SetParent(boundThreads[i],false);
                rescueCordTufts[i].transform.localScale=Vector3.one;
                rescueCordTufts[i].enabled=false;
            }
            mofuKnot=Piece(knotArt[0],1,2,WellMiddle,0,WellFrameWidth,WellFrameWidth,Color.white);
        }

        readonly SpriteRenderer[] sheaves=new SpriteRenderer[2], windowLint=new SpriteRenderer[13];
        Transform tornCable;
        float shaftClock, sheaveTurn;
        const float SheaveSeconds=1.65f; // Let the first ascent bring the coasting wheels into view.

        const float WellPixels=1080f/SideHeight;
        // Coordinates are measured downwards from the lintel of the shaft (row 0 at 16.25 metres).
        const float RunwayCentre=(2808-980)/WellPixels, DockCentre=WellExit+20/WellPixels;
        Transform foldedApron, tornApron, upperShawl;

        SpriteRenderer WellPanel(string key,int order,float x,float y)
        {
            var art=Resources.Load<Texture2D>("Cozy/WellStudy"+key);
            return Piece(Cut(art,0,0,1,1),1,order,x,y,art.width/WellPixels,art.height/WellPixels,Color.white);
        }

        Transform HangApron(string key,float x,float y)
        {
            var pivot=Group("Rescue "+key,x,y);
            var cloth=WellPanel(key,-11,0,0);
            cloth.transform.SetParent(pivot,false);
            cloth.transform.localPosition=Vector3.down*(cloth.sprite.rect.height*.5f/WellPixels);
            return pivot;
        }

        void DressFreight()
        {
            // Only the wood has a lit, horizontal edge. Loose parcels stay in the recessed scenery.
            const float bayCentre=(896-480)/WellPixels;
            WellPanel("Hall",-39,WellMiddle,bayCentre);
            WellPanel("Parcels",-32,WellMiddle,bayCentre);
            WellPanel("Oak",-15,WellMiddle,bayCentre);
            WellPanel("Rim",10,WellMiddle,bayCentre);
            foldedApron=HangApron("Fold",WellMiddle-376/WellPixels,.6f+23/WellPixels);
            tornApron=HangApron("Fray",WellMiddle+94/WellPixels,4.9f-19/WellPixels);
            WellPanel("Steps",-16,WellMiddle,RunwayCentre);
            upperShawl=HangApron("Shawl",WellMiddle-594/WellPixels,7.6f+24/WellPixels);
            float dockX=WellLeft+WellWidth+456/WellPixels;
            WellPanel("Dispatch",-32,dockX,DockCentre);
            WellPanel("Dock",-15,dockX,DockCentre);
            var arch=StudioCut(522,0,528,625);
            Piece(arch,1,-13,WellLeft+.04f,.84f,1.36f,1.81f,Color.white).flipX=true;
            Piece(glint,1,-12,WellLeft+.05f,.64f,1.44f,2.25f,new Color(.76f,.52f,1,.48f)).sharedMaterial=haze;
            Piece(arch,1,-22,WellLeft+12.52f,WellExit+1.41f,2.03f,2.97f,new Color(1,.81f,.73f));
            Piece(glint,1,-21,WellLeft+12.6f,WellExit+.93f,2.6f,3.8f,new Color(1,.59f,.23f,.54f)).sharedMaterial=haze;


            for(int i=0;i<2;i++) sheaves[i]=WellPanel(i==0?"Drive":"Sheave",-47,WellMiddle,13);
            tornCable=Group("Frayed hoist line",WellLeft+7.83f,12.96f);
            var cable=WellPanel("Hawser",-46,0,0);
            cable.transform.SetParent(tornCable,false);
            cable.transform.localPosition=new Vector3(55,-280,0)/WellPixels;
            var tuft=Cut(Resources.Load<Texture2D>("Cozy/WellFreight"),1180f/1600,365f/1600,96f/1600,70f/1600);
            for(int i=0;i<windowLint.Length;i++)
            {
                float size=.049f+.022f*(i%4);
                windowLint[i]=Piece(tuft,1,-51,WellMiddle,11,size,size*.72f,new Color(1,.92f,1,.49f));
            }
        }

        void MoveFreight(float dt)
        {
            shaftClock+=dt;
            foldedApron.localRotation=Quaternion.Euler(0,0,2*AirAt(foldedApron.position.x,foldedApron.position.y));
            tornApron.localRotation=Quaternion.Euler(0,0,7*AirAt(tornApron.position.x,tornApron.position.y));
            upperShawl.localRotation=Quaternion.Euler(0,0,3*AirAt(upperShawl.position.x,upperShawl.position.y));
            if(!Rescued) sheaveTurn=0;
            else if(roomY>5 || sheaveTurn>0) sheaveTurn=Mathf.Min(1,sheaveTurn+dt/SheaveSeconds);
            float angle=180*Mathf.SmoothStep(0,1,sheaveTurn);
            for(int i=0;i<2;i++)
            {
                var wheel=sheaves[i];
                wheel.transform.localPosition=wellGuides.transform.localPosition+
                    new Vector3(i==0?-2.53f:2.53f,(i==0?13.13f:12.7f)-RunwayCentre,0);
                wheel.transform.localRotation=Quaternion.Euler(0,0,i==0?-8-angle:16+angle);
                wheel.color=wellGuides.color;
            }
            tornCable.localPosition=sheaves[1].transform.localPosition+new Vector3(.94f,-.12f,0);
            tornCable.localRotation=Quaternion.Euler(0,0,4*AirAt(tornCable.position.x,tornCable.position.y));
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
            wellGuides.transform.localPosition=new Vector3(WellMiddle+.06f*pan,RunwayCentre+travel*.04f,0);
            wellCables.transform.localPosition=new Vector3(WellMiddle-.08f*pan,7-travel*.11f,0);
            // The frame at the top right is open to the counterweight room.
            wellCables.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,pan));
            wellGuides.color=Color.Lerp(new Color(.49f,.43f,.66f),new Color(.92f,.92f,1),roomY/WellExit);
        }

        void PoseMofu(Sprite pose,int sign,Vector2 at,float tilt,float width=PoseWidth)
        {
            plume.SetFloat("_IdlePose",0);
            companion.sprite=pose;
            // Select the sharp character pass without bending the hand-drawn poses.
            plume.SetFloat("_PlumeStrength",.00001f);
            float scale=width/pose.bounds.size.x;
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
                // Keep the cut cord on the crossbeam pin as the guides scroll past the exit.
                const float pinHeight=13.42f;
                var anchor=overhead?wellGuides.transform.localPosition+Vector3.up*(pinHeight-RunwayCentre)
                    :new Vector3(i==0?WellLeft+TieInset:WellLeft+WellWidth,i==0?GuideHeight:TieHeight,0);
                Vector3 end;
                if(!cut)
                {
                    var at=mofuAt;
                    lastEnd[i]=end=new Vector3(at.x-.04f,at.y+(overhead?.12f:-.09f),0);
                }
                else
                {
                    float age=cutAge[i]=Mathf.Min(PullbackTime+TailSettle,cutAge[i]+dt);
                    float pull=Mathf.Clamp01(age/PullbackTime);
                    float swing=Mathf.Sin(age*15)*Mathf.Exp(-4*age);
                    swing+=pull*.045f*AirAt(anchor.x,anchor.y);
                    Vector3 rest=overhead?new Vector3(swing,-1.54f,0):new Vector3(side*(.21f+swing),-.66f,0);
                    end=Vector3.Lerp(lastEnd[i],anchor+rest,1-Mathf.Pow(1-pull,3));
                }
                var delta=end-anchor;
                boundThreads[i].localPosition=(anchor+end)*.5f;
                boundThreads[i].localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg);
                // Crop the final repeat so the yarn pitch survives the recoil.
                ropes[i].size=new Vector2(delta.magnitude/BraidScale,ropes[i].sprite.bounds.size.y);
                var band=bindings[i];
                band.enabled=!cut;
                band.transform.localPosition=Vector3.Lerp(anchor,end,overhead?.885f:i==0?.32f:.41f);
                float breeze=AirAt(band.transform.position.x,band.transform.position.y);
                band.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg+(i==1?180:0)+4*breeze);
                rescueCordTufts[i].enabled=cut;
                rescueCordTufts[i].transform.localPosition=Vector3.right*ropes[i].size.x*.5f;
                rescueCordTufts[i].color=ropes[i].color=cut?Color.Lerp(Color.white,new Color(.37f,.36f,.58f),cutAge[i]/PullbackTime):Color.white;

            }
        }

        void DrawBoundMofu()
        {
            float time=Mathf.Repeat(clock,2.6f);
            bool struggling=time<.56f || threadTug>0;
            float twitch=struggling?Mathf.Sin(clock*38)*.035f:0;
            var at=mofuAt+Vector2.right*twitch;
            float tilt=mofuSpeed.x*7+twitch*160;
            // The pose sheet faces left. Keep the belly at the knot through both crops.
            var offset=struggling?new Vector2(-.205f,.08f):new Vector2(-.14f,.08f);
            if(!threadCut[0] && !threadCut[1]) offset.y+=.09f; // Keep the eyes above the crossing ply.
            PoseMofu(struggling?closedBody:worriedBody,-1,at+offset,tilt);
            hover=at;
            hoverVelocity=Vector2.zero;
            int open=(threadCut[0]?1:0)+(threadCut[1]?1:0);
            mofuKnot.sprite=knotArt[Mathf.Min(open+knotHits,knotArt.Length-1)];
            mofuKnot.transform.localPosition=new Vector3(at.x+.012f,at.y+.048f,0);
            cocoonLining.transform.localPosition=mofuKnot.transform.localPosition;
            mofuKnot.transform.localRotation=Quaternion.Euler(0,0,tilt);
            bellyThread.transform.localPosition=new Vector3(at.x-.01f,at.y-.081f,0);
            bellyThread.transform.localRotation=Quaternion.Euler(0,0,tilt+13);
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
            Vector2 destination=companion.transform.position;
            var at=Vector2.Lerp(mofuAt,destination,ease)+lift;
            if(t<.18f) PoseMofu(closedBody,-1,at+new Vector2(-.2f,.08f),shake*14);
            else if(t<.52f) PoseMofu(risingBody,-1,at+new Vector2(-.12f,.04f),shake*8);
            else if(t<.76f) PoseMofu(happyBody,-1,at+new Vector2(-.12f,.02f),shake*5);
            else if(t<.96f && plumeFacing>0)
            {
                // Turn towards the following side while descending. The final frames already use the live follow pose.
                float turn=Mathf.InverseLerp(.76f,.96f,t);
                int frame=Mathf.Clamp((int)(4*(1-Mathf.Abs(turn*2-1))),0,3);
                int sign=turn<.5f?-1:1;
                float offset=Mathf.Lerp(-.12f,-.13f,turn)+sign*.14f;
                PoseMofu(motionArt[8+frame],sign,at+new Vector2(offset,.04f*(1-turn)),0,.845f);
            }
            else PutMofu(at,0);
        }

        void TossYarn(Vector2 at)
        {
            yarnOrigin=at;
            yarnAge=0;
        }

        void DrawYarnTips(float dt,bool here)
        {
            yarnAge=Mathf.Min(YarnSeconds,yarnAge+dt);
            float t=yarnAge/YarnSeconds;
            for(int i=0;i<yarnTips.Length;i++)
            {
                var tip=yarnTips[i];
                tip.enabled=here && t<1;
                if(!tip.enabled) continue;
                float side=i%2==0?1:-1;
                tip.transform.localPosition=yarnOrigin+new Vector2(side*(.13f+t*(.44f+i*.12f)),t*(1-t)*(1.5f+.5f*i)-.29f*t);
                tip.transform.localRotation=Quaternion.Euler(0,0,side*(i*85+t*260));
                tip.color=new Color(1,.89f,1,1-t*t);
            }
        }

        void DrawWell(float dt)
        {
            bool here=Room==WellRoom;
            foreach(var loop in unravelling) loop.enabled=false;
            companion.sortingOrder=0;
            foreach(var thread in boundThreads) thread.gameObject.SetActive(here);
            foreach(var band in bindings) band.enabled=false;
            for(int i=0;i<2;i++) releaseTies[i].enabled=here && !Rescued && !threadCut[i];
            guideLine.enabled=releaseTies[0].enabled;
            mofuKnot.enabled=here && !Rescued;
            cocoonLining.enabled=mofuKnot.enabled && !(threadCut[0] && threadCut[1]);
            bellyThread.enabled=mofuKnot.enabled && threadCut[0] && threadCut[1] && knotHits<2;
            DrawYarnTips(dt,here);
            tailRenderer.enabled=false;
            if(!MofuPresent) return;
            if(!Rescued) DrawBoundMofu();
            else if(freedTime>0 && here) DrawFreed();
            if(here)
            {
                ScrollWell();
                MoveFreight(dt);
                DrawRescueRopes(dt);
            }
            if(Rescued && freedTime<=0) DrawCarry(dt);
            SwingTail(dt);
            const float spentGlow=.29f, caughtGlow=1.8f;
            aquaHalo.transform.localScale=haloSize*(Rescued?Mathf.Lerp(spentGlow,1,flightLeft/FlightSeconds):caughtGlow);
        }
    }
}
