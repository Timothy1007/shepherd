using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float TinX=-12.7f, TinTop=4.58f;
        const float RevealTime=.66f;
        Sprite rafters, quilt, bundles, streamers, blooms, liftArt, archArt, packingWheel, boardArt, tinArt, openArt, closedArt, taggedArt, lowerTrim;
        readonly Sprite[] parcels=new Sprite[4];

        // All prop rectangles are cropped to their ink. Placement uses the top of the supporting surface.
        SpriteRenderer OnSurface(Sprite art,int order,float x,float surface,float width,float height,Color tint)
        {
            return Piece(art,1,order,x,surface+height*.5f-.023f,width,height,tint);
        }

        SpriteRenderer CookieTin(float x,float surface)
        {
            return OnSurface(tinArt,-11,x,surface,.58f,.275f,Color.white);
        }
        SpriteRenderer shutBox, openBox, pantryTin;
        readonly Transform[] fluff=new Transform[14];
        Transform foreground, ceiling;

        readonly List<BoxCollider> packingBoards=new List<BoxCollider>();
        int knocks;
        bool unwrapped, reunited, pantry, letter;
        float shake, reveal, packingMessage;
        string discovery;

        void PackingDeck(float x,float top,float width,Transform parent=null)
        {
            if(width>4)
            {
                PackingDeck(x-width*.25f,top,width*.5f,parent);
                PackingDeck(x+width*.25f,top,width*.5f,parent);
                return;
            }
            var surface=parent?liftArt:top>4?bundles:width>2?quilt:top>3?rafters:boardArt;
            if(width<1) surface=top<1 || top>2.5f?quilt:rafters;
            float depth=parent?.81f:Mathf.Clamp(width*.29f,.31f,1.13f);
            var ledge=Piece(surface,1,-19,x,top-depth*.475f,width*1.025f,depth,Color.white);
            if(parent) ledge.transform.SetParent(parent,false);
        }

        void LoadParcelArt()
        {
            var wraps=Resources.Load<Texture2D>("Cozy/PackingParcels");
            var treats=Resources.Load<Texture2D>("Cozy/PackingTreat");
            // Edges measured on the 1254 px originals. The bow of the first gift crosses the atlas midpoint.
            Sprite Region(Texture2D source,float x,float y,float w,float h)
                => Cut(source,x/1254f,y/1254f,w/1254f,h/1254f);
            parcels[0]=Region(wraps,50,89,620,537);
            parcels[1]=Region(wraps,707,30,471,596);
            parcels[2]=Region(wraps,44,696,615,515);
            parcels[3]=Region(wraps,672,696,527,515);
            tinArt=Region(treats,54,302,518,223);
            openArt=Region(treats,650,176,551,349);
            closedArt=Region(treats,48,720,531,399);
            taggedArt=Region(treats,667,696,518,425);
        }

        readonly List<Transform> fringe=new List<Transform>();

        void BuildCurtains(Texture2D sheet)
        {
            var satin=Cut(sheet,.054f,0,.309f,.508f);
            var bobbins=Cut(sheet,.38f,.017f,.62f,.47f);
            var shadow=new Color(.36f,.34f,.53f);
            void Swag(float x,float y,float length)
            {
                var pivot=Group("Loose ribbon",x,y);
                if(y>10) pivot.SetParent(planes[1.18f],false);
                Piece(satin,1,10,0,-length*.5f,length*.58f,length,shadow).transform.SetParent(pivot,false);
                fringe.Add(pivot);
            }
            void Heap(float x,float baseY,float width,float height,bool flip)
            {
                var heap=Piece(bobbins,1,11,x,baseY+height*.5f,width,height,shadow);
                heap.transform.SetParent(planes[1.18f],false);
                heap.flipX=flip;
            }
            Heap(-16.88f,-1.6f,4.73f,3.63f,false);
            Heap(-10.56f,-1.45f,3.12f,1.84f,true);
            Heap(-3.46f,-1.53f,4.75f,2.17f,false);
            Heap(3.1f,-1.8f,5.1f,2.5f,true);
            Heap(12.44f,-1.65f,4.3f,2.06f,false);
            Heap(16.22f,3.46f,5.8f,4.48f,true);
            Swag(-11.22f,3.85f,2.28f);
            Swag(-6.06f,3.26f,1.58f);
            Swag(2.76f,4.57f,2.04f);
            Swag(-4.6f,12.62f,4.74f);
            Swag(10.19f,12.64f,3.88f);
        }

        void PreparePackingArt()
        {
            var kit=Resources.Load<Texture2D>("Cozy/PackingKit");
            var wall=Resources.Load<Texture2D>("Cozy/ParcelLoft");
            var rig=Resources.Load<Texture2D>("Cozy/ParcelRig");
            LoadParcelArt();
            boardArt=Cut(rig,.011f,.701f,.478f,.137f);
            liftArt=Cut(rig,.506f,.19f,.486f,.139f);
            var edges=Resources.Load<Texture2D>("Cozy/LoomLedges");
            quilt=Cut(edges,.008f,.099f,.985f,.26f);
            rafters=Cut(edges,.002f,.409f,.996f,.219f);
            bundles=Cut(edges,.009f,.684f,.987f,.312f);
            var scraps=Resources.Load<Texture2D>("Cozy/LoomFloss");
            streamers=Cut(scraps,.027f,.51f,.398f,.475f);
            blooms=Cut(scraps,.439f,.587f,.519f,.378f);

            archArt=Cut(rig,.517f,.508f,.469f,.458f);
            packingWheel=Cut(kit,.5f,0,.5f,.5f);
            Piece(Cut(wall,0,0,1,1),.54f,-80,0,5.4f,24.8f,14.1f,new Color(.49f,.49f,.69f));
            var steel=new Color(.47f,.39f,.62f);
            // Recessed drive shafts turn with the carriage. Keep the centre of the light well open.
            foreach(float x in new[]{-6.9f,6.8f})
            {
                Piece(glint,.78f,-66,x,5,.35f,14,Ink);
                Piece(glint,.78f,-65,x,5,.22f,14,Plank);
                foreach(float y in new[]{2.7f,8.92f})
                    Piece(packingWheel,.78f,-63,x,y,.81f,.81f,steel);
            }
            wheel=Piece(packingWheel,.78f,-56,-6.9f,5.4f,3.1f,3.1f,steel).transform;
            Piece(glint,1.18f,9,0,13,40,1,Ink);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Rail(sign*18.02f,5,8,17,Ink,-30);
                Rail(sign*14.05f,5,.2f,14,Plank,-28);
                for(int k=0;k<7;k++)
                    Piece(packingWheel,1,-27,sign*14.05f,.5f+1.7f*k,.43f,.43f,Rim);
            }
            // Hide the overscan above the ceiling, including the excess length of the moving cables.
            Rail(0,13.28f,32,3.45f,Ink,-10);
            Rail(0,11.52f,28,.23f,Plank,-11);
            for(int i=-3;i<=3;i++)
                Piece(packingWheel,1,-9,i*4,11.49f,.72f,.72f,steel);
            Rail(0,-1.42f,30,2.65f,Ink,-25);
            Piece(quilt,1,-19,-11.67f,-.64f,5.25f,1.34f,Color.white);
            Piece(rafters,1,-19,-6.35f,-.57f,5.59f,1.2f,Color.white);
            Piece(bundles,1,-19,-.57f,-.94f,6.18f,1.97f,Color.white);
            Piece(quilt,1,-19,5.05f,-.68f,5.35f,1.42f,Color.white);
            Piece(rafters,1,-19,10.93f,-.66f,6.64f,1.4f,Color.white);
            var trims=Resources.Load<Texture2D>("Cozy/PackingFrame");
            BuildCurtains(scraps);
            foreground=Group("Spools near the lens",0,0);
            ceiling=Group("Overhead ribbons",0,0);
            var wings=Resources.Load<Texture2D>("Cozy/ParcelWings");
            var upper=Cut(wings,0,0,1,.38f);
            var lower=Cut(wings,0,.62f,1,.38f);
            lowerTrim=Cut(trims,.006f,.688f,.988f,.298f);
            for(int j=-2;j<=2;j++)
            {

                var bottom=Piece(lower,1,9,j*12.4f,0,12.42f,1.61f,Color.white);
                bottom.transform.SetParent(foreground,false);

                var top=Piece(upper,1,8,j*12.8f,-.61f,12.82f,1.3f,Color.white);
                top.transform.SetParent(ceiling,false);
                top.flipX=(j&1)!=0;

            }
        }

        void Board(float x,float y,float width)
        {
            packingBoards.Add(Solid("Shelf lip",x,y-.09f,width,.18f));
            PackingDeck(x,y,width);
        }

        void BuildPacking()
        {
            // Expand only the embedded room. The separate movement test keeps its original walls.
            foreach(string label in new[]{"Ground","Wall left","Wall right"})
                Route.transform.Find(label).gameObject.SetActive(false);
            Solid("Packing floor",0,-.5f,28,1);
            foreach(int sign in new[]{-1,1}) Solid("Shelf end",sign*14.2f,6,.4f,12);
            var mill=Resources.Load<Texture2D>("Cozy/ParcelMill");
            var items=Resources.Load<Texture2D>("Cozy/ParcelWorks");
            for(int i=0;i<fluff.Length;i++)
            {
                var puff=Piece(glint,1,3,FirstX,0,.14f+i%3*.07f,.13f+i%4*.05f,new Color(1,.9f,1,.89f));
                puff.sharedMaterial=haze;
                fluff[i]=puff.transform;
            }
            shutBox=OnSurface(closedArt,-11,FirstX,0,1.25f,1.02f,Color.white);
            openBox=OnSurface(openArt,-11,FirstX,0,1.35f,.8f,Color.white);
            var shaft=Cut(Resources.Load<Texture2D>("Cozy/LoomShaft"),0,0,1,1);
            Piece(shaft,1,-23,FirstX,7.14f,5.26f,10.3f,new Color(.72f,.72f,.86f));
            Shine(FirstX,2.12f,new Color(.49f,.61f,1),5.3f);
            Shine(-6.95f,1.6f,new Color(.47f,.37f,.77f),5.9f);
            Piece(Cut(mill,.016f,.106f,.478f,.456f),1,-45,-9.99f,1.06f,2.29f,2.18f,new Color(.79f,.7f,.86f));
            packingBoards.Add(Solid("Outbound gallery",9.5f,7.41f,9.15f,.18f));
            foreach(float pin in new[]{-10.93f,-10.31f}) Rail(pin,7.66f,.033f,7.46f,Plank,-21);
            Board(-10.62f,3.94f,.82f);
            Board(TinX,TinTop,1.64f);
            pantryTin=CookieTin(TinX,TinTop);
            foreach(float x in new[]{-13.34f,-12.06f})
                Rail(x,7.88f,.036f,6.6f,Plank,-41);
            for(int j=0;j<3;j++)
            {
                float x=9.21f+j*1.68f,y=.6f*(j+1);
                Solid("Shipping crate",x,y*.5f,1.56f,y);
                // The boards rest on wooden crates, not on fragile ribbon bows.
                Rail(x,y*.5f,1.49f,y,Ink,-48);
                Rail(x,y*.5f,1.38f,y-.08f,Plank,-47);
                for(int row=0;row<=j;row++)
                {
                    float mid=.6f*row+.29f;
                    Rail(x,mid,1.31f,.49f,new Color(.33f,.22f,.39f),-46);
                    Rail(x,mid,1.29f,.068f,new Color(.53f,.36f,.44f),-45,null,row%2==0?18:-18);
                }
                PackingDeck(x,y,1.56f);
            }
            OnSurface(taggedArt,-13,12.6f,1.8f,.63f,.78f,Color.white);
            // The roller bench behind the path leads the eye toward the first hanging step.
            for(int i=0;i<2;i++)
            {
                float x=-3.4f+6.65f*i;
                Piece(Cut(mill,.495f,.327f,.503f,.224f),1,-57,x,.69f,3.44f,1.47f,new Color(.54f,.47f,.69f));
            }
            foreach(float x in new[]{-7.2f,7.76f})
            {
                float y=x<0?3.91f:1.08f;
                Shine(x,y,Lilac,1.46f);
                if(x!=0)
                {
                    Rail(x,y+.63f,.024f,1.25f,Plank,-39);
                    Piece(Cut(items,.003f,.503f,.494f,.494f),1,-33,x,y,.53f,.53f,Color.white);
                }
            }
        }

        void ResetPacking()
        {
            knocks=0;
            unwrapped=reunited=pantry=letter=false;
            reveal=shake=packingMessage=0;
            Player.Teleport(new Vector3(FirstX,.02f,Lane),90);
        }

        void RestorePacking(ISet<string> keys,bool atLamp)
        {
            pantry=keys.Contains("packingTin");
            letter=keys.Contains("undelivered");
            if(!atLamp && !keys.Contains("curtain") && !keys.Contains("spool") && !pantry && !letter) return;
            unwrapped=reunited=true;
            Player.Teleport(new Vector3(-7.95f,.02f,Lane),90);
            previousX=trackingX=-7.95f;
        }

        bool PackingInput(ref SideInput input,float dt)
        {
            packingMessage=Mathf.Max(0,packingMessage-dt);
            if(!unwrapped)
            {
                if(input.Use && dropTime<=0)
                {
                    shake=.28f;
                    Route.Feedback(FactorySound.PutDown);
                    if(++knocks>=3)
                    {
                        unwrapped=true;
                        reveal=RevealTime;
                    }
                }
                return true;
            }
            if(reveal>0) return true;
            if(!reunited && Route.Position.x>=-10.7f)
            {
                reunited=snapCompanion=true;
                ProgressChanged("spool");
                discovery="毛球跟上來了！";
                packingMessage=1.1f;
            }
            foreach(var platform in packingBoards)
                platform.enabled=Route.Position.y+.035f>=platform.transform.position.y+.09f;
            if(!input.Use || !Player.Grounded) return false;
            if(!letter && Near(12.6f,1.8f))
            {
                letter=true;
                ProgressChanged("undelivered");
                discovery="寄送標籤上寫著「等你回家」";
            }
            else return false;
            input.Use=false;
            packingMessage=2.15f;
            return false;
        }

        string PackingHint()
        {
            if(Room!=0) return null;
            if(!unwrapped) return dropTime>0?"":knocks<2?"J 或 1　搖晃禮物盒":"J 或 1　頂開盒蓋";
            if(reveal>0) return "";
            if(packingMessage>0) return discovery;
            if(!reunited) return "向右移動　J　揮袖";
            if(Route.Hoist.AtTop && Route.Position.y>7 && Route.Position.x<3.6f && Player.Grounded)
                return "往右助跑　空白鍵跳過缺口　E 下降";
            if(!pantry && Near(TinX,TinTop,1)) return "J　敲開餅乾盒";
            if(!letter && Near(12.6f,1.8f)) return "E　查看寄送標籤";
            return null;
        }

        void AnimatePacking(float dt,Vector3 focus)
        {
            bool visible=Room==0;
            foreground.gameObject.SetActive(visible && !Wide);
            ceiling.gameObject.SetActive(visible && !Wide);
            character.enabled=pinkHalo.enabled=!visible || unwrapped;
            companion.enabled=aquaHalo.enabled=!visible || reunited;
            if(!visible) return;
            for(int i=0;i<fringe.Count;i++)
                fringe[i].localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(clock*1.48f+i*3)+2*Mathf.Sin(clock*2.2f+i));
            foreground.localPosition=new Vector3(-focus.x*.32f+3.8f,focus.y-Eye.orthographicSize-.12f,0);
            ceiling.localPosition=new Vector3(-focus.x*.18f+4.45f,focus.y+Eye.orthographicSize+.17f,0);
            for(int i=0;i<fluff.Length;i++)
            {
                float p=reveal>0?1-reveal/RevealTime:1-shake/.28f;
                fluff[i].gameObject.SetActive(reveal>0 || (!unwrapped && shake>0));
                fluff[i].localPosition=new Vector3(FirstX+(i%2==0?-1:1)*p*(.57f+i*.083f),
                    .47f*(1-p)+4*p*(1-p)*(.42f+i%5*.21f),0);
            }
            float previousDrop=dropTime;
            dropTime=Mathf.Max(0,dropTime-dt);
            if(previousDrop>0 && dropTime==0)
            {
                shake=.26f;
                Route.Feedback(FactorySound.PutDown);
            }
            shake=Mathf.Max(0,shake-dt);
            reveal=Mathf.Max(0,reveal-dt);
            shutBox.enabled=!unwrapped;
            openBox.enabled=unwrapped;
            shutBox.transform.localPosition=new Vector3(FirstX+shake*.3f*Mathf.Sin(shake*28),.487f+DropOffset(),0);
            pantryTin.enabled=!pantry;
            if(reveal>0)
            {
                float t=1-reveal/RevealTime;
                character.transform.position+=Vector3.up*(1.09f*Mathf.Sin(t*Mathf.PI));
                character.transform.localScale*=Mathf.SmoothStep(.14f,1,t*3);
                character.transform.Rotate(0,0,-12*Mathf.Sin(t*6.28f));
            }
        }
    }
}
