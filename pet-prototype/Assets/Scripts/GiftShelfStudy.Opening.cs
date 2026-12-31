using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // 01-A, greybox trial reached with F3: a gift falls from the wall, the player opens it from inside, and a short
    // quiet room leads to the hole above the packing room. The camera moves once, straight down with the box.
    // Two things have to carry this in 2D: how small the box is, and the dark that opens up when the hero comes out.
    // Design: docs/design/TOY_SIDE_OPENING.md
    public sealed partial class GiftShelfStudy
    {
        enum OpeningPhase { Shot, Boxed, Out }

        public const int BoxRoom=8;
        // Past the F4 room, which is wider than one 32 m lane.
        public const float BoxLeft=320, BoxRoomWidth=36;
        const float GiftX=5.6f, GiftShelfY=12.4f;
        const float GiftWidth=1.2f, GiftBody=.55f, GiftLid=.58f;
        const float LowStep=.5f, HighStep=1.05f, HoleLeft=32.6f, HoleRight=34.8f, HoleExit=-2.6f;
        // A gap to hop over that can also be walked out of, then a taller stack before the last dark stretch.
        const float DipLeft=20.8f, DipRight=22.3f, DipFloor=-.6f, EmptyGiftX=17.6f, ShelvesThinFrom=13;

        // Seconds from the start of the shot.
        const float TrembleAt=2.1f, FallAt=4, FallSeconds=1.25f, BounceSeconds=.75f, ShotSeconds=6.4f;
        const float CameraFallSeconds=1.35f, WallView=8.8f;
        const float LandAt=FallAt+FallSeconds;

        public const int GiftPresses=4;
        const float PressGap=.3f, RustleEvery=2.6f, StepOutSeconds=.5f, LidSeconds=1.1f, OpenSeconds=.9f;

        OpeningPhase openingPhase;
        float shotTime, pressTime, rustleTime, outTime;
        int presses;
        bool landedSound, walkedOut, jumpedOut;
        Transform gift, giftLid;
        SpriteRenderer giftBodyArt, giftLidArt, giftCotton, slotLight, beam, darkness;
        Material openingRay;
        readonly SpriteRenderer[] burst=new SpriteRenderer[14];
        readonly List<SpriteRenderer> openingMotes=new List<SpriteRenderer>();
        readonly List<Transform> nearShelves=new List<Transform>();
        readonly List<Texture2D> openingArt=new List<Texture2D>();

        bool Boxed => Room==BoxRoom && openingPhase!=OpeningPhase.Out;
        public bool OpeningFree => Room==BoxRoom && openingPhase==OpeningPhase.Out;

        void BuildOpening()
        {
            var props=Resources.Load<Texture2D>("Cozy/DispatchProps");
            var rack=Cut(props,.036f,.008f,.436f,.488f);
            var pile=Cut(props,.02f,.545f,.46f,.44f);
            var wraps=Resources.Load<Texture2D>("Cozy/PackingParcels");
            float middle=BoxLeft+BoxRoomWidth*.5f;
            Rail(middle,8,BoxRoomWidth+30,46,new Color(.07f,.052f,.13f),-80);
            for(int y=0;y<6;y++)
            for(int x=-1;x<12;x++)
                Piece(rack,1,-70,BoxLeft+x*3.5f+.6f,1.9f+y*3.9f,3.5f,3.9f,y==0?new Color(.2f,.18f,.34f):new Color(.42f,.38f,.62f)).flipX=(x+y)%2!=0;

            var random=new System.Random(71);
            for(int row=1;row<=5;row++)
            {
                float top=row*GiftShelfY/4;
                Rail(middle,top-.12f,BoxRoomWidth+14,.24f,Ink,-41);
                Rail(middle,top-.02f,BoxRoomWidth+14,.05f,new Color(.36f,.3f,.55f),-40);
                float x=BoxLeft-4;
                while(x<BoxLeft+BoxRoomWidth+4)
                {
                    float width=.95f+.95f*(float)random.NextDouble();
                    float centre=x+width*.5f;
                    x+=width+.1f;
                    // One small place is kept free for the hero's box.
                    if(row==4 && centre+width*.5f>BoxLeft+GiftX-.75f && centre-width*.5f<BoxLeft+GiftX+.75f) continue;
                    // Shelves empty out towards the hole, so the walk itself gets lonelier.
                    float thin=Mathf.InverseLerp(BoxLeft+ShelvesThinFrom,BoxLeft+HoleLeft,centre);
                    if(row<=2 && random.NextDouble()<thin) continue;
                    // The shelf above the quiet room stays back, so the hero is the brightest thing there.
                    float shade=row==4?.74f:row==1?.24f:.5f;
                    OnSurface(parcels[random.Next(4)],-39,centre,top,width,width*(.85f+.45f*(float)random.NextDouble()),
                        new Color(shade*.86f,shade*.78f,shade));
                }
            }
            // The wall is thin here: the empty place glows once the box has left it.
            slotLight=Piece(glint,1,-38,BoxLeft+GiftX,GiftShelfY+.5f,1.36f,1,Color.white);
            openingRay=new Material(Resources.Load<Shader>("Cozy/OpeningLight"));
            // Added over the dark, so it reads as light in dusty air and not as a painted column.
            beam=Piece(glint,1,61,BoxLeft+GiftX,(GiftShelfY+.75f)*.5f,5.6f,GiftShelfY+.75f,Color.white);
            beam.sharedMaterial=openingRay;

            Floor(BoxLeft-1,BoxLeft+DipLeft,0);
            Floor(BoxLeft+DipLeft,BoxLeft+DipRight,DipFloor);
            Floor(BoxLeft+DipRight,BoxLeft+HoleLeft,0);
            Floor(BoxLeft+HoleRight,BoxLeft+BoxRoomWidth+1,0);
            Solid("Opening left",BoxLeft-.3f,4,.6f,10);
            Solid("Opening right",BoxLeft+HoleRight+.4f,4,.6f,10);
            // A little cold light from below says where to go next.
            var cold=Shine(BoxLeft+(HoleLeft+HoleRight)*.5f,-.6f,Color.white,2.8f);
            cold.color=new Color(.4f,.5f,.85f,.3f);
            StepBlock(8.9f,10.5f,LowStep,2);
            StepBlock(10.5f,12.5f,HighStep,0);
            StepBlock(24.6f,26.2f,.65f,0);
            StepBlock(26.2f,28.4f,1.3f,2);
            // Someone else got out before. Never explained here.
            float empty=BoxLeft+EmptyGiftX;
            var faded=new Color(.5f,.47f,.6f);
            Piece(Cut(wraps,.546f,.292f,.43f,.208f),1,-9,empty,GiftBody*.5f,GiftWidth,GiftBody,faded).transform.localScale*=.98f;
            Piece(Cut(wraps,.032f,.071f,.478f,.222f),1,-8,empty+1.15f,.22f,GiftWidth,GiftLid,faded,-158);
            OnSurface(pile,-12,BoxLeft+1.7f,0,2.5f,2.4f,new Color(.66f,.6f,.82f));
            OnSurface(pile,-12,BoxLeft+14.4f,0,1.7f,1.6f,new Color(.6f,.55f,.78f)).flipX=true;
            OnSurface(pile,-12,BoxLeft+30.3f,0,1.5f,1.4f,new Color(.4f,.37f,.55f));

            gift=Group("Hero's gift",BoxLeft+GiftX,GiftShelfY);
            giftBodyArt=Piece(Cut(wraps,.032f,.292f,.478f,.208f),1,3,0,GiftBody*.5f,GiftWidth,GiftBody,Color.white);
            giftBodyArt.transform.SetParent(gift,false);
            giftCotton=Piece(looseTuft,1,2,0,GiftBody,.86f,.3f,Color.white);
            giftCotton.transform.SetParent(gift,false);
            giftLid=new GameObject("Lid").transform;
            giftLid.SetParent(gift,false);
            giftLidArt=Piece(Cut(wraps,.032f,.071f,.478f,.222f),1,4,0,GiftLid*.5f-.02f,GiftWidth,GiftLid,Color.white);
            giftLidArt.transform.SetParent(giftLid,false);
            for(int i=0;i<burst.Length;i++) burst[i]=Piece(looseTuft,1,5,0,0,.34f,.24f,Color.white);

            // Close boards pass faster than the wall during the fall, which gives the drop its height.
            foreach(var at in new[]{new Vector2(-1.2f,15.5f),new Vector2(12.6f,10.2f),new Vector2(-1.6f,6.4f)})
            {
                var board=Group("Near shelf",0,0);
                Rail(0,0,6.4f,.5f,new Color(.02f,.014f,.045f),40,board);
                Rail(at.x>5?-2.6f:2.6f,-.7f,.3f,1.5f,new Color(.02f,.014f,.045f),40,board);
                board.localPosition=at;
                nearShelves.Add(board);
            }
            for(int i=0;i<18;i++)
                openingMotes.Add(Piece(softSpeck,1,-4,0,0,.05f+.03f*(i%3),.05f+.03f*(i%3),new Color(.9f,.9f,1,.6f)));
            darkness=Piece(Cut(DarkTexture(),0,0,1,1),1,60,0,0,52,52,Color.white);

            void StepBlock(float from,float to,float height,int art)
            {
                float x=BoxLeft+(from+to)*.5f;
                Solid("Fallen box",x,height*.5f,to-from,height);
                // Only the box itself is stood on, so the drawing is cropped below its bow.
                var drawn=art==2 ? Cut(wraps,.035f,.79f,.49f,.177f) : Cut(wraps,.032f,.292f,.478f,.208f);
                OnSurface(drawn,-14,x,0,to-from,height+.02f,new Color(.72f,.66f,.84f));
                Rail(x,height-.02f,to-from,.04f,Rim,-13);
            }
        }

        Texture2D OpeningTexture(int size,System.Func<float,float,float> alpha,Color tint)
        {
            var art=new Texture2D(size,size,TextureFormat.RGBA32,false) { name="Opening light", wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color[size*size];
            for(int i=0;i<pixels.Length;i++)
            {
                tint.a=Mathf.Clamp01(alpha((i%size+.5f)/size*2-1,(i/size+.5f)/size*2-1));
                pixels[i]=tint;
            }
            art.SetPixels(pixels);
            art.Apply();
            openingArt.Add(art);
            return art;
        }

        // Clear in the middle, nearly black outside. The quad is 52 m, so one metre is about .04 here.
        Texture2D DarkTexture() => OpeningTexture(512,(x,y) =>
            .93f*Mathf.SmoothStep(0,1,(new Vector2(x,y).magnitude-.03f)/.2f),new Color(.018f,.012f,.045f));

        void ReleaseOpening()
        {
            foreach(var art in openingArt) if(art) Destroy(art);
            if(openingRay) Destroy(openingRay);
            ReleaseRoomLight();
            ReleaseWeb();
            Shader.SetGlobalFloat(MillDark,0);
        }

        /// <summary>Test entry: the opening from its first frame. The save is not touched.</summary>
        public void EnterOpening()
        {
            Wide=false;
            ResetSide();
            enteringChute=false;
            EnterRoom(BoxRoom);
            PlaceAt(BoxLeft+GiftX,0,1);
            caption=0;
            openingPhase=OpeningPhase.Shot;
            shotTime=pressTime=rustleTime=outTime=0;
            presses=0;
            landedSound=walkedOut=jumpedOut=false;
        }

        void StepOpening(SideInput input,float dt)
        {
            pressTime+=dt;
            if(openingPhase==OpeningPhase.Shot)
            {
                shotTime+=dt;
                if(shotTime>=LandAt && !landedSound)
                {
                    landedSound=true;
                    Route.Feedback(FactorySound.Wood);
                }
                // Anyone who has seen it can press a key to go straight to the box on the floor.
                bool skipped=shotTime>.6f && (input.Jump || input.Use);
                if(skipped) shotTime=ShotSeconds;
                if(shotTime<ShotSeconds) return;
                openingPhase=OpeningPhase.Boxed;
                rustleTime=RustleEvery-.5f;
                return;
            }
            if(openingPhase==OpeningPhase.Boxed)
            {
                rustleTime+=dt;
                if(!input.Use || pressTime<PressGap) return;
                presses++;
                pressTime=rustleTime=0;
                Route.Feedback(presses<GiftPresses?FactorySound.Cloth:FactorySound.Success);
                if(presses<GiftPresses) return;
                openingPhase=OpeningPhase.Out;
                PlaceAt(BoxLeft+GiftX,.3f,1);
                Player.SpringLaunch(1);
                return;
            }
            outTime+=dt;
            bool stepping=outTime<StepOutSeconds;
            if(stepping) input=new SideInput(.55f,0,false,false);
            if(input.X!=0) facing=input.X>0?1:-1;
            Player.Step(dt,Vector3.right*input.X,input.Jump,SideSpeed);
            var foot=Player.transform.position;
            walkedOut|=foot.x>BoxLeft+GiftX+2;
            jumpedOut|=Player.Grounded && foot.y>LowStep-.1f;
            // The next room begins black and in mid-fall, so the drop continues there.
            if(foot.y>=HoleExit) return;
            ResetSide();
            // Otherwise Travel still holds this room as the destination and fades straight back.
            destination=Room;
        }

        // Slow to start like the box itself, and down in time to see it land.
        float CameraDrop() => Mathf.SmoothStep(0,1,Mathf.Pow(Mathf.Clamp01((shotTime-FallAt)/CameraFallSeconds),1.5f));

        float OpeningView() => openingPhase==OpeningPhase.Shot
            ? Mathf.Lerp(WallView,SideHeight,CameraDrop()) : SideHeight;

        void OpeningCamera(ref Vector3 focus,float dt,float half)
        {
            float left=BoxLeft+half-.6f, right=BoxLeft+BoxRoomWidth-half;
            float x=Mathf.Clamp(OpeningFree?Player.transform.position.x+preview:BoxLeft+GiftX,left,right);
            if(!OpeningFree) roomX=x;
            else roomX=Mathf.Lerp(roomX,x,1-Mathf.Exp(-5*dt));
            focus.x=roomX;
            focus.y=CameraRise;
            if(openingPhase!=OpeningPhase.Shot) return;
            // Starts a little high and settles on the box, then goes down once.
            float settle=GiftShelfY+.75f+1.5f*(1-Mathf.SmoothStep(0,1,shotTime/2));
            focus.y=Mathf.Lerp(settle,CameraRise,CameraDrop());
        }

        void DrawOpening(float dt,Vector3 focus)
        {
            bool here=Room==BoxRoom;
            // It is as wide as the packing room and starts at the origin, so it must be off everywhere else.
            darkness.enabled=here;
            foreach(var puff in burst) puff.enabled=false;
            if(!here) return;
            bool shot=openingPhase==OpeningPhase.Shot, boxed=openingPhase==OpeningPhase.Boxed;
            float height=0, turn=0, squash=0, shake=0;
            if(shot) FallingGift(out height,out turn,out squash,out shake);
            float knock=boxed || !shot?Mathf.Exp(-pressTime*7)*Mathf.Sin(pressTime*38):0;
            if(presses==0) knock=0;
            float rustle=boxed && rustleTime>RustleEvery?rustleTime-RustleEvery:-1;
            if(rustle>.45f) rustleTime=0;
            if(rustle>=0) knock+=.35f*Mathf.Sin(rustle*42)*(1-rustle/.45f);
            gift.localPosition=new Vector3(BoxLeft+GiftX+shake+.035f*knock,height,0);
            gift.localRotation=Quaternion.Euler(0,0,turn+6*knock*(presses<GiftPresses?1:.4f));
            gift.localScale=new Vector3(1+.22f*squash,1-.26f*squash,1);
            DrawLid(boxed,knock);
            // It stands behind the hero as soon as the hero is over the rim.
            bool behind=OpeningFree && (outTime>.14f);
            giftBodyArt.sortingOrder=behind?-8:3;
            giftCotton.sortingOrder=behind?-9:2;
            giftCotton.enabled=!shot && presses>=2;
            DrawPeek();

            float gone=shot?Mathf.SmoothStep(0,1,(shotTime-FallAt)/.7f):1;
            slotLight.enabled=beam.enabled=gone>0;
            slotLight.color=new Color(.62f,.6f,.8f,.7f*gone);
            beam.color=new Color(1,1,1,gone*(.9f+.1f*Mathf.Sin(clock*1.3f)));
            for(int i=0;i<openingMotes.Count;i++)
            {
                float t=Mathf.Repeat(clock*(.05f+.012f*(i%4))+i*.377f,1);
                var mote=openingMotes[i];
                mote.transform.localPosition=new Vector3(BoxLeft+GiftX+1.1f*Mathf.Sin(i*2.4f+clock*.4f),(1-t)*6.5f,0);
                mote.color=new Color(.9f,.9f,1,.6f*gone*Mathf.Sin(t*Mathf.PI));
            }
            for(int i=0;i<nearShelves.Count;i++)
            {
                nearShelves[i].gameObject.SetActive(shot);
                float home=i==0?15.5f:i==1?10.2f:6.4f;
                nearShelves[i].localPosition=new Vector3(BoxLeft+(i==1?12.6f:-1.2f),home+(home-focus.y)*.6f,0);
            }
            DrawDarkness(focus,height);
            if(OpeningFree) DrawBurst();
        }

        // Trembles three times, tips over the edge, turns once on the way down and settles flat.
        void FallingGift(out float height,out float turn,out float squash,out float shake)
        {
            float t=shotTime;
            height=GiftShelfY;
            turn=squash=shake=0;
            if(t<FallAt)
            {
                float each=(t-TrembleAt)/.62f;
                if(each<0 || each>=3) return;
                float beat=each%1;
                float strength=(1+(int)each)/3f*Mathf.Clamp01(1-beat*1.6f);
                turn=5*strength*Mathf.Sin(beat*44);
                shake=.05f*strength*Mathf.Sin(beat*37);
                return;
            }
            float fall=(t-FallAt)/FallSeconds;
            if(fall<1)
            {
                // Hangs for a moment before gravity takes over.
                height=GiftShelfY*(1-fall*fall*fall*(1.35f-.35f*fall));
                turn=-360*Mathf.SmoothStep(0,1,fall);
                return;
            }
            float after=t-LandAt;
            float bounce=after/BounceSeconds;
            height=bounce<1?.62f*(1-bounce)*Mathf.Abs(Mathf.Sin(bounce*Mathf.PI*2)):0;
            turn=bounce<1?9*(1-bounce)*Mathf.Sin(bounce*Mathf.PI*2):0;
            squash=Mathf.Exp(-after*11);
        }

        void DrawLid(bool boxed,float knock)
        {
            float open=presses>=3?1:presses==2?.5f:0;
            float ease=1-Mathf.Exp(-pressTime*9);
            if(!OpeningFree)
            {
                float before=presses>=3?.5f:0;
                float amount=boxed?Mathf.Lerp(before,open,ease):0;
                giftLid.localPosition=new Vector3(.1f*amount,GiftBody-.04f+.36f*amount+.05f*Mathf.Abs(knock),0);
                giftLid.localRotation=Quaternion.Euler(0,0,-24*amount+5*knock);
                return;
            }
            // Thrown clear to the left, where it stays as a small landmark.
            float t=Mathf.Min(1,outTime/LidSeconds);
            giftLid.localPosition=new Vector3(-1.75f*t,Mathf.Lerp(GiftBody+.3f,.02f,t)+5.6f*t*(1-t),0);
            giftLid.localRotation=Quaternion.Euler(0,0,Mathf.Lerp(-24,372,t));
            giftLidArt.sortingOrder=t<1?4:-7;
        }

        // First only the ears, then the face. The hero is drawn behind the front of the box.
        void DrawPeek()
        {
            bool free=OpeningFree;
            character.enabled=free || (openingPhase==OpeningPhase.Boxed && presses>=2);
            pinkHalo.enabled=character.enabled;
            if(free) { giftLidArt.enabled=true; return; }
            giftLidArt.sortingOrder=4;
            if(!character.enabled) return;
            float from=presses==2?.5f:.8f, to=presses==2?.8f:1.12f;
            float tall=Mathf.Lerp(from,to,1-Mathf.Exp(-pressTime*8));
            var body=character.transform;
            float ground=Player.transform.position.y;
            body.position=new Vector3(BoxLeft+GiftX,ground+(body.position.y-ground)*tall,body.position.z);
            body.localScale=Vector3.Scale(body.localScale,new Vector3(.94f,tall,1));
        }

        // The room is only as bright as what is in it: the beam at first, then the hero.
        void DrawDarkness(Vector3 focus,float giftHeight)
        {
            bool shot=openingPhase==OpeningPhase.Shot;
            Vector2 centre=new Vector2(BoxLeft+GiftX,shot?Mathf.Min(giftHeight,focus.y+1)+.5f:.7f);
            float size=shot?Mathf.Lerp(1.5f,.62f,Mathf.SmoothStep(0,1,(shotTime-FallAt)/1.6f)):.62f+.05f*presses;
            if(OpeningFree)
            {
                var foot=Player.transform.position;
                float open=Mathf.SmoothStep(0,1,outTime/OpenSeconds);
                centre=Vector2.Lerp(centre,new Vector2(foot.x,foot.y+.9f),open);
                size=Mathf.Lerp(.77f,1.25f,open);
                // Falling into the hole closes the light again.
                size*=Mathf.Clamp01(1+(foot.y-DipFloor+.3f)/1.5f);
            }
            float fadeIn=shot?1-Mathf.SmoothStep(0,1,shotTime/1.3f):0;
            darkness.transform.localPosition=new Vector3(centre.x,centre.y,0);
            // Kept above a tenth so the quad still covers the whole picture while it closes.
            size=Mathf.Max(.62f*(1-fadeIn),size)*(1-fadeIn);
            float scale=52/darkness.sprite.bounds.size.x;
            darkness.transform.localScale=Vector3.one*(scale*Mathf.Max(.5f,size));
            float close=Mathf.Clamp01((.5f-size)/.5f);
            openingBlack=close;
        }

        float openingBlack;

        void DrawBurst()
        {
            const float seconds=1.25f;
            if(outTime>seconds) return;
            float t=outTime/seconds;
            for(int i=0;i<burst.Length;i++)
            {
                var puff=burst[i];
                puff.enabled=true;
                float side=(i-(burst.Length-1)*.5f)/(burst.Length*.5f);
                float up=1.5f+(i*5%7)*.24f;
                puff.transform.localPosition=new Vector3(BoxLeft+GiftX+side*1.9f*t*(2-t),
                    .6f+up*4*t*(1-t)*.55f-.45f*t*t,0);
                puff.transform.localRotation=Quaternion.Euler(0,0,i*51+side*170*t);
                puff.color=new Color(1,.95f,.96f,1-t*t*t);
            }
        }

        // Small prompts next to what they are about, in place of a line at the top of the picture.
        void OpeningHud()
        {
            string text=null;
            Vector3 at=Player.transform.position;
            if(openingPhase==OpeningPhase.Boxed) { text="E"; at=new Vector3(BoxLeft+GiftX,GiftBody+GiftLid+.35f+.1f*presses,-12); }
            else if(OpeningFree && outTime>1.2f)
            {
                at+=Vector3.up*1.25f;
                if(!walkedOut) text="A　D";
                else if(!jumpedOut && at.x>BoxLeft+7.2f && at.x<BoxLeft+8.9f) text="空白鍵";
            }
            if(text==null) return;
            at.z=-12;
            var screen=Eye.WorldToScreenPoint(at);
            float width=text=="E"?34:text.Length*16+22;
            GUI.Box(new Rect(screen.x-width*.5f,Screen.height-screen.y-17,width,28),text);
        }
    }
}