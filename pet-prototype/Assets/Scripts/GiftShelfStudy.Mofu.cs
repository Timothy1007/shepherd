using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        Sprite hoverBody, ridingBody, worriedBody, closedBody, risingBody, happyBody;
        MeshRenderer tailRenderer;
        Mesh tailMesh;
        Material tailInk;
        // Rows as well as columns are needed: a long diagonal across the full height creases the outline.
        const int TailGrid=36, TailPitch=TailGrid+1;
        readonly Vector3[] tailVertices=new Vector3[TailPitch*TailPitch];
        readonly float[] tailRadius=new float[TailPitch*TailPitch];
        float plumeDirection, tailSpeed, tailPhase, tailBeat;
        int carryFacing;
        const float PoseWidth=.99f, RidingWidth=.76f;

        void BuildMofuTail()
        {
            hoverBody=motionArt[0];
            var poses=Resources.Load<Texture2D>("Cozy/MofuPose");
            worriedBody=Cut(poses,0,0,.5f,.328f);
            closedBody=Cut(poses,.5f,0,.5f,.328f);
            risingBody=Cut(poses,.5f,.33f,.5f,.324f);
            happyBody=Cut(poses,.5f,.655f,.5f,.345f);
            ridingBody=Cut(poses,0,524f/800,304f/800,276f/800);
            var layer=new GameObject("Mofu tail");
            layer.transform.SetParent(companion.transform,false);
            tailMesh=new Mesh {name="Mofu tail"};
            tailMesh.MarkDynamic();
            var uv=new Vector2[tailVertices.Length];
            var colours=new Color[uv.Length];
            var triangles=new int[TailGrid*TailGrid*6];
            for(int y=0;y<TailPitch;y++)
            for(int x=0;x<TailPitch;x++)
            {
                int v=y*TailPitch+x;
                uv[v]=new Vector2(x,y)/TailGrid;
                tailRadius[v]=(uv[v]-Vector2.one*.5f).magnitude;
                colours[v]=Color.white;
                if(x==TailGrid || y==TailGrid) continue;
                int k=(y*TailGrid+x)*6;
                triangles[k]=v;
                triangles[k+1]=triangles[k+3]=v+TailPitch;
                triangles[k+2]=triangles[k+5]=v+1;
                triangles[k+4]=v+TailPitch+1;
            }
            tailMesh.vertices=tailVertices;
            tailMesh.uv=uv;
            tailMesh.colors=colours;
            tailMesh.triangles=triangles;
            layer.AddComponent<MeshFilter>().sharedMesh=tailMesh;
            tailInk=new Material(haze);
            tailInk.SetTexture("_MainTex",Resources.Load<Texture2D>("Cozy/MofuTail"));
            tailInk.SetFloat("_PlumeStrength",.00001f);
            tailInk.SetVector("_PlumeHalfSize",new Vector4(320,320,0,0));
            tailRenderer=layer.AddComponent<MeshRenderer>();
            tailRenderer.sharedMaterial=tailInk;
            tailRenderer.enabled=false;
        }

        // Hip below the wing on each source drawing, in fractions of the cell width from its centre.
        Vector2 TailSocket(Sprite pose)
        {
            if(pose==ridingBody) return new Vector2(24,-76)/304;
            if(pose==worriedBody) return new Vector2(-22,-78)/400;
            if(pose==closedBody) return new Vector2(-49,-79)/400;
            if(pose==risingBody) return new Vector2(-76,-32)/400;
            if(pose==happyBody) return new Vector2(-40,-63)/400;
            if(pose==motionArt[4]) return new Vector2(-24,-28)/256;
            if(pose==motionArt[5]) return new Vector2(-27,-27)/256;
            if(pose==motionArt[6]) return new Vector2(-29,-28)/256;
            if(pose==motionArt[7]) return new Vector2(-31,-29)/256;
            if(pose==motionArt[8]) return new Vector2(-11,-54)/256;
            if(pose==motionArt[9]) return new Vector2(-20,-54)/256;
            if(pose==motionArt[10]) return new Vector2(-40,-52)/256;
            if(pose==motionArt[11]) return new Vector2(-46,-50)/256;
            return new Vector2(-5,-77)/256;
        }

        void SwingTail(float dt)
        {
            var pose=companion.sprite;
            bool riding=pose==ridingBody, bound=!Rescued;
            bool chase=pose==motionArt[4] || pose==motionArt[5] || pose==motionArt[6] || pose==motionArt[7];
            tailRenderer.enabled=companion.enabled;
            tailRenderer.sortingOrder=-1;
            float sign=Mathf.Sign(companion.transform.localScale.x);
            if(bound) plumeDirection=sign;
            plumeDirection=Mathf.MoveTowards(plumeDirection,sign,dt*9);
            tailSpeed=Mathf.MoveTowards(tailSpeed,chase?1:0,dt*6);
            tailBeat=Mathf.MoveTowards(tailBeat,riding?1:0,dt*7);
            tailPhase=Mathf.Repeat(tailPhase+dt*Mathf.Lerp(3.35f,12,tailBeat),2*Mathf.PI);
            var hip=TailSocket(pose)*pose.bounds.size.x;
            // Twist rings about the centre instead of shearing columns. Every radius keeps its length.
            float diameter=.79f/Mathf.Abs(companion.transform.localScale.x);
            float amplitude=bound?2:Mathf.Lerp(7,21,tailBeat);
            float rest=bound?16:Mathf.Lerp(26,13,tailSpeed);
            float side=Mathf.Sign(plumeDirection);
            float turn=1-Mathf.Abs(plumeDirection);
            for(int v=0;v<tailVertices.Length;v++)
            {
                float lag=tailRadius[v]*2;
                float sweep=Mathf.Lerp(rest+amplitude*Mathf.Sin(tailPhase-lag),-68,turn);
                float angle=sweep*Mathf.Deg2Rad;
                float c=Mathf.Cos(angle), s=Mathf.Sin(angle);
                float u=(float)(v%TailPitch)/TailGrid-.5f, w=(float)(v/TailPitch)/TailGrid-.5f;
                float x=u*c-w*s, y=u*s+w*c;
                // The tip follows through behind the back on a turn. Flatten the arc at speed.
                x*=side*sign*(1+tailSpeed*.14f-.28f*turn);
                y*=1-.39f*tailSpeed;
                tailVertices[v]=new Vector3(hip.x+x*diameter,hip.y+y*diameter,0);
            }
            tailMesh.vertices=tailVertices;
            tailMesh.RecalculateBounds();
        }

        void DrawCarry(float dt)
        {
            const float approach=.23f, release=.22f;
            bool reaching=holdingJump && !Player.Grounded && flightLeft>0 && recoil<=0 && Player.Velocity.y>0;
            float target=Flying?1:reaching?.78f:0;
            if(flightLean<.44f || Flying || carryFacing==0) carryFacing=facing;
            flightLean=Mathf.MoveTowards(flightLean,target,dt/(target>flightLean?approach:release));
            if(flightLean<=0) return;

            // Cross above the ears before descending from behind. Extend neither paw during the approach.
            var head=character.transform.position;
            float height=character.sprite.bounds.size.y*character.transform.localScale.y;
            int sign=carryFacing;
            float level=character.sprite==acts[0]?.354f:.345f;
            float origin=head.y+height*level+RidingWidth*104f/304;
            var seat=new Vector2(head.x-sign*.047f,origin);
            var above=seat+new Vector2(-sign*.39f,.29f);
            float gather=Mathf.SmoothStep(0,1,Mathf.Min(1,flightLean/.56f));
            float settle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.73f,1,flightLean));
            var start=(Vector2)companion.transform.position;
            start.y=Mathf.Lerp(start.y,Mathf.Max(start.y,origin+.22f),gather);
            var at=Vector2.Lerp(Vector2.Lerp(start,above,gather),seat,settle);
            if(flightLean<.965f || swing>0)
            {
                if(flightLean>.48f && swing<=0)
                    PoseMofu(hoverBody,-sign,at,0,.845f);
                else PutMofu(at,0);
                return;
            }
            companion.sortingOrder=2;
            PoseMofu(ridingBody,-sign,at,0,RidingWidth);
        }
    }
}

