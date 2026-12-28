using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float MachineX=-9.72f, TinX=-12.13f, TinTop=4.58f;
        const float RevealTime=.66f;
        Sprite packingWheel, boardArt, tinArt, openArt, closedArt, taggedArt, lowerTrim;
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
        SpriteRenderer shutBox, openBox, pantryTin, machineLight, blockedRibbon;
        readonly Transform[] fluff=new Transform[14];
        Transform crank, foreground, ceiling, hangingGift;
        BoxCollider ribbonStop;
        readonly List<BoxCollider> packingBoards=new List<BoxCollider>();
        int knocks;
        bool unwrapped, reunited, pantry, letter;
        float shake, reveal, unwind, packingMessage;
        string discovery;

        void PackingDeck(float x,float top,float width,Transform parent=null)
        {
            if(width>4)
            {
                PackingDeck(x-width*.25f,top,width*.5f,parent);
                PackingDeck(x+width*.25f,top,width*.5f,parent);
                return;
            }
            float depth=Mathf.Clamp(width*.315f,.4f,.85f);
            var ledge=Piece(boardArt,1,-19,x,top-depth*.459f,width*1.017f,depth,Color.white);
            if(parent) ledge.transform.SetParent(parent,false);
            Rail(x,top-.015f,width,.03f,new Color(.96f,.79f,.96f,.85f),-18,parent);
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

        void PreparePackingArt()
        {
            var kit=Resources.Load<Texture2D>("Cozy/PackingKit");
            var wall=Resources.Load<Texture2D>("Cozy/PackingWall");
            LoadParcelArt();
            boardArt=Cut(kit,.009f,.189f,.478f,.201f);
            packingWheel=Cut(kit,.5f,0,.5f,.5f);
            Piece(Cut(wall,0,0,1,1),.32f,-80,0,5.2f,33,15,new Color(.77f,.76f,.96f));
            var steel=new Color(.39f,.36f,.62f);
            var wood=new Color(.24f,.19f,.37f);
            foreach(float x in new[]{-12f,-5.5f,1.8f,9f,15.5f})
            {
                Piece(glint,.71f,-64,x,5,.31f,13,wood);
                Piece(glint,.71f,-63,x-.12f,5,.04f,13,steel);
                foreach(float y in new[]{3.91f,9.5f})
                {
                    Piece(glint,.71f,-64,x+3.25f,y,6.5f,.23f,wood);
                    foreach(int sign in new[]{-1,1})
                        Piece(glint,.71f,-64,x+sign*.71f,y-.71f,.18f,2,wood,sign*-45);
                    Piece(packingWheel,.71f,-60,x,y,.66f,.66f,steel);
                }
            }
            wheel=Piece(packingWheel,.71f,-56,-5.5f,3.91f,3.4f,3.4f,steel).transform;
            for(int sign=-1;sign<=1;sign+=2)
            {
                Rail(sign*18.02f,5,8,17,Ink,-15);
                Rail(sign*14.05f,5,.2f,14,Plank,-17);
                for(int k=0;k<7;k++)
                    Piece(packingWheel,1,-16,sign*14.05f,.5f+1.7f*k,.43f,.43f,Rim);
            }
            // Hide the overscan above the ceiling, including the excess length of the moving cables.
            Rail(0,13.28f,32,3.45f,Ink,-10);
            Rail(0,11.52f,28,.23f,Plank,-11);
            for(int i=-3;i<=3;i++)
                Piece(packingWheel,1,-9,i*4,11.49f,.72f,.72f,steel);
            Rail(0,-1.42f,30,2.65f,Ink,-25);
            for(int j=-4;j<=4;j++) PackingDeck(j*3.2f,0,3.2f);
            var trims=Resources.Load<Texture2D>("Cozy/PackingFrame");
            foreground=Group("Spools near the lens",0,0);
            ceiling=Group("Overhead ribbons",0,0);
            var upper=Cut(trims,.006f,.008f,.988f,.308f);
            lowerTrim=Cut(trims,.006f,.688f,.988f,.298f);
            for(int j=-2;j<=2;j++)
            {
                var near=new Color(.6f,.53f,.76f,.94f);
                var bottom=Piece(lowerTrim,1,9,j*10.4f,.12f,10.42f,1.35f,near);
                bottom.transform.SetParent(foreground,false);

                var top=Piece(upper,1,8,j*11.7f,-.44f,11.72f,1.24f,near);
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
            var kit=Resources.Load<Texture2D>("Cozy/PackingKit");
            var items=Resources.Load<Texture2D>("Cozy/ParcelWorks");
            for(int i=0;i<fluff.Length;i++)
            {
                var puff=Piece(glint,1,3,FirstX,0,.14f+i%3*.07f,.13f+i%4*.05f,new Color(1,.9f,1,.89f));
                puff.sharedMaterial=haze;
                fluff[i]=puff.transform;
            }
            shutBox=OnSurface(closedArt,-11,FirstX,0,1.25f,1.02f,Color.white);
            openBox=OnSurface(openArt,-11,FirstX,0,1.35f,.8f,Color.white);
            Piece(Cut(kit,.5f,.5f,.5f,.5f),1,-32,MachineX,.9f,2.18f,2.18f,Color.white);
            for(int i=0;i<4;i++)
                Piece(packingWheel,1,-30,-8.57f,3.25f+i*.085f,.28f,.28f,Honey);
            crank=Piece(packingWheel,1,-14,MachineX+.45f,.62f,.69f,.69f,Color.white).transform;
            machineLight=Shine(MachineX,1.1f,Lilac,2.7f);
            ribbonStop=Solid("Taut ribbon",-8.57f,1.35f,.13f,2.7f);
            blockedRibbon=Piece(glint,1,-12,-8.57f,1.58f,.14f,3.16f,new Color(.91f,.32f,.43f));
            Solid("Small carton",-11.13f,.26f,.75f,.52f);
            OnSurface(parcels[2],-13,-11.13f,0,.75f,.56f,Color.white);
            Board(-9.96f,3.94f,1.38f);
            Board(TinX,TinTop,2.05f);
            pantryTin=CookieTin(TinX,TinTop);
            var shelfColor=new Color(.9f,.87f,.98f);
            for(int i=0;i<3;i++)
            {
                float y=1.16f+i*1.09f;
                Piece(boardArt,1,-51,-12.26f,y-.27f,3.34f,.59f,new Color(.69f,.64f,.9f));
                for(int j=0;j<3;j++)
                {
                    int variant=(i*3+j+1)%4;
                    float h=variant==1?.91f:variant==3?.79f:.66f;
                    OnSurface(parcels[variant],-52,-13.3f+j*1.02f,y,variant==1?.66f:.92f,h,shelfColor);
                }
            }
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
                Rail(x,.89f,4.3f,.18f,Plank,-58);
                foreach(int end in new[]{-1,1})
                {
                    Rail(x+end*1.99f,.45f,.2f,.9f,Plank,-59);
                    Rail(x+end*1.82f,.63f,.13f,.62f,Plank,-59,null,end*-43);
                }
                for(int n=0;n<12;n++)
                    Piece(packingWheel,1,-57,x-1.95f+.35f*n,.89f,.42f,.42f,new Color(.48f,.45f,.64f));
            }
            hangingGift=Group("Undelivered",4.85f,10.8f);
            Rail(0,-1.63f,.044f,3.3f,Rim,-47,hangingGift);
            Piece(parcels[3],1,-45,0,-3.79f,1.16f,1.03f,shelfColor).transform.SetParent(hangingGift,false);
            var outside=Resources.Load<Texture2D>("Cozy/ShelfTown");
            Piece(Cut(outside,.44f,.25f,.19f,.35f),1,-35,0,8.19f,1.4f,1.38f,Color.white);
            Piece(packingWheel,1,-21,0,8.98f,.6f,.6f,Honey);
            foreach(float x in new[]{-7.2f,6.76f,0})
            {
                float y=x==0?8.88f:x<0?3.7f:1.08f;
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
            reveal=shake=unwind=packingMessage=0;
            ribbonStop.enabled=true;
            Player.Teleport(new Vector3(FirstX,.02f,Lane),90);
        }

        void RestorePacking(ISet<string> keys,bool atLamp)
        {
            pantry=keys.Contains("packingTin");
            letter=keys.Contains("undelivered");
            if(!atLamp && !keys.Contains("curtain") && !keys.Contains("spool") && !pantry && !letter) return;
            unwrapped=reunited=true;
            ribbonStop.enabled=false;
            Player.Teleport(new Vector3(-7.95f,.02f,Lane),90);
            previousX=trackingX=-7.95f;
        }

        bool PackingInput(ref SideInput input,float dt)
        {
            packingMessage=Mathf.Max(0,packingMessage-dt);
            if(!unwrapped)
            {
                if(input.Use)
                {
                    shake=.28f;
                    if(++knocks>=3)
                    {
                        unwrapped=true;
                        reveal=RevealTime;
                    }
                }
                return true;
            }
            if(reveal>0) return true;
            foreach(var platform in packingBoards)
                platform.enabled=Route.Position.y+.035f>=platform.transform.position.y+.09f;
            if(!input.Use || !Player.Grounded) return false;
            if(!reunited && Near(MachineX,0,1.06f))
            {
                reunited=true;
                unwind=.87f;
                ribbonStop.enabled=false;
                snapCompanion=true;
                ProgressChanged("spool");
                discovery="毛球醒了！";
            }
            else if(!pantry && Near(TinX,TinTop,1))
            {
                pantry=true;
                ProgressChanged("packingTin");
                discovery="餅乾盒裡有一枚星形布章";
            }
            else if(!letter && Near(12.6f,1.8f))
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
            if(!unwrapped) return knocks<2?"E　搖晃禮物盒":"E　頂開盒蓋";
            if(reveal>0) return "";
            if(packingMessage>0) return discovery;
            if(!reunited) return Route.Position.x< -10.78f?"向右移動　空白鍵跳過紙箱":"E　轉動包裝機";
            if(!pantry && Near(TinX,TinTop,1)) return "E　打開餅乾盒";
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
            foreground.localPosition=new Vector3(-focus.x*.29f,Mathf.Min(focus.y-Eye.orthographicSize+.02f,-1.04f),0);
            ceiling.localPosition=new Vector3(-focus.x*.18f,focus.y+Eye.orthographicSize+.17f,0);
            hangingGift.localRotation=Quaternion.Euler(0,0,4*Mathf.Sin(clock*1.26f));
            for(int i=0;i<fluff.Length;i++)
            {
                float p=1-reveal/RevealTime;
                fluff[i].gameObject.SetActive(reveal>0);
                fluff[i].localPosition=new Vector3(FirstX+(i%2==0?-1:1)*p*(.57f+i*.083f),
                    .47f*(1-p)+4*p*(1-p)*(.42f+i%5*.21f),0);
            }
            shake=Mathf.Max(0,shake-dt);
            reveal=Mathf.Max(0,reveal-dt);
            unwind=Mathf.Max(0,unwind-dt);
            shutBox.enabled=!unwrapped;
            openBox.enabled=unwrapped;
            shutBox.transform.localPosition=new Vector3(FirstX+shake*.3f*Mathf.Sin(shake*28),.487f,0);
            pantryTin.enabled=!pantry;
            machineLight.enabled=!reunited;
            blockedRibbon.enabled=!reunited || unwind>0;
            blockedRibbon.transform.localPosition=new Vector3(-8.57f,1.58f+(reunited?3.25f*(1-unwind/.87f):0),0);
            crank.localRotation=Quaternion.Euler(0,0,unwind*620);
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
