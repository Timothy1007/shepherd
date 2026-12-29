using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // Local room x=0 is world x=-11. Keep the opening and the dispatch rooms in their existing lanes.
        const float TableEnd=-3.5f, ClothEnd=.4f, ClothLevel=-3.4f, MillFloor=-8f, Pit=MillFloor-.5f;
        const float MotorX=4.25f, CarLeft=8f, CarRight=10.4f, CarCentre=(CarLeft+CarRight)/2;
        const float MillExit=16.45f, TagX=11.36f, RideSeconds=3.6f, UnrollSeconds=1.25f;
        const string RepairKey="millDrive", BridgeKey="millBridge";
        bool repaired, millRiding, bridgeReady;
        float carY, carTarget, bridgeAmount, driveTurn, bounceTime;
        BoxCollider carDeck, clothBridge, leftGate, rightGate;
        readonly List<Transform> beltTabs=new List<Transform>();
        readonly List<Transform> stationRails=new List<Transform>();
        Transform cage, road, motor, flywheel, landingSilk;
        SpriteRenderer knot, indicator, localGlow;
        bool CarMoving => carY!=carTarget;

        const float LowerSpring=1.32f, UpperSpring=-2.82f;
        // Leave time above the receiving ledge to steer even at 30 fps.
        const float SpringClearance=1.28f, PadPulseSeconds=.25f, PadInset=.19f;
        Transform lowerPad, upperPad;
        BoxCollider silkDeck, upperBench;
        bool springAir;
        float springFloor, padPulse, liftRequest;
        bool OnSpring(float x,float y)=>Player.Grounded && Near(x,y,.68f);

        void PreviewMill()
        {
            ResetSide();
            enteringChute=false;
            passedSortingDesk=true;
            level=levelSpeed=0;
            previousX=trackingX=-7.95f;
            Player.Teleport(new Vector3(trackingX,.02f,Lane),90);
            discovery="F5　重試斷桌　　R　從輸送通道開始　　F8　讀取存檔";
            packingMessage=3;
        }

        void SpringStep(SideInput input,float dt)
        {
            if(input.X!=0) facing=input.X>0?1:-1;
            bool lower=OnSpring(LowerSpring,MillFloor);
            bool launch=input.Jump && (lower || OnSpring(UpperSpring,ClothLevel));
            if(launch)
            {
                springFloor=lower?MillFloor:ClothLevel;
                padPulse=PadPulseSeconds;
                springAir=true;
                Player.SpringLaunch((lower?ClothLevel:0)-springFloor+SpringClearance);
                Scatter(Route.Position.x,springFloor+.12f);
            }
            if(springAir)
            {
                // Let the player cross the lip from below. Restore contact before descending.
                float feet=Route.Position.y;
                silkDeck.enabled=feet>=ClothLevel;
                upperBench.enabled=feet>=0;
                clothBridge.enabled=bridgeAmount>=1 && feet>=0;
            }
            bool airborne=!Player.Grounded;
            if(!launch) StepFlight(input,dt);
            Player.Step(dt,Vector3.right*input.X,input.Jump && !launch && !Flying,SideSpeed);
            if(airborne && Player.Grounded && Mathf.Abs(Route.Position.y-ClothLevel)<.08f) bounceTime=.55f;
            if(Route.Position.y<Pit-1) Player.Teleport(new Vector3(1,MillFloor+.05f,Lane),90);
            if(springAir && (Player.Grounded || Route.Position.y<springFloor-.1f))
            {
                springAir=false;
                silkDeck.enabled=upperBench.enabled=true;
                clothBridge.enabled=bridgeAmount>=1;
            }
        }

        void ResetMill(ISet<string> keys=null)
        {
            bridgeReady=keys!=null && keys.Contains(BridgeKey);
            repaired=bridgeReady || (keys!=null && keys.Contains(RepairKey));
            bridgeAmount=bridgeReady?1:0;
            carY=carTarget=bridgeReady?0:MillFloor;
            millRiding=false;
            silkDeck.enabled=upperBench.enabled=true;
            springAir=false;
            liftRequest=padPulse=bounceTime=driveTurn=shaftSpeed=0;
            tiesCut=tailSide=0;
            DrawTies();
            PlaceCar();
        }

        void PlaceCar()
        {
            const float depth=.2f;
            carDeck.transform.position=new Vector3(CarCentre,carY-depth*.5f,Lane);
            // Downstairs the floor remains walkable even while the lift is away.
            carDeck.enabled=carY==0;
            cage.localPosition=Vector3.up*carY;
            clothBridge.enabled=bridgeAmount>=1;
            leftGate.enabled=!clothBridge.enabled || carY!=0;
            rightGate.enabled=carY!=0;
            stationRails[0].gameObject.SetActive(leftGate.enabled);
            stationRails[1].gameObject.SetActive(rightGate.enabled);
            road.localScale=new Vector3(Mathf.Max(.0001f,bridgeAmount),1,1);
            knot.enabled=!repaired;
            indicator.color=repaired?new Color(.63f,1,.88f):new Color(.46f,.37f,.52f);
            Physics.SyncTransforms();
        }

        Sprite tightKnot, looseKnot, finalLoop;
        int tiesCut, tailSide;
        const float TailOffset=.67f;
        float KnotX=>MotorX+tailSide*TailOffset;

        void LoosenDrive(float x)
        {
            if(tiesCut==2)
            {
                if((x-MotorX)*tailSide<.34f) return;
                RepairMill();
                return;
            }
            if(++tiesCut==2)
            {
                tailSide=x<MotorX?1:-1;
                discovery=tailSide>0?"鬆線甩到了右邊！":"鬆線甩到了左邊！";
                packingMessage=1.3f;
            }
            MillScatter(new Vector3(MotorX,Pit+.48f,0),false);
            Strike(MotorX,Pit+.62f,FactorySound.Cloth,HitHold);
            Flash(knot);
            DrawTies();
        }

        void DrawTies()
        {
            knot.sprite=tiesCut==0?tightKnot:tiesCut==1?looseKnot:finalLoop;
            float width=tiesCut==2?.91f:1.88f;
            float height=tiesCut==2?.8f:1.46f;
            var size=knot.sprite.bounds.size;
            knot.transform.localScale=new Vector3(width/size.x,height/size.y,1);
            knot.transform.localPosition=new Vector3(KnotX,Pit+.66f,0);
            knot.color=tiesCut==0?new Color(.81f,.72f,.82f):Color.white;
        }

        void RepairMill()
        {
            repaired=true;
            PlaceCar();
            MillScatter(new Vector3(KnotX,Pit+.47f,0),false);
            Strike(KnotX,Pit+.62f,FactorySound.Cloth,BreakHold);
            ProgressChanged(RepairKey);
            discovery="皮帶轉起來了，右邊的升降機能用了";
            packingMessage=1.65f;
        }

        // Include the station lamp on the lower landing and both visible deck edges.
        const float BoardingMargin=.16f, LampApproach=.5f, UseBuffer=.22f;
        bool OnMillCar => Mathf.Abs(Route.Position.y-carY)<.16f &&
            Route.Position.x>=CarLeft-(carY==MillFloor?LampApproach:BoardingMargin) &&
            Route.Position.x<=CarRight+BoardingMargin;
        bool CanCallMill => carY==0 ? Near(CarCentre,MillFloor,1.85f) :
            Near(CarRight,0,1.38f) || Near(CarLeft,0,1.38f);

        string MillHint()
        {
            if(OnSpring(LowerSpring,MillFloor) || OnSpring(UpperSpring,ClothLevel))
                return "空白鍵　彈跳　　← →　空中移動";
            if(!repaired && Near(MotorX,Pit,1.36f))
                return tiesCut==2?"繞到線頭那側　J　挑開最後一圈":"J　挑鬆卡住輪子的線結";
            if(millRiding || CarMoving || !Player.Grounded) return "";
            if(repaired && CanCallMill) return "E　叫回升降機";
            if(!OnMillCar) return "";
            if(!repaired) return "左邊傳動輪還有線　J　挑鬆後換邊解開";
            return carY==0?"E　下降":"E　搭升降機";
        }

        const float RailInset=.29f; // Keep both feet inside the rails, without centring the rider.
        float carWalk;

        void StepMill(SideInput input,float dt)
        {
            if(bridgeReady && bridgeAmount<1)
            {
                bridgeAmount=Mathf.MoveTowards(bridgeAmount,1,dt/UnrollSeconds);
                PlaceCar();
            }
            liftRequest=Mathf.Max(0,liftRequest-dt);
            if(input.Use && repaired && !CarMoving && Mathf.Abs(Route.Position.x-CarCentre)<2.6f)
                liftRequest=UseBuffer;
            if(liftRequest>0 && Player.Grounded && !CarMoving && (OnMillCar || CanCallMill))
            {
                liftRequest=0;
                millRiding=OnMillCar;
                carWalk=0;
                carTarget=carY==0?MillFloor:0;
                Route.Feedback(FactorySound.PutDown);
            }
            if(CarMoving)
            {
                carY=Mathf.MoveTowards(carY,carTarget,dt*(-MillFloor/RideSeconds));
                if(millRiding)
                {
                    if(input.X!=0) facing=input.X>0?1:-1;
                    float step=input.X*SideSpeed*dt;
                    float x=Mathf.Clamp(Route.Position.x+step,CarLeft+RailInset,CarRight-RailInset);
                    carWalk=dt>0?(x-Route.Position.x)/dt:0;
                    Player.Teleport(new Vector3(x,carY+.015f,Lane),90*facing);
                }
                if(!CarMoving)
                {
                    millRiding=false;
                    Route.Feedback(FactorySound.Success);
                    if(carY==0 && !bridgeReady)
                    {
                        bridgeReady=true;
                        ProgressChanged(BridgeKey);
                    }
                }
                PlaceCar();
                if(millRiding) { Flying=false; return; }
            }
            SpringStep(input,dt);
        }

        float MillCameraLevel()
        {
            var p=Route.Position;
            // Lower the gaze before the edge. During a fall track the feet instead of the last grounded level.
            if(springAir) return p.y;
            float y=Mathf.Min(Player.GroundLevel,p.y);
            if(facing<0 && (Mathf.Abs(y-ClothLevel)<.1f || y>-.15f)) return y;
            if(p.x<UpperSpring+.73f && Mathf.Abs(y-ClothLevel)<.1f) return y;
            if(!bridgeReady && y>-.15f && p.x<1)
                y-=2.94f*Mathf.SmoothStep(0,1,(p.x-TableEnd+3.1f)/2.6f);
            else if(Mathf.Abs(y-ClothLevel)<.09f)
                y-=3.93f*Mathf.SmoothStep(0,1,(p.x-ClothEnd+3.45f)/2.68f);
            if(!bridgeReady && p.y<-.15f && p.y>ClothLevel && p.x<1) y=Mathf.Min(y,-2.94f);
            if(p.y<ClothLevel-.09f && p.y>MillFloor && p.x<3) y=Mathf.Min(y,ClothLevel-3.93f);
            // Keep the top of the ears in frame even if the player jumps from the lip.
            return millRiding?carY:Mathf.Max(y,p.y-4.03f);
        }

        void TurnMill(float dt)
        {
            var foot=character.transform.position;
            var pal=companion.transform.position;
            floorInk.SetVector("_Foot",new Vector4(foot.x,foot.y,0,1));
            floorInk.SetVector("_Friend",new Vector4(pal.x,pal.y,0,MofuPresent?1:0));
            if(!repaired && tiesCut>0)
                knot.transform.localRotation=Quaternion.Euler(0,0,tailSide*18+6*Mathf.Sin(clock*6));
            else knot.transform.localRotation=Quaternion.identity;
            float speed=repaired?(CarMoving?LiftSpeed:SewingSpeed):0;
            shaftSpeed=Mathf.MoveTowards(shaftSpeed,speed,dt*StartAcceleration);
            driveTurn=Mathf.Repeat(driveTurn+dt*shaftSpeed,360);
            float turn=driveTurn;
            RunStitches(turn);
            flywheel.localRotation=Quaternion.Euler(0,0,-turn);
            // Match a full revolution to twelve belt pitches to avoid a jump at the wrap.
            for(int i=0;i<beltTabs.Count;i++)
            {
                float side=i<8?-1:1;
                float distance=Mathf.Repeat(i+side*turn/30,8);
                float y=1.81f-distance*1.22f;
                beltTabs[i].localPosition=new Vector3(MotorX+side*(1.32f+(y+2.89f)*.135f),y,0);
            }
            padPulse=Mathf.Max(0,padPulse-dt);
            AnimatePad(lowerPad);
            AnimatePad(upperPad);
            void AnimatePad(Transform pad)
            {
                float floor=pad==lowerPad?MillFloor:ClothLevel;
                // Sunk into the floor: feet stand at floor level, so only the soft top may show above it.
                float pulse=.012f*Mathf.Sin(clock*4)-PadInset;
                // It swells upward as it throws the pillow.
                if(Mathf.Abs(floor-springFloor)<.1f && padPulse>0)
                    pulse+=.2f*Mathf.Sin(padPulse/PadPulseSeconds*Mathf.PI);
                pad.localPosition=new Vector3(pad.localPosition.x,floor+pulse,0);
            }
            motor.localRotation=Quaternion.Euler(0,0,-turn*3);
            bounceTime=Mathf.Max(0,bounceTime-dt);
            landingSilk.localScale=new Vector3(1,1+.15f*bounceTime*Mathf.Sin(30*bounceTime),1);
            localGlow.transform.position=character.transform.position+Vector3.down*.26f;
            localGlow.enabled=true;
        }
    }
}
