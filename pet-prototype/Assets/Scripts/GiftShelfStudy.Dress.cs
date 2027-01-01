using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // The look of the rooms after the lift shaft: counterweight hall, gallery, shelves, sorting room, settlement, workshop.
    // What stands where is a list made by tools/art/rooms/build.py, so a room can be rearranged without touching the code.
    // Collision, doors and machines stay in Rooms, Dispatch and StuffRoom. They only ask for a drawing by name.
    public sealed partial class GiftShelfStudy
    {
        sealed class Scenery
        {
            public Transform at;
            public Vector2 home;
            public float rate, sway, angle;
        }

        // Middle of each room, where every layer sits exactly as listed.
        static readonly Dictionary<int,float> RoomMiddles=new Dictionary<int,float>
        {
            {1,38}, {2,Walk+9}, {3,Rack+9}, {4,Sort+9}, {5,Town+TownWidth*.5f}, {StuffRoom,StuffLeft+StuffWidth*.5f}
        };
        // Heights between which daylight comes in. Rooms open to the town are lit almost down to the floor.
        static readonly Dictionary<int,Vector2> RoomSkies=new Dictionary<int,Vector2>
        {
            {1,new Vector2(-1,9)}, {2,new Vector2(-6,9)}, {3,new Vector2(-1,9)}, {4,new Vector2(-1,11)}, {5,new Vector2(-2,13)},
            {StuffRoom,new Vector2(-3,15)}
        };
        // Layers move less up and down than sideways, or tall jumps would pull the backdrop apart.
        const float SceneryLift=.5f;

        readonly Dictionary<string,Sprite> drawings=new Dictionary<string,Sprite>();
        readonly Dictionary<int,Transform> roomScenes=new Dictionary<int,Transform>();
        readonly Dictionary<int,List<Scenery>> roomScenery=new Dictionary<int,List<Scenery>>();

        static Texture2D RoomArt(string name) => Resources.Load<Texture2D>("Cozy/Rooms/"+name);

        void LoadDressing()
        {
            foreach(string line in Resources.Load<TextAsset>("Cozy/Rooms/Index").text.Split('\n'))
            {
                var word=line.Split(' ');
                float Number(int i) => float.Parse(word[i],CultureInfo.InvariantCulture);
                if(word[0]=="art") AddDrawing(word[1],RoomArt("Rooms"+word[2]),new Rect(Number(3),Number(4),Number(5),Number(6)),
                    new Vector2(Number(7),Number(8)),new Vector2(Number(9),Number(10)));
                else if(word[0]=="put") AddScenery(int.Parse(word[1]),word[2],int.Parse(word[3]),new Vector2(Number(4),Number(5)),
                    Number(6),Number(7),word[8]=="1",Number(9),new Color(Number(10),Number(11),Number(12),Number(13)));
            }
        }

        // The pivot is the point that touches the ground, the nail it hangs from, or the axle.
        void AddDrawing(string key,Texture2D sheet,Rect area,Vector2 size,Vector2 pivot)
        {
            var rect=new Rect(area.x,sheet.height-area.yMax,area.width,area.height);
            var drawing=Sprite.Create(sheet,rect,new Vector2(pivot.x/size.x,1-pivot.y/size.y),area.width/size.x,0,SpriteMeshType.FullRect);
            cuts.Add(drawing);
            drawings.Add(key,drawing);
        }

        SpriteRenderer Prop(string key,int order,float x,float y,Transform parent)
        {
            var art=new GameObject(key).AddComponent<SpriteRenderer>();
            art.transform.SetParent(parent,false);
            art.transform.localPosition=new Vector3(x,y,0);
            art.sprite=drawings[key];
            art.sortingOrder=order;
            art.sharedMaterial=RoomPaint(LayerOf(order));
            return art;
        }

        void AddScenery(int room,string key,int order,Vector2 at,float rate,float sway,bool flip,float angle,Color tint)
        {
            if(!roomScenes.TryGetValue(room,out var scene))
            {
                scene=new GameObject("Room "+room+" scenery").transform;
                scene.SetParent(theatre.transform,false);
                roomScenes.Add(room,scene);
                roomScenery.Add(room,new List<Scenery>());
            }
            var art=Prop(key,order,at.x,at.y,scene);
            art.flipX=flip;
            art.color=tint;
            art.transform.localRotation=Quaternion.Euler(0,0,angle);
            if(rate!=1 || sway!=0)
                roomScenery[room].Add(new Scenery { at=art.transform, home=at, rate=rate, sway=sway, angle=angle });
        }

        SpriteRenderer Backdrop(string name,float x,float y,float width,float height,Color tint) =>
            Piece(Cut(RoomArt(name),0,0,1,1),1,-80,x,y,width,height,tint);

        // Drawings that the game moves itself were added by the room builders, on the shared plane.
        void LightDressedRooms()
        {
            LightRoom(Hall-1,Hall+14);
            LightRoom(Walk-1,Walk+19);
            foreach(float left in new[]{Rack,Sort}) LightRoom(left-3,left+21);
            LightRoom(Town-8,Town+TownWidth+8);
            LightRoom(StuffLeft-16,StuffLeft+StuffWidth+16);
        }

        void MoveScenery(Vector3 focus)
        {
            foreach(var scene in roomScenes)
                if(scene.Value.gameObject.activeSelf!=(scene.Key==Room)) scene.Value.gameObject.SetActive(scene.Key==Room);
            if(!roomScenery.TryGetValue(Room,out var things)) return;
            float across=focus.x-RoomMiddles[Room], up=(focus.y-CameraRise)*SceneryLift;
            foreach(var thing in things)
            {
                thing.at.localPosition=new Vector3(thing.home.x+across*(1-thing.rate),thing.home.y+up*(1-thing.rate),0);
                if(thing.sway!=0) thing.at.localRotation=Quaternion.Euler(0,0,thing.angle+thing.sway*AirAt(thing.home.x,thing.home.y));
            }
        }
    }
}
