using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float TinX=15.96f, TinTop=MillFloor+.65f;
        const float RevealTime=.87f;
        Sprite rafters, quilt, bundles, archArt, packingWheel, tinArt, openArt, closedArt, taggedArt, lowerTrim;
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
            openArt=Cut(keepsake,.01f,.51f,.98f,.41f);
            closedArt=Cut(keepsake,.01f,.07f,.98f,.33f);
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
                var heap=Piece(bobbins,1.18f,11,x,baseY+height*.5f,width,height,shadow);

                heap.flipX=flip;
            }
            Heap(-26.94f,-1.6f,4.7f,3.04f,false);
            Swag(-15.81f,4.28f,1.57f);
        }

        void PreparePackingArt()
        {
            var kit=Resources.Load<Texture2D>("Cozy/PackingKit");
            var wall=Resources.Load<Texture2D>("Cozy/ParcelLoft");
            var rig=Resources.Load<Texture2D>("Cozy/ParcelRig");
            LoadParcelArt();
            var edges=Resources.Load<Texture2D>("Cozy/QuietShelves");
            quilt=Cut(edges,.003f,.05f,.994f,.307f);
            rafters=Cut(edges,.003f,.41f,.994f,.223f);
            bundles=Cut(edges,.003f,.72f,.994f,.28f);
            var scraps=Resources.Load<Texture2D>("Cozy/LoomFloss");

            archArt=Cut(rig,.517f,.508f,.469f,.458f);
            packingWheel=Cut(kit,.5f,0,.5f,.5f);
            var far=Cut(wall,0,0,1,1);
            Piece(far,.44f,-80,-1,-1.84f,38,21,new Color(.31f,.30f,.45f));

            Rail(-26.4f,4,8,17,Ink,-30);
            var trims=Resources.Load<Texture2D>("Cozy/PackingFrame");
            BuildCurtains(scraps);
            lowerTrim=Cut(trims,.006f,.688f,.988f,.298f);
        }

        void Board(float x,float y,float width)
        {
            packingBoards.Add(Solid("Shelf lip",x,y-.09f,width,.18f));
            OnSurface(quilt,-19,x,y-.65f,width,.68f,Color.white);
        }

        void BuildPacking()
        {
            // Expand only the embedded room. The separate movement test keeps its original walls.
            foreach(string label in new[]{"Ground","Wall left","Wall right","Maintenance deck","Dock","Exit","Hoist"})
                Route.transform.Find(label).gameObject.SetActive(false);
            BuildPassage();
            BuildPresent();
            BuildMill();
            BuildSeams();
            BuildPocket();
            Shine(FirstX,2.12f,new Color(.49f,.61f,1),5.3f);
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
            for(int i=0;i<fringe.Count;i++)
                fringe[i].localRotation=Quaternion.Euler(0,0,5*Mathf.Sin(clock*1.48f+i*3)+2*Mathf.Sin(clock*2.2f+i));
            MoveSeams(dt);
            AnimatePresent(dt);
            AnimatePocket();
        }
    }
}
