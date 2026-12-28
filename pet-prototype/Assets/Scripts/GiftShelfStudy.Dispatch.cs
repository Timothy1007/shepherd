using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        partial void ProgressChanged(string key);
        partial void SaveReady();

        const float Rack=96, Sort=128, Town=160, Landing=2.52f;
        const float West=132, Switch=134.6f, Rope=136, Scale=141.6f;
        readonly Transform[] dispatchSky=new Transform[3];
        readonly List<BoxCollider> catwalks=new List<BoxCollider>();
        readonly Transform[] drums=new Transform[15];
        BoxCollider liftLanding;
        Transform package, cab, shutter, lever, pulley, lockBar;
        SpriteRenderer tin, lampGlow, liftGlow, plateGlow;
        BoxCollider upperDoor;
        bool cookie, shortcut, sorter, lit, ridingCab;
        bool callLift;
        float packageX, parcelTarget, cabHeight, gateRise, noticeTime;
        string notice;
        static readonly Color Honey=new Color(1,.73f,.36f);
        static readonly Color Lilac=new Color(.83f,.58f,1);

        void PlaceAt(float x,float y,int direction)
        {
            Player.Teleport(new Vector3(x,y+.02f,Lane),0);
            facing=direction;
            previousX=roomX=x;
            roomY=y*(Room==4?.26f:.82f);
            snapCompanion=true;
        }

        void Shelf(float x,float top,float width)
        {
            catwalks.Add(Solid("Suspended shelf",x,top-.09f,width,.18f));
            Deck(x,top,width);
            foreach(int sign in new[]{-1,1})
            {
                Rail(x+sign*(width*.5f-.12f),top+3,.026f,6,Plank,-42);
                Rail(x+sign*(width*.5f-.24f),top-.27f,.09f,.45f,Plank,-41,null,sign*38);
            }
        }

        SpriteRenderer Shine(float x,float y,Color color,float diameter=1.55f)
        {
            color.a=.64f;
            var light=Piece(glint,1,-30,x,y,diameter,diameter,color);
            light.sharedMaterial=haze;
            return light;
        }

        void Passage(float x,float y,Color color)
        {
            Rail(x,y+.87f,1.35f,1.74f,Ink,-50);
            foreach(int sign in new[]{-1,1}) Rail(x+sign*.65f,y+.85f,.11f,1.7f,Plank,-49);
            Rail(x,y+1.72f,1.55f,.16f,Plank,-48);
            Rail(x,y+1.8f,1.4f,.04f,color,-47);
            Piece(cog,1,-34,x,y+1.73f,.42f,.42f,color);
            Shine(x,y+1.73f,color);
        }

        void BuildDispatch()
        {
            string[] skies={"SortingHall","DispatchChutes","LanternVillage"};
            for(int i=0;i<3;i++)
            {
                float start=Rack+32*i;
                var texture=Resources.Load<Texture2D>("Cozy/"+skies[i]);
                dispatchSky[i]=Piece(Cut(texture,0,0,1,1),1,-80,start+9,3,23,11,
                    i==2 ? Color.white : new Color(.79f,.77f,.92f)).transform;
                Solid("Bookend",start-.2f,3,.4f,8);
                Solid("Bookend",start+18.2f,3,.4f,8);
                Floor(start,start+18,0);
            }
            var props=Resources.Load<Texture2D>("Cozy/ParcelWorks");
            var box=Cut(props,.003f,.003f,.494f,.494f);
            var gift=Cut(props,.503f,.003f,.494f,.494f);
            var lamp=Cut(props,.003f,.503f,.494f,.494f);
            var handle=Cut(props,.503f,.503f,.494f,.494f);
            Passage(78.05f,0,Lilac);
            Passage(80.78f,.6f,Honey);
            Passage(Rack+1,0,Lilac);
            for(int i=0;i<4;i++) Shelf(99+i*1.77f,.63f*(i+1),1.35f);
            Shelf(106.5f,Landing,2);
            Shelf(109.05f,Landing,1.55f);
            Shelf(112,Landing,3);
            tin=Piece(box,1,-11,106.5f,Landing+.45f,1.23f,1.12f,Color.white);
            Passage(112,Landing,Honey);
            lockBar=Piece(glint,1,-18,112,Landing+.78f,1.4f,.16f,Honey,32).transform;
            for(int i=0;i<11;i++)
                Piece(gift,1,-52,99+i*1.35f,.53f,1.4f,1.38f,new Color(.46f,.46f,.68f)).flipX=i%2==0;
            Passage(Sort+1,0,Honey);
            Passage(Sort+2.75f,0,Lilac);
            Shelf(139.5f,Landing,13);
            Shelf(West,Landing,2);
            liftLanding=catwalks[catwalks.Count-1];
            cab=Group("Lift",West,0);
            Deck(0,0,2,cab);
            foreach(int side in new[]{-1,1}) Rail(side*.94f,3,.044f,6,Plank,-31,cab);
            Rail(138.5f,.84f,8.8f,.21f,Ink,-40);
            for(int i=0;i<drums.Length;i++)
                drums[i]=Piece(cog,1,-39,134.45f+i*.61f,.84f,.34f,.34f,Rim).transform;
            package=Piece(gift,1,-29,138,1.45f,1.13f,1.13f,Color.white).transform;
            Rail(Switch,.98f,1.18f,.07f,Lilac,-32);
            Rail(Scale,.98f,1.18f,.07f,Honey,-32);
            lever=Piece(handle,1,-12,Switch,.4f,.91f,.91f,Color.white).transform;
            pulley=Piece(handle,1,-12,Rope,Landing+.45f,1,1,Color.white).transform;
            Rail(Rope,Landing+2.9f,.04f,5,Plank,-37);
            liftGlow=Shine(West,.26f,Lilac,2);
            plateGlow=Shine(Scale,1.1f,Honey,2);
            Passage(144.8f,Landing,Honey);
            shutter=Group("Sorting gate",143,Landing);
            upperDoor=Solid("Sorting gate",143,Landing+2,.26f,4);
            Rail(0,1.65f,.26f,3.3f,Ink,-15,shutter);
            for(int i=0;i<8;i++) Rail(0,.16f+.4f*i,.32f,.09f,Honey,-14,shutter);
            Passage(Town+1,0,Honey);
            Piece(lamp,1,-17,165,.8f,1.8f,1.8f,Color.white);
            lampGlow=Shine(165,.91f,Lilac,3.6f);
            for(int i=0;i<3;i++)
            {
                float x=169+3*i;
                Piece(gift,1,-49,x,1.12f,3.12f,3.12f,new Color(.66f,.64f,.86f));
                Rail(x,.48f,.68f,.96f,Ink,-40);
                Rail(x,.93f,.77f,.12f,Plank,-39);
                Rail(x+.22f,.46f,.09f,.09f,Honey,-38);
                Shine(x-.74f,1.03f,Lilac,1.2f);
            }
        }

        void ResetDispatch()
        {
            cookie=shortcut=lit=sorter=ridingCab=callLift=false;
            packageX=parcelTarget=138;
            cabHeight=gateRise=noticeTime=0;
            cab.localPosition=new Vector3(West,0,0);
            UpdateWorks(0);
        }

        public void RestoreProgress(ISet<string> keys,bool atLamp)
        {
            ResetSide();
            RestorePacking(keys,atLamp);
            cookie=keys.Contains("cookie");
            shortcut=keys.Contains("shortcut");
            lit=keys.Contains("lamp");
            sorter=keys.Contains("sorter");
            if(keys.Contains("curtain") || lit || sorter || shortcut || cookie)
            {
                released=true;
                cartX=Plate;
                opening=1;
                hatch.localRotation=Quaternion.Euler(0,0,-90);
                brake.localRotation=Quaternion.Euler(0,0,-52);
                AdjustCart();
            }
            if(sorter) { gateRise=1; packageX=parcelTarget=Scale; }
            UpdateWorks(0);
            if(atLamp && lit)
            {
                EnterRoom(5);
                PlaceAt(164,0,1);
            }
        }

        void UpdateWorks(float dt)
        {
            float old=packageX;
            packageX=Mathf.MoveTowards(packageX,parcelTarget,dt*4);
            package.localPosition=new Vector3(packageX,1.45f,0);
            if(old!=packageX)
                foreach(var roller in drums) roller.Rotate(0,0,(old-packageX)*300);
            lever.localScale=new Vector3((parcelTarget==Switch?-1:1)*Mathf.Abs(lever.localScale.x),lever.localScale.y,1);
            pulley.localRotation=Quaternion.Euler(0,0,parcelTarget==Scale?-65:0);
            liftGlow.enabled=packageX==Switch || sorter;
            plateGlow.enabled=packageX==Scale;
            if(!sorter && packageX==Scale && Player.transform.position.y>=Landing-.05f && Room==4)
            {
                sorter=true;
                ProgressChanged("sorter");
            }
            gateRise=Mathf.MoveTowards(gateRise,sorter?1:0,dt*1.65f);
            shutter.localPosition=new Vector3(143,Landing+gateRise*3.4f,0);
            upperDoor.enabled=gateRise<.94f;
            tin.enabled=!cookie;
            lockBar.gameObject.SetActive(!shortcut);
            lampGlow.enabled=lit;
        }

        void Tell(string message)
        {
            noticeTime=1.7f;
            notice=message;
        }

        bool Near(float x,float y=0,float radius=.76f)
        {
            var p=Player.transform.position;
            return Mathf.Abs(p.x-x)<radius && Mathf.Abs(p.y-y)<.16f;
        }

        void StepDispatch(SideInput input,float dt)
        {
            noticeTime=Mathf.Max(0,noticeTime-dt);
            foreach(var platform in catwalks)
                platform.enabled=Player.transform.position.y+.035f>=platform.transform.position.y+.09f;
            bool use=input.Use && Player.Grounded;
            if(Room==2 && use)
            {
                if(Near(78.05f)) destination=3;
                else if(Near(80.78f,.6f)) destination=4;
            }
            if(Room==3 && use)
            {
                if(Near(97)) destination=2;
                else if(Near(106.5f,Landing) && !cookie)
                {
                    cookie=true;
                    tin.enabled=false;
                    ProgressChanged("cookie");
                    Tell("餅乾盒裡藏著一枚金色鈕扣");
                }
                else if(Near(112,Landing))
                {
                    if(!shortcut) { shortcut=true; ProgressChanged("shortcut"); }
                    destination=4;
                }
            }
            if(Room==4)
            {
                if(use && !ridingCab)
                {
                    if(Near(129)) destination=2;
                    else if(Near(130.75f) && shortcut) destination=3;
                    else if(Near(West) && (parcelTarget==Switch || sorter)) callLift=true;
                    else if(Near(Switch) && !sorter) parcelTarget=parcelTarget==Switch?Scale:Switch;
                    else if(Near(Rope,Landing) && !sorter) parcelTarget=Scale;
                    else if(Near(144.8f,Landing) && sorter) destination=5;
                }
                if(!Near(West)) callLift=false;
                if(callLift && cabHeight<=0 && (sorter || packageX==Switch)) { ridingCab=true; callLift=false; }
                if(ridingCab)
                {
                    cabHeight=Mathf.MoveTowards(cabHeight,Landing,dt*2.4f);
                    Player.Teleport(new Vector3(West,cabHeight+.02f,Lane),0);
                    if(cabHeight>=Landing)
                    {
                        ridingCab=false;
                        liftLanding.enabled=true;
                    }
                }
                else cabHeight=Mathf.MoveTowards(cabHeight,0,dt*1.6f);
                cab.localPosition=new Vector3(West,cabHeight,0);
                UpdateWorks(dt);
            }
            if(Room==5 && use)
            {
                if(Near(161)) destination=4;
                if(Near(165))
                {
                    lit=true;
                    lampGlow.enabled=true;
                    ProgressChanged("lamp");
                    Tell("美夢燈亮了");
                }
            }
        }

        string DispatchHint()
        {
            if(noticeTime>0) return notice;
            if(Room==2)
            {
                if(Near(78.05f)) return "E　上層貨架";
                if(Near(80.78f,.6f)) return "E　包裹分流室";
                if(Player.transform.position.x>76) return "紫門通往貨架　金門通往分流室";
            }
            if(Room==3)
            {
                if(Near(97)) return "E　王國外廊";
                if(Near(106.5f,Landing)) return cookie?"已取走金鈕扣":"E　打開餅乾盒";
                if(Near(112,Landing)) return shortcut?"E　分流室":"E　打開維修捷徑";
            }
            if(Room==4)
            {
                if(Near(129)) return "E　王國外廊";
                if(Near(130.75f)) return shortcut?"E　維修口":"門閂在貨架那側";
                if(Near(West) && callLift) return "等待包裹抵達";
                if(Near(West)) return sorter || parcelTarget==Switch?"E　搭乘吊台":"吊籃缺少配重";
                if(Near(Switch) && !sorter) return parcelTarget==Switch?"E　送往右側金色壓板":"E　送往左側吊籃";
                if(Near(Rope,Landing) && !sorter) return "E　拉繩轉送至金色壓板";
                if(Near(144.8f,Landing)) return "E　玩偶聚落";
            }
            if(Room==5)
            {
                if(Near(161)) return "E　包裹分流室";
                if(Near(165)) return lit?"美夢燈已點亮":"E　點亮美夢燈";
                if(Player.transform.position.x>167) return "玩偶聚落　試玩至此";
            }
            if(caption<=0) return "";
            return Room==2?"王國外廊":Room==3?"上層貨架":Room==4?"包裹分流室":"玩偶聚落";
        }
    }
}
