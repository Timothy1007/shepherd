using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // The dolls' settlement: the first warm place after the dark rooms, built round a tree of giant thread spools.
    // Lighting the dream lamp lights the tree from the bottom up, and the residents stop hiding.
    // Sizes live here and at the top of the town section in tools/art/rooms/build.py. Keep the two in step.
    public sealed partial class GiftShelfStudy
    {
        // Outside the row of 32 m slots, so the settlement can grow without running into the lift shaft.
        public const float Town=400, TownWidth=30, TownEntry=Town+1, LampX=Town+13, WorkshopDoor=Town+27.6f;
        const float LampWake=LampX-1;
        // Seconds from the lamp to the last lantern, and how long a single lantern takes to come up.
        const float TreeSeconds=2.4f, LanternSeconds=.45f;
        // Residents duck when a stranger is this close, and trust the hero once the lamp burns.
        const float ShyDistance=2.9f;
        const int LampCount=8;

        static float RoomLeft(int room) => room==5 ? Town : room*32;
        static float RoomWide(int room) => room==1 ? 12.4f : room==5 ? TownWidth : 18;

        // Something hanging from a nail: it leans with the air, and the hero knocks it when passing or landing nearby.
        sealed class Swinger
        {
            public Transform at;
            public Vector2 nail;
            public float angle, speed, reach;
        }

        sealed class Lantern { public SpriteRenderer art, glow; public float delay; }
        sealed class Resident { public Transform at; public float shown, phase; }

        readonly List<Swinger> swingers=new List<Swinger>();
        readonly List<Lantern> lanterns=new List<Lantern>();
        readonly List<Resident> residents=new List<Resident>();
        readonly List<SpriteRenderer> windowGlows=new List<SpriteRenderer>();
        readonly Vector4[] townLamps=new Vector4[LampCount];
        static readonly int TownLampsKey=Shader.PropertyToID("_TownLamps");
        float treeClock, townFall;

        // Where the lamplight sits: x, y, which part of the lighting it follows (0 always on, 1 first .. 3 last).
        static readonly Vector3[] TownLampSpots=
        {
            new Vector3(5.3f,1,0), new Vector3(20.4f,1.4f,0), new Vector3(24.4f,1,0), new Vector3(3.1f,2,0),
            new Vector3(18.3f,2,0), new Vector3(13,1,1), new Vector3(13,3,2), new Vector3(13,5.2f,3)
        };

        // Left to right over the toy blocks and the first roof, every step is within one jump, so the top needs no flying.
        static readonly Vector3[] TownPerches=
        {
            new Vector3(3.2f,.85f,.84f), new Vector3(5.3f,1.7f,2.5f), new Vector3(8.6f,2.3f,2),
            new Vector3(10.1f,.85f,1), new Vector3(13,2.1f,3.5f), new Vector3(10.9f,3,1.2f), new Vector3(13,3.9f,2.4f),
            new Vector3(15,4.8f,1.2f), new Vector3(13,5.65f,1.7f), new Vector3(16.9f,2.6f,2), new Vector3(20.4f,2.36f,2.3f)
        };

        void BuildTown()
        {
            foreach(var perch in TownPerches) Shelf(Town+perch.x,perch.y,perch.z,"Town perch");
            // House middle, half the distance between its windows, and the height of the sill.
            foreach(var house in new[]{new Vector3(5.3f,.798f,.7f),new Vector3(20.4f,.72f,1.08f),new Vector3(24.4f,.81f,.64f)})
                foreach(int side in new[]{-1,1})
                {
                    float x=Town+house.x+side*house.y;
                    windowGlows.Add(Shine(x,house.z+.28f,Honey,1.1f));
                    // Not every window has someone in it.
                    if((side>0)==(house.x>21)) continue;
                    var someone=Prop(residents.Count%2==0?"resident_ears":"resident_cap",-28,x,house.z,planes[1]);
                    residents.Add(new Resident { at=someone.transform, phase=residents.Count*2.1f });
                }
            foreach(float post in new[]{3.1f,18.3f}) windowGlows.Add(Shine(Town+post+.35f,1.97f,Honey,1.5f));

            string[] tones={"lantern_honey","lantern_rose","lantern_lilac","lantern_teal"};
            // Three needles carry the lanterns: height, then how far out from the trunk.
            foreach(var needle in new[]{new Vector3(2.85f,3.3f,2.35f),new Vector3(4.65f,2.45f,1.55f),new Vector3(6.45f,1.5f,.75f)})
                foreach(float reach in new[]{-needle.y,-needle.z,needle.z,needle.y})
                {
                    int i=lanterns.Count;
                    float x=LampX+reach, scale=.85f+.1f*(i%3);
                    var art=Prop(tones[i%4],-20,x,needle.x,planes[1]);
                    art.transform.localScale=Vector3.one*scale;
                    var glow=Shine(0,0,i%4==0?Honey:i%4==1?new Color(1,.56f,.5f):i%4==2?Lilac:new Color(.5f,.9f,.95f),1.25f);
                    glow.transform.SetParent(art.transform,false);
                    glow.transform.localPosition=new Vector3(0,-.68f,0);
                    glow.sortingOrder=-19;
                    lanterns.Add(new Lantern { art=art, glow=glow, delay=.3f+(TreeSeconds-.3f)*i/11f });
                    Swing(art.transform,7);
                }
            string[] washing={"wash_shirt","wash_sock","wash_dress","wash_sock","wash_shirt"};
            for(int i=0;i<washing.Length;i++)
                Swing(Prop(washing[i],-31,Town+16.2f+i*.62f,4.41f-.07f*(2-Mathf.Abs(i-2)),planes[1]).transform,11);
        }

        void Swing(Transform hanging,float reach) => swingers.Add(new Swinger
            { at=hanging, nail=hanging.localPosition, reach=reach });

        void MoveTown(float dt)
        {
            if(Room!=5)
            {
                // Whoever comes back finds it the way it was left, without the show.
                treeClock=lit?TreeSeconds+LanternSeconds:0;
                townFall=0;
                for(int i=0;i<LampCount;i++) townLamps[i]=Vector4.zero;
                Shader.SetGlobalVectorArray(TownLampsKey,townLamps);
                return;
            }
            treeClock=lit?treeClock+dt:0;
            for(int i=0;i<LampCount;i++)
            {
                var spot=TownLampSpots[i];
                float power=spot.z==0 ? Mathf.Lerp(.3f,.85f,LitShare(TreeSeconds*.6f)) : LitShare((spot.z-1)*TreeSeconds*.4f);
                townLamps[i]=new Vector4(Town+spot.x,spot.y,power*(1+.03f*Mathf.Sin(clock*2.3f+i*1.9f)),spot.z==0?.3f:.1f);
            }
            Shader.SetGlobalVectorArray(TownLampsKey,townLamps);
            foreach(var glow in windowGlows) Fade(glow,Mathf.Lerp(.3f,.6f,LitShare(TreeSeconds*.6f)));
            foreach(var lantern in lanterns)
            {
                float share=LitShare(lantern.delay);
                lantern.art.color=Color.Lerp(new Color(.42f,.4f,.56f),new Color(1.5f,1.45f,1.4f),share);
                Fade(lantern.glow,share*.62f);
            }
            MoveResidents(dt);
            MoveSwingers(Mathf.Min(.033f,dt));
        }

        float LitShare(float delay) => lit ? Mathf.SmoothStep(0,1,(treeClock-delay)/LanternSeconds) : 0;

        static void Fade(SpriteRenderer light,float alpha)
        {
            var color=light.color;
            color.a=alpha;
            light.color=color;
        }

        void MoveResidents(float dt)
        {
            foreach(var someone in residents)
            {
                float gap=Mathf.Abs(Player.transform.position.x-someone.at.position.x);
                bool peeking=lit ? LitShare(TreeSeconds)>0 : gap>ShyDistance;
                // Down in a blink, back up slowly.
                someone.shown=Mathf.MoveTowards(someone.shown,peeking?1:0,dt*(peeking?1.1f:5));
                someone.at.localScale=new Vector3(1,Mathf.SmoothStep(0,1,someone.shown),1);
                someone.at.localRotation=Quaternion.Euler(0,0,(lit?7:2)*Mathf.Sin(clock*(lit?2.6f:.8f)+someone.phase));
            }
        }

        void MoveSwingers(float dt)
        {
            if(dt<=0) return;
            var foot=Player.transform.position;
            float knock=Player.Grounded?townFall:0;
            townFall=Player.Grounded?0:Mathf.Max(0,-Player.Velocity.y);
            foreach(var thing in swingers)
            {
                float aside=thing.nail.x-foot.x, above=thing.nail.y-foot.y;
                // The hero's body reaches what hangs within about an arm of it.
                float near=above>-.2f && above<1.9f ? Mathf.Clamp01(1-Mathf.Abs(aside)/.75f) : 0;
                float landed=knock>2 && Mathf.Abs(above)<2.2f ? Mathf.Clamp01(1-Mathf.Abs(aside)/3) : 0;
                thing.speed+=(Draught(thing.nail.x)*thing.reach*9-26*thing.angle-2.1f*thing.speed
                    +near*Player.Velocity.x*190)*dt+Mathf.Sign(aside)*landed*knock*9;
                thing.angle=Mathf.Clamp(thing.angle+thing.speed*dt,-48,48);
                thing.at.localRotation=Quaternion.Euler(0,0,thing.angle);
            }
        }
    }
}
