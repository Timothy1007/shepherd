using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        // These decorations live outside the hit list and have no colliders.
        sealed class Seam
        {
            public Transform root;
            public float phase, bend, velocity;
            public bool hanging;
        }
        readonly List<Seam> seams=new List<Seam>();
        readonly Transform[] sheaves=new Transform[2];
        Transform ropeLadder;
        Sprite handwheel, ladderArt, stitcher;
        float ladderFlex;

        void PrepareSpindles()
        {
            var parts=Resources.Load<Texture2D>("Cozy/SpindleParts");
            stitcher=Cut(parts,.502f,0,.49f,.49f);
            handwheel=Cut(parts,.51f,.51f,.48f,.49f);
            ladderArt=Cut(parts,.073f,.097f,.354f,.152f);
        }

        void RigLadder()
        {
            ropeLadder=Group("Braided ladder",-7.2f,3.3f);
            foreach(int side in new[]{-1,1})
            {
                float x=side*.495f;
                Rail(x,-1.65f,.095f,3.3f,Ink,-25,ropeLadder);
                Rail(x,-1.65f,.058f,3.3f,new Color(.74f,.48f,.38f),-24,ropeLadder);
                Rail(x-.013f,-1.65f,.016f,3.3f,Rim,-23,ropeLadder);
            }
            for(int i=0;i<10;i++)
                Piece(ladderArt,1,-16,0,i*.31f-3.01f,1.31f,.225f,Color.white).transform.SetParent(ropeLadder,false);
        }

        void RigCab()
        {
            for(int i=0;i<2;i++)
            {
                float x=-3+(i==0?-1.05f:1.05f);
                var sr=Piece(handwheel,1,-17,x,2.88f,.59f,.59f,Color.white);
                sheaves[i]=sr.transform;
                sr.transform.SetParent(lift,false);
            }
        }

        void BuildSeams()
        {
            var sheet=Resources.Load<Texture2D>("Cozy/SeamGarden");
            var leaf=Cut(sheet,.07f,.04f,.37f,.409f);
            var bell=Cut(sheet,.61f,.047f,.29f,.42f);
            var loop=Cut(sheet,.01f,.67f,.48f,.212f);
            var tail=Cut(sheet,.64f,.51f,.28f,.48f);
            void Plant(Sprite art,float x,float y,float h,bool reverse=false)
            {
                bool hanging=art==tail;
                var pivot=Group("Cloth at seam",x,y);
                float w=h*art.bounds.size.x/art.bounds.size.y;
                var spr=Piece(art,1,hanging?-20:-10,0,(hanging?-.48f:.47f)*h,w,h,
                    hanging?new Color(.68f,.52f,.67f):new Color(.64f,.7f,.86f));
                spr.transform.SetParent(pivot,false);
                spr.flipX=reverse;
                seams.Add(new Seam{root=pivot,phase=seams.Count*2.39f,hanging=hanging});
            }
            Plant(leaf,-21.55f,0,.48f);
            Plant(loop,-19.79f,0,.17f);
            Plant(leaf,-18.46f,0,.28f,true);
            Plant(bell,-16.22f,.55f,.6f);
            Plant(leaf,-16.48f,.55f,.26f);
            Plant(loop,-13.53f,1.09f,.2f);
            Plant(tail,-13.39f,1.06f,.66f);
            Plant(leaf,-11.73f,.54f,.33f);
            Plant(loop,-9.53f,0,.19f);
            Plant(bell,-8.28f,0,.48f,true);
            Plant(leaf,-6.67f,0,.26f);
            Plant(leaf,-4.57f,0,.32f,true);
            Plant(loop,-2.3f,0,.18f);
            Plant(bell,.38f,.58f,.54f);
            Plant(leaf,.12f,.58f,.27f);
            Plant(loop,2.65f,1.09f,.18f);
            Plant(leaf,5.38f,.53f,.37f);
            Plant(bell,7.99f,0,.55f,true);
            Plant(leaf,-9.23f,3.3f,.35f);
            Plant(loop,-6.55f,3.3f,.17f);
            Plant(tail,-8.08f,3.26f,.8f);
            Plant(bell,5.34f,7.5f,.58f,true);
            Plant(loop,7.24f,7.5f,.21f);
            Plant(tail,7.48f,7.46f,1.16f,true);
            Plant(leaf,10.72f,7.5f,.47f,true);
            Plant(leaf,10.92f,7.5f,.26f);
            Plant(bell,16.21f,1.8f,.42f);
        }

        void MoveSeams(float dt)
        {
            var foot=Route.Position;
            float step=Mathf.Min(.033f,dt);
            foreach(var seam in seams)
            {
                Vector3 p=seam.root.localPosition;
                float wind=Mathf.Sin(clock*1.63f+seam.phase)+.4f*Mathf.Sin(clock*2.91f+p.x);
                float target=wind*(seam.hanging?5:3);
                float dx=foot.x-p.x;
                if(Mathf.Abs(dx)<.56f && Mathf.Abs(foot.y-p.y)<.31f)
                {
                    float speed=Mathf.Clamp(Player.Velocity.x/3.5f,-1,1);
                    target+=(1-Mathf.Abs(dx)/.56f)*speed*(seam.hanging?15:-37);
                }
                seam.velocity+=((target-seam.bend)*145-12*seam.velocity)*step;
                seam.bend+=seam.velocity*step;
                seam.root.localRotation=Quaternion.Euler(0,0,seam.bend);
            }
            float pull=Route.Pose==SidePose.Climb?Mathf.Sin(foot.y*10)*1.22f:0;
            ladderFlex=Mathf.Lerp(ladderFlex,pull,1-Mathf.Exp(-dt*12));
            ropeLadder.localRotation=Quaternion.Euler(0,0,ladderFlex+.27f*Mathf.Sin(clock*1.56f));
            float turn=lift.localPosition.y*238;
            for(int i=0;i<2;i++) sheaves[i].localRotation=Quaternion.Euler(0,0,i==0?turn:-turn);
        }
    }
}
