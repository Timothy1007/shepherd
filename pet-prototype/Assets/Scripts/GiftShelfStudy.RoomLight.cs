using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // Gives a finished room the indoor light: every drawing in it gets the material of its depth. The art, its colours
    // and its order stay as they are, so a room can be repainted without touching this file.
    public sealed partial class GiftShelfStudy
    {
        static readonly int RoomHero=Shader.PropertyToID("_RoomHero"), RoomFriend=Shader.PropertyToID("_RoomFriend"),
            RoomSky=Shader.PropertyToID("_RoomSky");
        // The shaft's window only reaches down to about the middle of the climb.
        const float WellSkyFrom=2.5f, WellSkyTo=13.5f;

        enum Layer { Far, Middle, Stand, Thread, Near }
        readonly Dictionary<Layer,Material> roomPaints=new Dictionary<Layer,Material>();

        Material RoomPaint(Layer layer)
        {
            if(roomPaints.TryGetValue(layer,out var paint)) return paint;
            paint=new Material(Resources.Load<Shader>("Cozy/RoomPaper"));
            void Set(float level,float reach,float spread,float dusty,float sky)
            {
                paint.SetFloat("_Level",level);
                paint.SetFloat("_Reach",reach);
                paint.SetFloat("_Spread",spread);
                paint.SetFloat("_Dusty",dusty);
                paint.SetFloat("_Sky",sky);
            }
            if(layer==Layer.Far) Set(.2f,.3f,.03f,.3f,.62f);
            else if(layer==Layer.Middle) Set(.2f,.5f,.05f,.2f,.3f);
            else if(layer==Layer.Stand) Set(.24f,.95f,.085f,0,.24f);
            // What has to be hit stays readable from across the room.
            else if(layer==Layer.Thread) Set(.55f,.6f,.085f,0,.1f);
            else Set(.1f,.12f,.085f,.2f,.06f);
            roomPaints.Add(layer,paint);
            return paint;
        }

        static Layer LayerOf(int order) => order<=-55?Layer.Far:order<=-30?Layer.Middle:order<=-10?Layer.Stand
            :order<9?Layer.Thread:Layer.Near;

        void LightRoom(float left,float right)
        {
            foreach(var plane in planes.Values)
            foreach(var art in plane.GetComponentsInChildren<SpriteRenderer>(true))
            {
                float x=art.transform.position.x;
                if(x<left || x>right) continue;
                // Glows are lights themselves.
                if(art.sprite==glint && art.sharedMaterial==haze) continue;
                art.sharedMaterial=RoomPaint(LayerOf(art.sortingOrder));
            }
        }

        void MoveRoomLight()
        {
            Vector3 foot=Player.transform.position, friend=companion.transform.position;
            Shader.SetGlobalVector(RoomHero,new Vector4(foot.x,foot.y+.45f,0,1));
            Shader.SetGlobalVector(RoomFriend,new Vector4(friend.x,friend.y,0,MofuPresent?1:0));
            var sky=RoomSkies.TryGetValue(Room,out var heights)?heights:new Vector2(WellSkyFrom,WellSkyTo);
            Shader.SetGlobalVector(RoomSky,new Vector4(sky.x,sky.y,0,0));
        }

        void ReleaseRoomLight()
        {
            foreach(var paint in roomPaints.Values) if(paint) Destroy(paint);
            roomPaints.Clear();
        }
    }
}