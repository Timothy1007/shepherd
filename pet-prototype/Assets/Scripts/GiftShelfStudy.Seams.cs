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
        void BuildSeams()
        {
            var sheet=Resources.Load<Texture2D>("Cozy/SeamGarden");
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
            Plant(loop,-19.79f,0,.17f);
            Plant(loop,-13.53f,1.09f,.2f);
            Plant(tail,-13.39f,1.06f,.66f);
            Plant(loop,-8.15f,0,.22f);
            Plant(tail,-3.81f,0,.91f);
            Plant(tail,-.14f,ClothLevel,.57f,true);
            Plant(loop,1.91f,MillFloor,.21f);
            Plant(loop,6.05f,MillFloor,.19f,true);
            Plant(tail,10.85f,0,1.05f);
            Plant(loop,14.97f,0,.18f);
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
        }
    }
}
