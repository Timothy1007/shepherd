using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        bool paintingMill;
        Material floorInk, farInk, nearInk;
        Texture2D joinery, boards, studio;
        Material distanceInk, enamelInk;
        Texture2D millDetails;
        Sprite DetailCut(float x,float y,float w,float h)
        {
            if(!millDetails) millDetails=Resources.Load<Texture2D>("Cozy/MillDetails");
            const float size=2048;
            return Cut(millDetails,x/size,y/size,w/size,h/size);
        }

        Sprite StudioCut(int x,int y,int w,int h)
        {
            if(!studio) studio=Resources.Load<Texture2D>("Cozy/MillStudio");
            const float size=2048;
            return Cut(studio,x/size,y/size,w/size,h/size);
        }

        Texture2D loft;
        Sprite LoftCut(float x,float y,float width,float height)
        {
            if(!loft) loft=Resources.Load<Texture2D>("Cozy/LoftWorks");
            const float size=2048;
            return Cut(loft,x/size,y/size,width/size,height/size);
        }

        readonly List<Transform> overheadTies=new List<Transform>();
        float motorLight;

        void SuspendTrim(Sprite art,float rate,int order,float x,float y,float width,float height)
        {
            var pin=new GameObject("Suspension").transform;
            var strip=Piece(art,rate,order,x*rate,y,width,height,new Color(.74f,.65f,.8f));
            pin.SetParent(strip.transform.parent,false);
            pin.localPosition=strip.transform.localPosition;
            strip.transform.SetParent(pin,false);
            strip.transform.localPosition=Vector3.down*(height*.5f);
            overheadTies.Add(pin);
        }

        void AnimateLoft(float dt)
        {
            for(int i=0;i<overheadTies.Count;i++)
            {
                float angle=Mathf.Sin(clock*(1.12f+.13f*i)+2.1f*i)*1.7f+Mathf.Sin(clock*.72f+i);
                var pin=overheadTies[i].localPosition;
                angle+=AirAt(pin.x,pin.y)*6;
                angle+=motorLight*Mathf.Sin(driveTurn*Mathf.Deg2Rad+i)*1.3f;
                overheadTies[i].localRotation=Quaternion.Euler(0,0,angle);
            }
            motorLight=Mathf.MoveTowards(motorLight,repaired?1:0,dt*2);
            floorInk.SetFloat("_Drive",motorLight);
            farInk.SetFloat("_Drive",motorLight);
            distanceInk.SetFloat("_Drive",motorLight);
        }

        void DressMillWalls()
        {
            var rolls=BenchArt("Rolls");
            var shaft=StudioCut(1050,640,722,1400);
            // X is the projected position when the camera centres on the prop.
            // Horizontal parallax moves the plane by (1-rate)*cameraX.
            void Wall(Sprite art,float rate,int order,float x,float y,float w,float h,bool flip=false)
            {
                var piece=Piece(art,rate,order,x*rate,y,w,h,Color.white);
                piece.flipX=flip;
                if(art==rolls) piece.color=new Color(.59f,.57f,.76f);
                if(art==shaft) piece.color=new Color(.61f,.62f,.78f);
                if(order<=-70) piece.sharedMaterial=distanceInk;
            }
            Wall(rolls,.58f,-74,-21.3f,-.7f,8.4f,6.1f);
            Wall(rolls,.71f,-64,-15.45f,-.22f,6.13f,5.12f,true);
            Wall(rolls,.71f,-65,-16.12f,-4.84f,6.68f,5.31f);
            Wall(rolls,.84f,-42,-24.29f,1.12f,4.98f,4.44f);
            Wall(rolls,.84f,-43,-24.35f,-2.35f,5.41f,3.98f);
            // Only the mill bay has arched recesses. The far backing extends past both camera extremes.
            Wall(BoardCut(1296,4,752,272),.54f,-72,-1.55f,1.36f,9.2f,4.05f);
            // Keep the horizon above the landing. The two belts pass in front of the window.
            Wall(LoftCut(0,0,1440,1096),.54f,-74,.25f,-2.56f,14.5f,11.1f);
            Wall(LoftCut(0,1740,1440,306),.78f,-69,.8f,-1.58f,12.3f,2.24f);
            SuspendTrim(LoftCut(1440,508,256,576),.78f,-57,-4.84f,-.41f,1.09f,2.8f);
            SuspendTrim(LoftCut(1710,510,200,574),.78f,-57,4.28f,-.56f,.56f,2.6f);
            // Let the drive belts read against a dim row of bobbins behind the flywheels.
            const float rackRate=.54f;
            Piece(DetailCut(0,1024,1024,1024),rackRate,-76,3.2f*rackRate,-4.84f,10.2f,8.6f,Color.white);
            Wall(shaft,.61f,-75,14.65f,-1.95f,6.18f,25.6f);
            Wall(shaft,.81f,-64,12.77f,-1.91f,5.42f,25.86f,true);
        }

        Sprite BoardCut(int x,int y,int w,int h)
        {
            if(!boards) boards=Resources.Load<Texture2D>("Cozy/MillBoards");
            const float size=2048;
            return Cut(boards,x/size,y/size,w/size,h/size);
        }

        Sprite MillCut(int x,int y,int width,int height)
        {
            const float size=2048;
            if(!joinery) joinery=Resources.Load<Texture2D>("Cozy/MillJoinery");
            return Cut(joinery,x/size,y/size,width/size,height/size);
        }

        Sprite plainEdge, patchedEdge, splitEdge;
        static readonly Color BenchTint=new Color(.78f,.73f,.89f);
        Texture2D benchSalvage;
        Sprite SalvagePanel(int column,int row)
        {
            if(!benchSalvage) benchSalvage=Resources.Load<Texture2D>("Cozy/BenchSalvage");
            return Cut(benchSalvage,column*.5f,row*.25f,.5f,.25f);
        }

        // Props redrawn at the size they are shown, with a soft coloured outline close to the hero's.
        // Built by tools/art/packing/bench/build.py. Do not stretch them to another size: the lines would change weight.
        Sprite BenchArt(string name) => Cut(Resources.Load<Texture2D>("Cozy/Bench/"+name),0,0,1,1);

        void PaintBench(float left,float right,float top,bool patched,bool reverse=false)
        {
            float width=right-left;
            float depth=Mathf.Clamp(width*.43f,1.38f,3.24f);
            // From the first step to the snapped table. The step beside the west wall is still the older drawing.
            if(top>=0 && left>-19 && right<=TableEnd)
            {
                string name=right==TableEnd?"Table":patched?"StepHigh":left<-16?"StepLow":"StepEast";
                Piece(BenchArt(name),1,-19,(left+right)/2,top-depth*.454f,width+.045f,depth,BenchTint);
                // The far half of the cloth lies behind the hero and the near half folds over the edge in front.
                if(name=="Table") 
                {
                    Piece(BenchArt("ClothBack"),1,-12,-8.37f,top+.07f,2.838f,.311f,BenchTint);
                    Hang(Piece(BenchArt("Cloth"),1,3,-8.37f,top-.811f,3.514f,2.027f,BenchTint),.84f,.15f,.035f);
                }
                if(name=="StepHigh") Hang(Piece(BenchArt("StepCloth"),1,3,left+1.78f,top-.493f,1.216f,1.284f,BenchTint),.8f,.08f,.022f);
                return;
            }
            var edge=reverse && !patched?splitEdge:patched?patchedEdge:plainEdge;
            Piece(edge,1,-19,(left+right)/2,top-depth*.454f,
                width+.045f,depth,BenchTint).flipX=reverse;
        }

        void BuildMill()
        {
            var atlas=Resources.Load<Texture2D>("Cozy/DormantMill");
            Sprite Region(float x,float y,float w,float h)=>Cut(atlas,x/1600,y/1600,w/1600,h/1600);
            var enamel=BenchArt("Head");
            var drum=Region(0,700,440,440);
            var timber=Region(735,700,865,440);
            var silk=Region(0,1145,798,455);
            var cab=Region(800,1145,450,455);
            var lamp=Region(1260,1145,340,455);
            var dim=new Color(.72f,.69f,.86f);
            var distant=new Color(.57f,.55f,.74f);
            var near=new Color(.26f,.22f,.4f);
            var valance=BenchArt("Valance");
            var spool=MillCut(1515,768,532,648);
            var pad=MillCut(978,771,500,240);
            var fringe=BoardCut(1788,630,258,340);
            var fall=MillCut(1040,1450,1008,598);
            var ceilingTint=new Color(.54f,.51f,.73f);
            Hang(Piece(valance,.97f,-11,-4.16f,5.62f,10.07f,3.32f,ceilingTint),.55f,.1f,.03f);
            Piece(valance,.97f,-11,5.56f,5.41f,9.67f,3.56f,ceilingTint).flipX=true;
            Piece(valance,.97f,-11,13.88f,4.82f,7.42f,3.09f,ceilingTint);
            DressMillWalls();
            var pennant=BenchArt("Pennant");
            SuspendTrim(pennant,.97f,-10,-12.4f,5.04f,.82f,1.89f);
            SuspendTrim(pennant,.97f,-10,14.35f,5.25f,.79f,1.94f);
            // Close silhouettes stay below the walkable edge and pass at different speeds.
            Piece(spool,1.12f,8,-7.46f,-2.72f,2.26f,2.99f,near,-19);
            Piece(fringe,1.12f,9,-8.03f,-3.98f,5.5f,3.87f,near,5);
            Piece(spool,1.14f,8,6.58f,-11.15f,2.33f,3.12f,near,21);
            Piece(fringe,1.09f,9,4.52f,-11.1f,6.14f,3.38f,near,-4);
            // This swag hangs behind the lift. Its left edge starts beyond the guide rail.
            Piece(fall,1,-41,13.78f,-.94f,6.68f,2.14f,distant);
            Rail(11.27f,-4.27f,.35f,7.75f,Ink,-40);
            Rail(11.28f,-4.27f,.24f,7.75f,new Color(.26f,.17f,.28f),-39);
            Piece(spool,1.12f,8,16.85f,-10.3f,1.75f,2.74f,near,-16);
            
            var lowerArt=Piece(pad,1,-9,LowerSpring,MillFloor,PadArtWidth,PadArtHeight,Color.white);
            padArtUnits=lowerArt.sprite.bounds.size.y;
            lowerPad=lowerArt.transform;
            upperPad=Piece(pad,1,-9,UpperSpring,ClothLevel,PadArtWidth,PadArtHeight,Color.white).transform;
            var details=Resources.Load<Texture2D>("Cozy/MillTrimmings");
            var bolts=Cut(details,1f/3,0,1f/3,.5f);
            var basket=Cut(details,2f/3,0,1f/3,.5f);
            var joist=Cut(details,0,.5f,1,.5f);

            Piece(bolts,1,-44,-2.59f,-6.87f,4.62f,3.17f,distant);

            Piece(bolts,1,-33,15.25f,-7.04f,3.5f,2.51f,distant);
            Piece(basket,1.18f,9,17.77f,-1.72f,2.62f,2.16f,near,-12);

            Piece(joist,.87f,-64,3.43f,5.95f,13,3.5f,distant);
            // The needle is recessed behind the walkable bench. Neither wheel has collision.
            AssembleMachine();
            Piece(enamel,MachineRate,-58,-1.2f,2.67f,13.7f,5.4f,new Color(.9f,.85f,.98f)).sharedMaterial=enamelInk;
            var wheel=Piece(BenchArt("Wheel"),MachineRate,-54,4.12f,1.85f,4.55f,4.55f,dim);
            wheel.sharedMaterial=enamelInk;
            flywheel=wheel.transform;
            foreach(float side in new[]{-1f,1f})
            {
                float x=MotorX+side*1.32f;
                Rail(x,-2.89f,.145f,10.06f,Ink,-56,null,-side*7.7f);
                for(int i=0;i<8;i++)
                {
                    var tab=Piece(glint,1,-54,x,0,.17f,.066f,new Color(.59f,.38f,.44f));
                    beltTabs.Add(tab.transform);
                }
                Rail(x+.04f,-2.89f,.023f,10.06f,new Color(.43f,.29f,.41f),-55,null,-side*7.7f);
            }

            Piece(valance,.84f,-64,11,5.3f,11,2.7f,distant).flipX=true;

            Piece(drum,1.18f,9,-9.4f,-9.4f,4.85f,4.85f,near);
            Piece(silk,1.18f,9,-.66f,-10.55f,4.8f,2.12f,near,5);
            Piece(drum,1.18f,9,14.9f,5.2f,3.6f,3.6f,near);
            Piece(valance,1.18f,9,15,-10.5f,7,2.6f,near,180);

            BoxCollider Bench(float left,float right,float y,bool patch,bool reverse=false)
            {
                var surface=Solid("Mill bench",(left+right)/2,y-.24f,right-left,.48f);
                PaintBench(left,right,y,patch,reverse);
                return surface;
            }
            upperBench=Bench(-11.33f,TableEnd,0,false);
            Bench(CarRight,17,0,false,true);
            silkDeck=Solid("Silk catch",(-4.16f+ClothEnd)/2,ClothLevel-.13f,4.56f,.26f);
            lowerPadBody=PadBody(LowerSpring,MillFloor);
            upperPadBody=PadBody(UpperSpring,ClothLevel);
            landingSilk=Group("Silk catch fringe",-1.88f,ClothLevel);
            Piece(silk,1,-18,0,-.75f,4.6f,1.69f,new Color(1,.91f,.95f)).transform.SetParent(landingSilk,false);
            // The old crossbeam hid the gap between each pulley and its support.
            var hanger=LoftCut(1920,510,124,346);
            var clasp=LoftCut(1920,862,124,150);
            foreach(float x in new[]{-4.01f,.19f})
            {
                Piece(hanger,1,-32,x,-.29f,.28f,.82f,BenchTint);
                Rail(x,-1.96f,.07f,3,Ink,-31);
                Rail(x+.016f,-1.96f,.02f,2.79f,new Color(.63f,.47f,.55f),-30);
                Piece(clasp,1,-16,x,ClothLevel-.075f,.26f,.36f,BenchTint);
                Piece(drum,1,-29,x,-.61f,.43f,.43f,dim);
            }
            Solid("Inside left leg",-4.32f,-4.9f,.38f,9.5f);
            Piece(timber,1,-39,-6,-5.02f,8.02f,3.72f,distant,77);
            Bench(-4.18f,2.5f,MillFloor,false,true);
            Bench(2.5f,5.5f,Pit,true,true);
            Bench(5.5f,CarRight,MillFloor,true,true);
            Bench(CarRight,17.2f,MillFloor,false,true);
            RaiseLowerBenches((left,right,y,patch,reverse)=>Bench(left,right,y,patch,reverse));
            var drawers=BenchArt("Drawers");
            // Only the packing station has drawers. Keep the broken apron clear of the return pulley.
            Piece(drawers,1,-22,-14.7f,-.94f,7f,2.51f,BenchTint);
            var apron=SalvagePanel(0,0);
            var serviceRack=SalvagePanel(0,1);
            var binding=SalvagePanel(1,1);
            Piece(binding,1,-18,-19.99f,-1.24f,4.09f,1.98f,BenchTint,-4);
            Piece(serviceRack,1,-20,-.64f,-9.7f,5.83f,2.87f,BenchTint);
            Piece(binding,1,-18,6.79f,-9.28f,2.63f,2.06f,BenchTint,-6).flipX=true;
            Piece(apron,1,-21,13.98f,-1.76f,6.41f,2.94f,BenchTint).flipX=true;
            Piece(SalvagePanel(1,3),1,-18,14.01f,-1.85f,5.28f,3.22f,BenchTint,-3);
            var brace=DetailCut(1160,0,840,1024);
            void Support(float x,float top,float width,float height,bool reverse)
            {
                Piece(brace,1,-21,x,top-.085f-height*.5f,width,height,Color.white).flipX=reverse;
            }
            Support(-3.465f,NookHigh,1.43f,1.78f,false);
            Support(-2.05f,NookLow,1.4f,.8f,true);
            Support(6.925f,HumpTop,1.15f,.8f,false);
            Rail(6.4f,-10.15f,22,2.4f,Ink,-35);
            Piece(joist,1,-32,8.52f,-9.61f,11.75f,2.24f,distant);
            Piece(joist,1,-33,-1.49f,-9.49f,8.69f,2.12f,distant);


            Rail(18.95f,-2,4,25,Ink,-44);
            Solid("East wall",17.25f,-2,.5f,23);
            Piece(StudioCut(522,0,528,625),1,-28,16.03f,1.41f,2.03f,2.97f,Color.white);
            Shine(16.03f,2.48f,Lilac,1.37f).sortingOrder=-27;

            motor=Piece(highSpeedWheel,1,-17,MotorX,Pit+.68f,1.48f,1.48f,dim).transform;
            tightKnot=Cut(details,0,0,1f/3,.5f);
            knot=Piece(tightKnot,1,-7,MotorX,Pit+.66f,1.88f,1.46f,Color.white);

            looseKnot=BoardCut(1040,982,484,280);
            finalLoop=BoardCut(1530,982,484,280);
            for(tiesCut=2;tiesCut>=0;tiesCut--) DrawTies();
            tiesCut=0;
            foreach(float x in new[]{CarLeft+.14f,CarRight-.14f})
            {
                Rail(x,-1.6f,.12f,13.2f,Ink,-38);
                Rail(x,-1.6f,.047f,13.2f,new Color(.52f,.36f,.46f),-37);
                Piece(drum,1,-35,x,3.45f,.74f,.74f,dim);
            }
            cage=Group("Mill cage",0,0);
            Piece(cab,1,-14,CarCentre,.69f,2.48f,2.4f,Color.white).transform.SetParent(cage,false);
            indicator=Piece(lamp,1,-14,7.78f,MillFloor+.49f,.62f,1.04f,Color.white);
            carDeck=Solid("Mill lift",CarCentre,-.1f,CarRight-CarLeft,.2f);
            leftGate=Solid("Bridge gate",CarLeft-.06f,.92f,.12f,1.88f);
            rightGate=Solid("Exit gate",CarRight+.06f,.92f,.12f,1.88f);
            clothBridge=Solid("Return ribbon",(TableEnd+CarLeft)/2,-.11f,CarLeft-TableEnd,.22f);
            road=Group("Unrolling fabric",CarLeft,0);
            float span=(CarLeft-TableEnd)/3;
            for(int i=0;i<3;i++)
                Piece(silk,1,-18,-span*(i+.5f),-.44f,span+.04f,1,dim).transform.SetParent(road,false);
            foreach(float x in new[]{CarLeft,CarRight})
            {
                var bar=Group("Station rail",x,0);
                Rail(0,.64f,.11f,1.28f,Ink,-9,bar);
                Rail(0,.64f,.063f,1.28f,new Color(.75f,.41f,.33f),-8,bar);
                Piece(drum,1,-7,0,1.29f,.28f,.28f,dim).transform.SetParent(bar,false);
                stationRails.Add(bar);
            }
            localGlow=Halo("Reflected light",new Color(1,.43f,.52f,.18f),3.8f);
            localGlow.sortingOrder=-4;
        }
    }
}
