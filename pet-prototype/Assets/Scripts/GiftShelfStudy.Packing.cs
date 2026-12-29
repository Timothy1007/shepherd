using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float TinX=15.96f, TinTop=MillFloor+.65f;
        const float RevealTime=.87f;
        Sprite tinArt, openArt, closedArt, taggedArt, lowerTrim;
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

        readonly List<BoxCollider> packingBoards=new List<BoxCollider>();
        int knocks;
        bool unwrapped, reunited, pantry, letter;
        float shake, reveal, packingMessage;
        string discovery;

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
            var keepsake=Resources.Load<Texture2D>("Cozy/KeepsakeBox");
            openArt=StudioCut(0,0,516,244);
            closedArt=Cut(keepsake,.01f,.07f,.98f,.33f);
            taggedArt=BoardCut(1030,8,242,252);
        }


        void PreparePackingArt()
        {
            var wall=Resources.Load<Texture2D>("Cozy/ParcelLoft");
            distanceInk=new Material(farInk);
            distanceInk.SetFloat("_Depth",-2);
            enamelInk=new Material(farInk);
            enamelInk.SetFloat("_Depth",-3);
            LoadParcelArt();

            var far=Cut(wall,0,0,1,1);
            Piece(far,.44f,-80,-1,-1.84f,38,28,new Color(.31f,.30f,.45f)).sharedMaterial=distanceInk;
            var trims=Resources.Load<Texture2D>("Cozy/PackingFrame");

            lowerTrim=Cut(trims,.006f,.688f,.988f,.298f);
        }

        void Board(float x,float y,float width)
        {
            packingBoards.Add(Solid("Shelf lip",x,y-.09f,width,.18f));
            PaintBench(x-width*.5f,x+width*.5f,y,true);
        }

        void BuildPacking()
        {
            // Expand only the embedded room. The separate movement test keeps its original walls.
            foreach(string label in new[]{"Ground","Wall left","Wall right","Maintenance deck","Dock","Exit","Hoist"})
                Route.transform.Find(label).gameObject.SetActive(false);
            paintingMill=true;
            BuildPassage();
            BuildPresent();
            BuildMill();
            BuildSeams();
            BuildPocket();
            paintingMill=false;
            // Narrow end starts in the gap between the gathered curtains.
            Piece(Silhouette(0,1540,1536,508),1,-30,FirstX-.86f,1.96f,5.48f,5.16f,Color.white);
        }

        void ResetPacking()
        {
            ResetMill();
            pocketOpen=0;
            knocks=0;
            unwrapped=reunited=pantry=letter=false;
            reveal=shake=packingMessage=0;
            Player.Teleport(new Vector3(FirstX,.02f,Lane),90);
        }

        void RestorePacking(ISet<string> keys,bool atLamp)
        {
            pantry=keys.Contains("packingTin");
            RestoreSeal(keys);
            ResetMill(keys);
            letter=keys.Contains("undelivered");
            if(!atLamp && !keys.Contains("curtain") && !keys.Contains("spool") && !repaired && !seal.Broken && !letter) return;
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
                    shake=KnockTime;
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
            if(!reunited && Route.Position.x>=-12.3f)
            {
                reunited=snapCompanion=true;
                ProgressChanged("spool");
                discovery="毛球跟上來了！";
                packingMessage=1.1f;
            }
            foreach(var platform in packingBoards)
                platform.enabled=Route.Position.y+.035f>=platform.transform.position.y+.09f;
            if(!input.Use || !Player.Grounded) return false;
            if(!letter && Near(TagX,MillFloor))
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
#if UNITY_EDITOR
            if(!unwrapped && knocks==0 && dropTime<=0) return "J　搖晃禮盒　　F5　斷桌　　F8　讀檔";
#endif
            if(!unwrapped) return dropTime>0?"":knocks<2?"J 或 1　搖晃禮物盒":"J 或 1　頂開盒蓋";
            if(reveal>0) return "";
            if(packingMessage>0) return discovery;
            if(!reunited) return Route.Position.x< -18.8f?"向右移動　J　揮袖":Route.Position.x< -15?"空白鍵　跳上布捲":"";
            if(!seal.Broken && Near(SealX,AlcoveFloor,1.32f))
                return seal.hits==0?"木板縫裡透著光……":"J　揮袖打破木板";
            if(!pantry && Near(TinX,TinTop,1)) return "J　敲開餅乾盒";
            if(!letter && Near(TagX,MillFloor)) return "E　查看寄送標籤";
            return MillHint();
        }

        void AnimatePacking(float dt,Vector3 focus)
        {
            bool visible=Room==0;
            character.enabled=pinkHalo.enabled=!visible || unwrapped;
            companion.enabled=aquaHalo.enabled=!visible || reunited;
            localGlow.enabled=visible && unwrapped;
            if(!visible) return;
            TurnMill(dt);
            AnimateLoft(dt);
            MoveSeams(dt);
            MoveThreads(dt,focus);
            AnimatePresent(dt);
            AnimatePocket();
        }
    }
}
