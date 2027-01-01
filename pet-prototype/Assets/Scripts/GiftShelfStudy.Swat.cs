using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        const float SwingSeconds=.32f, HitDelay=.073f, RewardSeconds=.85f;
        const int TinStrength=3;
        readonly Sprite[] strikes=new Sprite[4];
        readonly List<SpriteRenderer> tufts=new List<SpriteRenderer>();
        readonly SpriteRenderer[] chips=new SpriteRenderer[12];
        readonly Sprite[] millFlecks=new Sprite[4];
        readonly SpriteRenderer[] millBits=new SpriteRenderer[2];
        const float MillScatterTime=.43f;
        int bitDirection;
        bool brassBits;
        Sprite patch, button;
        SpriteRenderer prize;
        float swing, buffer, debris, rewardTime, tinKick;
        int direction, firstHits, secondHits;
        Vector3 impact, rewardStart;
        bool struck;

        void BuildSwat()
        {
            var art=Resources.Load<Texture2D>("Cozy/PillowSwing");
            strikes[0]=Cut(art,0,.088f,.395f,.345f);
            strikes[1]=Cut(art,.49f,.09f,.51f,.34f);
            strikes[2]=Cut(art,0,.61f,.487f,.33f);
            strikes[3]=Cut(art,.517f,.54f,.44f,.405f);
            var props=Resources.Load<Texture2D>("Cozy/RibbonClippings");
            var curl=Cut(props,.06f,.072f,.38f,.347f);
            var tuft=Cut(props,.535f,.169f,.41f,.242f);
            button=Cut(props,.12f,.61f,.26f,.266f);
            patch=Cut(props,.55f,.55f,.395f,.37f);
            void Scrap(float x,float y,bool cotton=false)
            {
                var sr=OnSurface(cotton?tuft:curl,-8,x,y,cotton?.76f:.56f,cotton?.46f:.51f,Color.white);
                sr.flipX=tufts.Count%2==0;
                tufts.Add(sr);
            }
            paintingMill=true;
            var flecks=Resources.Load<Texture2D>("Cozy/MillFlecks");
            for(int i=0;i<millFlecks.Length;i++) millFlecks[i]=Redraw(Cut(flecks,i*.25f,0,.25f,1),.26f,.26f,1,6);
            for(int i=0;i<millBits.Length;i++) millBits[i]=Piece(millFlecks[1],1,6,0,0,.26f,.26f,Color.white);
            BuildBreakables();
            BuildThreads();
            BuildDepth();
            paintingMill=false;
            Scrap(34.1f,0,true);
            Scrap(39.76f,0);
            Scrap(66.55f,0);
            Scrap(70.2f,.54f,true);
            Scrap(72.55f,1.08f);
            Scrap(77,.0f,true);
            Scrap(101.5f,0);
            Scrap(110.91f,Landing,true);
            Scrap(139.5f,Landing);
            Scrap(Town+9.2f,0,true);
            for(int j=0;j<chips.Length;j++)
            {
                chips[j]=Piece(j%3==0?tuft:curl,1,6,0,0,.19f,.16f,Color.white);
                chips[j].enabled=false;
            }
            prize=Piece(patch,1,7,0,0,.59f,.59f,Color.white);
            prize.enabled=false;
            BuildImpact();
        }

        void ResetSwat()
        {
            ResetImpact();
            swing=buffer=debris=rewardTime=tinKick=0;
            firstHits=secondHits=0;
            foreach(var item in packingProps) item.Reset();
            RegrowThreads();
            passageBlock.enabled=true;
            foreach(var item in tufts) item.enabled=true;
            foreach(var chip in chips) chip.enabled=false;
            foreach(var bit in millBits) bit.enabled=false;
            prize.enabled=false;
        }


        void StepSwat(SideInput input,float dt,bool attack)
        {
            StepBreakables(dt);
            debris=Mathf.Max(0,debris-dt);
            rewardTime=Mathf.Max(0,rewardTime-dt);
            tinKick=Mathf.Max(0,tinKick-dt);
            if(millRiding || Route.Gripping || ridingCab)
            {
                buffer=swing=0;
                return;
            }
            buffer=attack?.15f:Mathf.Max(0,buffer-dt);
            swing=Mathf.Max(0,swing-dt);
            if(swing<=0 && buffer>0)
            {
                swing=SwingSeconds;
                buffer=0;
                direction=input.X==0?facing:(input.X>0?1:-1);
                struck=false;
                Route.Feedback(FactorySound.Throw);
            }
            if(swing<=0 || struck || swing>SwingSeconds-HitDelay) return;
            struck=true;
            var foot=Player.transform.position;
            bool Within(float x,float y)
            {
                float forward=(x-foot.x)*direction;
                return forward>=-.26f && forward<=1.24f && Mathf.Abs(y-foot.y)<.54f;
            }
            foreach(var mouse in mice)
                if(mouse.room==Room && mouse.shells>0 && Within(mouse.x,mouse.lift)) HitMouse(mouse);
            if(Room==0)
            {
                CutThreads(Within);
                if(!repaired && Within(KnotX,Pit)) LoosenDrive(foot.x);
                foreach(var item in packingProps)
                {
                    float hitY=item==seal?Mathf.Clamp(foot.y,item.floor,item.floor+SealHeight):item.floor;
                    if(!item.Broken && Within(item.anchor.x,hitY)) HitProp(item);
                }
            }
            if(Room==WellRoom) CutWellThreads(Within);
            if(Room==StuffRoom) SwatCrates(Within);
            foreach(var item in tufts)
            {
                Vector3 at=item.transform.localPosition;
                if(!item.enabled || !Within(at.x,at.y-.26f)) continue;
                item.enabled=false;
                Scatter(at.x,at.y,FactorySound.Cloth);
            }
            if(Room==0 && seal.Broken && !pantry && Within(TinX,TinTop)) KnockTin(true);
            if(Room==3 && !cookie && Within(106.5f,Landing)) KnockTin(false);
        }

        void MillScatter(Vector3 at,bool metal)
        {
            impact=at;
            debris=MillScatterTime;
            brassBits=metal;
            bitDirection=direction;
        }

        void DrawMillScatter()
        {
            for(int i=0;i<millBits.Length;i++)
            {
                var bit=millBits[i];
                bit.enabled=Room==0 && debris>0;
                if(!bit.enabled) continue;
                float t=1-debris/MillScatterTime;
                float side=i==0?1:-1;
                bit.sprite=millFlecks[brassBits?2+i:1];
                float travel=side*(i==0?.68f:.36f)*bitDirection;
                float rise=brassBits?2.1f:1.25f;
                bit.transform.localPosition=impact+new Vector3(travel*t,t*(1-t)*rise-.24f*t,0);
                bit.transform.localRotation=Quaternion.Euler(0,0,side*(30+t*(brassBits?270:90)));
                bit.transform.localScale=Vector3.one*((brassBits?.16f:.32f)/bit.sprite.bounds.size.x);
                bit.color=new Color(1,1,1,1-t*t);
            }
        }

        void Scatter(float x,float y,FactorySound sound=FactorySound.PutDown)
        {
            var at=new Vector3(x,y,0);
            if(Room==0) MillScatter(at,false);
            else { impact=at; debris=.43f; }
            Route.Feedback(sound);
        }

        void KnockTin(bool first)
        {
            var box=first?pantryTin:tin;
            var at=box.transform.localPosition;
            int hits=first?++firstHits:++secondHits;
            if(Room==0) MillScatter(at,true);
            else { impact=at; debris=.43f; }
            Strike(at.x,at.y,FactorySound.Metal,hits<TinStrength?HitHold:BreakHold);
            Flash(box);
            tinKick=.18f;
            if(hits<TinStrength) return;
            box.enabled=false;
            if(first)
            {
                pantry=true;
                discovery="獲得星形布章";
                packingMessage=1.75f;
            }
            else
            {
                cookie=true;
                Tell("獲得金色鈕扣");
            }
            ProgressChanged(first?"packingTin":"cookie");
            rewardTime=RewardSeconds;
            rewardStart=at;
            prize.sprite=first?patch:button;
            Route.Feedback(FactorySound.Success);
        }

        void DrawSwat()
        {
            var foot=Player.transform.position;
            if(swing>0 && !Route.Gripping && !ridingCab)
            {
                float elapsed=SwingSeconds-swing;
                int pose=elapsed<HitDelay?0:elapsed<.165f?1:elapsed<.24f?2:3;
                character.sprite=strikes[pose];
                character.flipX=direction<0;
                float dx=pose==0?-.14f:pose==1?.31f:pose==2?.18f:0;
                character.transform.position=new Vector3(foot.x+direction*dx,foot.y+(pose==2?.31f:.365f),-12);
                character.transform.localScale=Vector3.one*(pose==3?.157f:.184f);
            }
            DrawMillScatter();
            for(int j=0;j<chips.Length;j++)
            {
                var chip=chips[j];
                chip.enabled=Room!=0 && debris>0;
                if(!chip.enabled) continue;
                float t=1-debris/.43f;
                chip.transform.localPosition=impact+new Vector3(((j%2==0?1:-1)*(.24f+j*.066f)+direction*.14f)*t,
                    t*(1-t)*(1.7f+j%5*.7f)-.12f*t,0);
                chip.transform.localRotation=Quaternion.Euler(0,0,j*65+t*360);
                chip.color=new Color(1,1,1,1-t*t);
            }
            float tilt=75*tinKick*Mathf.Sin(tinKick*36);
            pantryTin.transform.localRotation=Quaternion.Euler(0,0,Room==0?tilt:0);
            tin.transform.localRotation=Quaternion.Euler(0,0,Room==3?tilt:0);
            prize.enabled=rewardTime>0;
            if(prize.enabled)
            {
                float t=1-rewardTime/RewardSeconds;
                var target=new Vector3(foot.x,foot.y+.5f,0);
                prize.transform.localPosition=Vector3.Lerp(rewardStart,target,Mathf.SmoothStep(0,1,t*t))
                    +Vector3.up*(4.8f*t*(1-t));
                prize.color=new Color(1,1,1,Mathf.Clamp01((1-t)*6));
            }
        }
    }
}
