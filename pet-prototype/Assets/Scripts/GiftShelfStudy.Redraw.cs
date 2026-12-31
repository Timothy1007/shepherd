using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // Every drawing in the packing room is rendered once more at the size it is shown, in the manner of its layer.
    // The code keeps naming the original atlas and region; this looks up the redrawn copy.
    // Built by tools/art/packing/bench/build.py from the list that the room itself reports.
    public sealed partial class GiftShelfStudy
    {
        // Play: soft plum outline and modelled form. Far: tone only. Near: plain dark silhouette.
        const string PlayLayer="play", FarLayer="far", NearLayer="near";

        const string RoomSheet="Room";
        // Everything in front of the hero shares one dark tone, whatever it is.
        static readonly Color NearTint=new Color(.34f,.29f,.42f);

        readonly Dictionary<string,Sprite> redrawn=new Dictionary<string,Sprite>();
        bool redrawnLoaded;

        // What the packing room asked for, and which of these still show the original drawing.
        public readonly SortedSet<string> ArtRequests=new SortedSet<string>(System.StringComparer.Ordinal);
        public readonly SortedSet<string> OldDrawings=new SortedSet<string>(System.StringComparer.Ordinal);

        static string LayerOf(float rate,int order) =>
            rate>1?NearLayer:order<=-30 && rate!=MachineRate?FarLayer:PlayLayer;

        // Region in ten-thousandths of the atlas from its top left, then the shown size in centimetres.
        static string ArtKey(Sprite sprite,float width,float height,string layer)
        {
            var sheet=sprite.texture;
            var r=sprite.rect;
            int Share(float part,float whole) => Mathf.RoundToInt(part/whole*10000);
            return string.Join(" ",sheet.name,Share(r.x,sheet.width),Share(sheet.height-r.yMax,sheet.height),
                Share(r.width,sheet.width),Share(r.height,sheet.height),
                Mathf.RoundToInt(Mathf.Abs(width)*100),Mathf.RoundToInt(Mathf.Abs(height)*100),layer);
        }

        void LoadRedrawn()
        {
            redrawnLoaded=true;
            var list=Resources.Load<TextAsset>("Cozy/Room/Index");
            if(!list) return;
            foreach(string line in list.text.Split('\n'))
            {
                // key = sheet x y width height, in pixels from the top left
                int split=line.IndexOf('=');
                if(split<0) continue;
                var at=line.Substring(split+1).Trim().Split(' ');
                var sheet=Resources.Load<Texture2D>("Cozy/Room/"+at[0]);
                float Number(int i) => float.Parse(at[i],CultureInfo.InvariantCulture);
                redrawn[line.Substring(0,split).Trim()]=Cut(sheet,Number(1)/sheet.width,Number(2)/sheet.height,
                    Number(3)/sheet.width,Number(4)/sheet.height);
            }
        }

        Sprite Redraw(Sprite sprite,float width,float height,float rate,int order)
        {
            // Plain strips and generated glows have no drawing. Bench pictures are already made for one place.
            if(!sprite || sprite.texture.width<128) return sprite;
            // The dark frame around the view is a soft gradient that follows the camera, not a drawing.
            if(sprite.texture.name=="TableFrame" || sprite.texture.name.StartsWith(RoomSheet)) return sprite;
            if(Resources.Load<Texture2D>("Cozy/Bench/"+sprite.texture.name)==sprite.texture) return sprite;
            if(!redrawnLoaded) LoadRedrawn();
            string key=ArtKey(sprite,width,height,LayerOf(rate,order));
            ArtRequests.Add(key);
            if(redrawn.TryGetValue(key,out Sprite better)) return better;
            OldDrawings.Add(key);
            return sprite;
        }

        // For drawings that change during play. The new picture keeps the size the old one had on screen.
        void Swap(SpriteRenderer art,Sprite drawing,Vector2 size)
        {
            var better=Redraw(drawing,size.x,size.y,1,art.sortingOrder);
            art.sprite=better;
            art.transform.localScale=new Vector3(size.x/better.bounds.size.x,size.y/better.bounds.size.y,1);
        }
    }
}