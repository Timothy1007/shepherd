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

        void ResetMill(ISet<string> keys=null)
        {
            bridgeReady=keys!=null && keys.Contains(BridgeKey);
            repaired=bridgeReady || (keys!=null && keys.Contains(RepairKey));
            bridgeAmount=bridgeReady?1:0;
            carY=carTarget=bridgeReady?0:MillFloor;
            millRiding=false;
            bounceTime=driveTurn=0;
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

        void RepairMill()
        {
            repaired=true;
            PlaceCar();
            Scatter(MotorX,Pit+.47f);
            ProgressChanged(RepairKey);
            discovery="皮帶轉起來了，右邊的升降機能用了";
            packingMessage=1.65f;
        }

        bool OnMillCar => Mathf.Abs(Route.Position.x-CarCentre)<1.08f && Mathf.Abs(Route.Position.y-carY)<.12f;
        bool CanCallMill => carY==0 ? Near(CarCentre,MillFloor,1.85f) :
            Near(CarRight,0,1.38f) || Near(CarLeft,0,1.38f);

        string MillHint()
        {
            if(!repaired && Near(MotorX,Pit,1.36f)) return "J　打散卡住輪子的線團";
            if(millRiding || CarMoving || !Player.Grounded) return "";
            if(repaired && CanCallMill) return "E　叫回升降機";
            if(!OnMillCar) return "";
            if(!repaired) return "左邊的傳動輪卡住了";
            return carY==0?"E　下降":"E　搭升降機";
        }

        void StepMill(SideInput input,float dt)
        {
            if(bridgeReady && bridgeAmount<1)
            {
                bridgeAmount=Mathf.MoveTowards(bridgeAmount,1,dt/UnrollSeconds);
                PlaceCar();
            }
            if(input.Use && repaired && Player.Grounded && !CarMoving && (OnMillCar || CanCallMill))
            {
                millRiding=OnMillCar;
                carTarget=carY==0?MillFloor:0;
                Route.Feedback(FactorySound.PutDown);
            }
            if(CarMoving)
            {
                carY=Mathf.MoveTowards(carY,carTarget,dt*(-MillFloor/RideSeconds));
                if(millRiding)
                {
                    float x=Mathf.MoveTowards(Route.Position.x,CarCentre,dt*2);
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
                if(millRiding) return;
            }
            if(input.X!=0) facing=input.X>0?1:-1;
            bool airborne=!Player.Grounded;
            Player.Step(dt,Vector3.right*input.X,input.Jump,SideSpeed);
            if(airborne && Player.Grounded && Mathf.Abs(Route.Position.y-ClothLevel)<.08f) bounceTime=.55f;
            if(Route.Position.y<Pit-1) Player.Teleport(new Vector3(1,MillFloor+.05f,Lane),90);
        }

        float MillCameraLevel()
        {
            var p=Route.Position;
            // Lower the gaze before the edge. During a fall track the feet instead of the last grounded level.
            float y=Mathf.Min(Player.GroundLevel,p.y);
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
            if(repaired) driveTurn=Mathf.Repeat(driveTurn+dt*(CarMoving?54:17),360);
            float turn=repaired?driveTurn:1.15f*Mathf.Sin(clock*1.8f);
            flywheel.localRotation=Quaternion.Euler(0,0,-turn);
            // Match a full revolution to twelve belt pitches to avoid a jump at the wrap.
            for(int i=0;i<beltTabs.Count;i++)
            {
                float side=i<8?-1:1;
                float distance=Mathf.Repeat(i+side*turn/30,8);
                float y=1.81f-distance*1.22f;
                beltTabs[i].localPosition=new Vector3(MotorX+side*(1.32f+(y+2.89f)*.135f),y,0);
            }
            motor.localRotation=Quaternion.Euler(0,0,-turn*3);
            bounceTime=Mathf.Max(0,bounceTime-dt);
            landingSilk.localScale=new Vector3(1,1+.15f*bounceTime*Mathf.Sin(30*bounceTime),1);
            localGlow.transform.position=character.transform.position+Vector3.down*.26f;
            localGlow.enabled=unwrapped;
        }
    }
}
