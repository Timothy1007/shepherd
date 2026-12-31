using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // One air for the whole packing room. A slow draught crosses it from left to right, and the hero drags and pushes
    // the air nearby. Cloth, thread, hanging trims and dust all read the same value, so a gust visibly travels through.
    public sealed partial class GiftShelfStudy
    {
        // Air is kept in half-metre cells along the room, in two rows: the tables above and the mill floor below.
        const float AirLeft=-24, AirCell=.5f, AirSplit=-2;
        const int AirCells=88;
        // How far the hero's body moves air, how strong that is beside the draught, and how fast it calms.
        const float WakeReach=1.3f, WakeStrength=1.5f, WakeCalm=.65f;
        const float LandingReach=2.1f, LandingSpeed=7, LandingLeast=2;

        readonly float[,] wake=new float[2,AirCells];
        float fallingSpeed;

        // A cloth is pinned along its top. Below that it leans with the air and a small ripple runs down it.
        sealed class Drape
        {
            public SpriteRenderer art;
            public float x, y, width, pinned, reach, ripple, lean, velocity, phase;
        }

        readonly List<Drape> drapes=new List<Drape>();
        MaterialPropertyBlock drapeBlock;
        static readonly int SwayKey=Shader.PropertyToID("_Sway");

        // Pinned is the height of the fixed line, measured from the bottom of the drawing. Reach and ripple are metres.
        // Only drawings with their own texture can sway, because the shader reads beside the cloth.
        void Hang(SpriteRenderer art,float pinned,float reach,float ripple)
        {
            var at=art.transform.localPosition;
            drapes.Add(new Drape
            {
                art=art, x=at.x, y=at.y, width=art.bounds.size.x, pinned=pinned, reach=reach, ripple=ripple,
                phase=drapes.Count*1.9f
            });
        }

        // Metres per second, roughly. The swell takes about five seconds to cross the screen, then leaves a quiet gap.
        float Draught(float x)
        {
            float swell=Mathf.Max(0,Mathf.Sin(clock*.55f-x*.2f));
            return .1f+.72f*swell*swell+.1f*Mathf.Sin(clock*1.7f-x*.9f);
        }

        public float AirAt(float x,float y)
        {
            int row=y>AirSplit?0:1;
            float cell=Mathf.Clamp((x-AirLeft)/AirCell,0,AirCells-1.001f);
            int left=(int)cell;
            return Draught(x)*(row==0?1:.6f)+Mathf.Lerp(wake[row,left],wake[row,left+1],cell-left);
        }

        void CalmAir()
        {
            System.Array.Clear(wake,0,wake.Length);
            fallingSpeed=0;
            foreach(var drape in drapes) drape.lean=drape.velocity=0;
        }

        void StirAir(float dt)
        {
            if(dt<=0) return;
            var foot=Player.transform.position;
            int row=foot.y>AirSplit?0:1;
            bool landing=Player.Grounded && fallingSpeed>LandingLeast;
            float impact=Mathf.Min(1,fallingSpeed/LandingSpeed);
            fallingSpeed=Player.Grounded?0:Mathf.Max(0,-Player.Velocity.y);
            float drag=Mathf.Clamp(Player.Velocity.x/SideSpeed,-1.3f,1.3f)*WakeStrength;
            float calm=Mathf.Exp(-dt/WakeCalm), follow=1-Mathf.Exp(-dt*9);
            for(int i=0;i<AirCells;i++)
            {
                wake[0,i]*=calm;
                wake[1,i]*=calm;
                float gap=AirLeft+i*AirCell-foot.x;
                float near=1-Mathf.Abs(gap)/WakeReach;
                if(near>0 && Mathf.Abs(drag*near)>Mathf.Abs(wake[row,i]))
                    wake[row,i]=Mathf.Lerp(wake[row,i],drag*near,follow);
                float push=1-Mathf.Abs(gap)/LandingReach;
                if(landing && push>0) wake[row,i]+=Mathf.Sign(gap)*push*impact*WakeStrength;
            }
        }

        void MoveDrapes(float dt)
        {
            if(drapeBlock==null) drapeBlock=new MaterialPropertyBlock();
            float step=Mathf.Min(.033f,dt);
            foreach(var drape in drapes)
            {
                float air=AirAt(drape.x,drape.y);
                // Heavier than thread: it follows late and swings past once before it settles.
                drape.velocity+=((air*drape.reach-drape.lean)*30-4.4f*drape.velocity)*step;
                drape.lean=Mathf.Clamp(drape.lean+drape.velocity*step,-drape.reach*2,drape.reach*2);
                drape.phase+=step*(1.3f+1.5f*Mathf.Abs(air));
                float turned=drape.art.flipX?-1:1;
                float ripple=drape.ripple*(.35f+Mathf.Min(1.2f,Mathf.Abs(air)));
                drape.art.GetPropertyBlock(drapeBlock);
                drapeBlock.SetVector(SwayKey,new Vector4(turned*drape.lean/drape.width,ripple/drape.width,
                    drape.pinned,drape.phase));
                drape.art.SetPropertyBlock(drapeBlock);
            }
        }
    }
}