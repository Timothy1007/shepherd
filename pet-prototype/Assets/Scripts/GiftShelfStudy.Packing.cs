using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float TinX=15.96f, TinTop=MillFloor+.65f;
        // A clear fall through the broken rollers before control passes to the player.
        const float ChuteHeight=10.4f;
        Sprite tinArt, closedArt, taggedArt, lowerTrim;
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
        SpriteRenderer pantryTin;
        readonly Transform[] fluff=new Transform[6];

        readonly List<BoxCollider> packingBoards=new List<BoxCollider>();
        bool enteringChute, passedSortingDesk, pantry, letter;
        float landingLint, packingMessage;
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
            far=Redraw(far,38,28,.44f,-80);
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
            BuildChute();
            BuildMill();
            BuildSeams();
            BuildPocket();
            paintingMill=false;
        }

        void ResetPacking()
        {
            ResetMill();
            pocketOpen=0;
            enteringChute=true;
            clothPassed=false;
            clothAge=SettleSeconds;
            passedSortingDesk=pantry=letter=false;
            chuteAge=descentTime=landingLint=packingMessage=0;
            Player.Teleport(new Vector3(FirstX,ChuteHeight,Lane),90);
        }

        void RestorePacking(ISet<string> keys,bool atLamp)
        {
            pantry=keys.Contains("packingTin");
            RestoreSeal(keys);
            ResetMill(keys);
            letter=keys.Contains("undelivered");
            if(!atLamp && !Rescued && !keys.Contains("spool") && !repaired && !seal.Broken && !letter) return;
            enteringChute=false;
            level=levelSpeed=0;
            passedSortingDesk=true;
            Player.Teleport(new Vector3(-7.95f,.02f,Lane),90);
            previousX=trackingX=-7.95f;
        }

        void PackingInput(ref SideInput input,float dt)
        {
            packingMessage=Mathf.Max(0,packingMessage-dt);
            // Keep the existing checkpoint key compatible with visits from the gift-box opening.
            if(!passedSortingDesk && Route.Position.x>=-12.3f)
            {
                passedSortingDesk=true;
                ProgressChanged("spool");
            }
            foreach(var platform in packingBoards)
                platform.enabled=Route.Position.y+.035f>=platform.transform.position.y+.09f;
            if(!input.Use || !Player.Grounded) return;
            if(!letter && Near(TagX,MillFloor))
            {
                letter=true;
                ProgressChanged("undelivered");
                discovery="寄送標籤上寫著「等你回家」";
            }
            else return;
            input.Use=false;
            packingMessage=2.15f;
        }

        string PackingHint()
        {
            if(Room!=0) return null;
            if(enteringChute) return "";
            if(packingMessage>0) return discovery;
            if(!passedSortingDesk && Route.Position.x< -15)
                return Route.Position.x< -18.8f?"向右移動　J　揮袖":"空白鍵　跳上工作桌";
            if(!seal.Broken && Near(SealX,AlcoveFloor,1.32f))
                return seal.hits==0?"木板縫裡透著光……":"J　揮袖打破木板";
            if(!pantry && Near(TinX,TinTop,1)) return "J　敲開餅乾盒";
            if(!letter && Near(TagX,MillFloor)) return "E　查看寄送標籤";
            return MillHint();
        }

        void AnimatePacking(float dt,Vector3 focus)
        {
            bool visible=Room==0;
            character.enabled=pinkHalo.enabled=true;
            companion.enabled=aquaHalo.enabled=MofuPresent;
            localGlow.enabled=visible;
            if(!visible) return;
            TurnMill(dt);
            StirAir(dt);
            MoveDrapes(dt);
            AnimateLoft(dt);
            MoveSeams(dt);
            MoveThreads(dt,focus);
            AnimateChute(dt);
            StirCanvas(dt);
            AnimatePocket();
        }
    }
}
