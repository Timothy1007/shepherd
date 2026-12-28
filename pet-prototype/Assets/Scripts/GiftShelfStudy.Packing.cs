using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float MachineX=-9.72f, TinX=-12.13f, TinTop=4.58f;
        const float RevealTime=.66f;
        Sprite packingWheel, boardArt, parcelArt;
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

        void PreparePackingArt()
        {
            var kit=Resources.Load<Texture2D>("Cozy/PackingKit");
            var wall=Resources.Load<Texture2D>("Cozy/PackingWall");
            var items=Resources.Load<Texture2D>("Cozy/ParcelWorks");
            boardArt=Cut(kit,.009f,.189f,.478f,.201f);
            packingWheel=Cut(kit,.5f,0,.5f,.5f);
            parcelArt=Cut(items,.503f,.003f,.494f,.494f);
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
            var trims=Resources.Load<Texture2D>("Cozy/PackingTrim");
            foreground=Group("Spools near the lens",0,0);
            ceiling=Group("Overhead ribbons",0,0);
            var upper=Cut(trims,.008f,.006f,.984f,.48f);
            var lower=Cut(trims,.008f,.514f,.984f,.48f);
            for(int j=-2;j<=2;j++)
            {
                var near=new Color(.58f,.47f,.75f,.94f);
                var bottom=Piece(lower,1,9,j*10.4f,0,10.56f,2.05f,near);
                bottom.transform.SetParent(foreground,false);
                bottom.sharedMaterial=haze;
                var top=Piece(upper,1,8,j*11.7f,0,11.85f,1.75f,near);
                top.transform.SetParent(ceiling,false);
                top.sharedMaterial=haze;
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
            shutBox=Piece(parcelArt,1,-11,FirstX,.57f,1.59f,1.59f,Color.white);
            openBox=Piece(Cut(kit,0,.5f,.5f,.5f),1,-11,FirstX,.59f,1.99f,1.85f,Color.white);
            Piece(Cut(kit,.5f,.5f,.5f,.5f),1,-32,MachineX,.9f,2.18f,2.18f,Color.white);
            for(int i=0;i<4;i++)
                Piece(packingWheel,1,-30,-8.57f,3.25f+i*.085f,.28f,.28f,Honey);
            crank=Piece(packingWheel,1,-14,MachineX+.45f,.62f,.69f,.69f,Color.white).transform;
            machineLight=Shine(MachineX,1.1f,Lilac,2.7f);
            ribbonStop=Solid("Taut ribbon",-8.57f,1.35f,.13f,2.7f);
            blockedRibbon=Piece(glint,1,-12,-8.57f,1.58f,.14f,3.16f,new Color(.91f,.32f,.43f));
            Solid("Small carton",-11.13f,.26f,.75f,.52f);
            Piece(parcelArt,1,-13,-11.13f,.31f,1,.84f,Color.white);
            Board(-9.96f,3.94f,1.38f);
            Board(TinX,TinTop,2.05f);
            pantryTin=Piece(Cut(items,.003f,.003f,.494f,.494f),1,-12,TinX,TinTop+.43f,1.26f,1.12f,Color.white);
            for(int i=0;i<3;i++)
            {
                float y=1.25f+i*1.1f;
                Piece(boardArt,1,-51,-12.26f,y,3.47f,.61f,new Color(.58f,.52f,.77f));
                for(int j=0;j<3;j++)
                    Piece(parcelArt,1,-52,-13.21f+j*.95f,y+.63f,1.05f,1.05f,
                        j==i%3?new Color(.55f,.64f,.82f):new Color(.81f,.6f,.75f));
            }
            for(int j=0;j<3;j++)
            {
                float x=9.21f+j*1.68f,y=.6f*(j+1);
                Solid("Stacked box",x,y*.5f,1.56f,y);
                Piece(parcelArt,1,-30,x,y*.5f,2,y*1.32f,Color.white);
                PackingDeck(x,y,1.56f);
            }
            Piece(parcelArt,1,-13,12.6f,2.24f,1.1f,1.1f,new Color(.73f,.87f,1));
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
                for(int n=0;n<3;n++)
                {
                    float size=.7f+.21f*((n+i)%3);
                    Piece(parcelArt,1,-59,x+1.17f*(n-1),1.02f+.36f*size,size,size,new Color(.49f,.44f,.69f));
                }
            }
            hangingGift=Group("Undelivered",4.85f,10.8f);
            Rail(0,-1.63f,.044f,3.3f,Rim,-47,hangingGift);
            Piece(parcelArt,1,-45,0,-3.85f,1.64f,1.64f,Rim).transform.SetParent(hangingGift,false);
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
            foreground.localPosition=new Vector3(-focus.x*.29f,focus.y-Eye.orthographicSize+.02f,0);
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
            shutBox.transform.localRotation=Quaternion.Euler(0,0,shake*36*Mathf.Sin(shake*24));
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
