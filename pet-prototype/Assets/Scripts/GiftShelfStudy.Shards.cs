using UnityEngine;

namespace PetProto.ToyFactory
{
    // What flies off when a swing lands: pieces of the thing that was hit, thrown the way the sleeve
    // travels. A burst of rays read as a sun and said nothing about the material or the direction.
    public sealed partial class GiftShelfStudy
    {
        enum ShardArt { Cotton, Thread, BrassChip, BrassCurl, Splinter, WoodChip, Scrap, Dent }
        const float ShardSeconds=.42f, ShardFall=9;
        const int HitShards=5, BreakShards=8;
        // The drawn cuff ends about .9 m ahead at full stretch. A contact closer than that lands on the hero's face.
        const float CuffReach=1, CuffNear=.78f, TargetHalfWidth=.1f;
        // The glint only marks the contact. It is gone soon after the freeze ends.
        const float GlintSeconds=.05f, DentSeconds=.17f;

        static readonly ShardArt[] brassMix={ShardArt.BrassChip,ShardArt.BrassCurl,ShardArt.BrassChip};
        static readonly ShardArt[] woodMix={ShardArt.Splinter,ShardArt.WoodChip,ShardArt.Splinter};
        static readonly ShardArt[] clothMix={ShardArt.Thread,ShardArt.Cotton,ShardArt.Scrap,ShardArt.Thread};

        readonly Sprite[] shardArt=new Sprite[8];
        readonly SpriteRenderer[] shards=new SpriteRenderer[BreakShards];
        ShardArt[] shardMix=clothMix;
        SpriteRenderer dent, dented;
        int shardCount, shardDirection=1;
        float shardTime;
        Vector3 dentedFrom;

        void BuildShards(Texture2D art)
        {
            for(int i=0;i<shardArt.Length;i++) shardArt[i]=Cut(art,.5f+i%4*.125f,i/4*.25f,.125f,.25f);
            for(int i=0;i<shards.Length;i++) shards[i]=Piece(shardArt[0],1,7,0,0,.2f,.2f,Color.white);
            dent=Piece(shardArt[(int)ShardArt.Dent],1,7,0,0,.3f,.3f,Color.white);
        }

        void ResetShards()
        {
            shardTime=0;
            shardCount=0;
            dented=null;
        }

        void ThrowShards(FactorySound sound,bool broke)
        {
            shardMix=sound==FactorySound.Metal?brassMix:sound==FactorySound.Wood?woodMix:clothMix;
            shardCount=broke?BreakShards:HitShards;
            shardDirection=direction;
            shardTime=ShardSeconds;
            dented=null;
            // These replace the older two-sided scraps of the same hit.
            debris=0;
        }

        // Where the cuff meets the near side of the target, not the middle of the target.
        float ContactX(float x)
        {
            float foot=Player.transform.position.x;
            return foot+direction*Mathf.Clamp((x-foot)*direction-TargetHalfWidth,CuffNear,CuffReach);
        }

        // The dent follows whatever was hit while it is pushed away.
        void DentOn(SpriteRenderer body)
        {
            if(shardMix!=brassMix || shardTime<ShardSeconds) return;
            dented=body;
            dentedFrom=body.transform.localPosition;
        }

        void DrawShards()
        {
            float age=ShardSeconds-shardTime;
            for(int i=0;i<shards.Length;i++)
            {
                var shard=shards[i];
                // Nothing leaves until the freeze ends, or the pieces sit in a clump on the cuff.
                shard.enabled=shardTime>0 && age>0 && i<shardCount;
                if(!shard.enabled) continue;
                var kind=shardMix[i%shardMix.Length];
                bool soft=kind==ShardArt.Cotton || kind==ShardArt.Thread || kind==ShardArt.Scrap;
                float t=age/ShardSeconds;
                // Two unrelated steps for speed and height, or the pieces line up on one diagonal.
                float spread=Mathf.Repeat(i*.618f+.2f,1);
                float lift=Mathf.Repeat(i*.414f+.35f,1);
                float speed=Mathf.Lerp(1.4f,5.4f,spread)*(soft?.8f:1);
                float rise=Mathf.Lerp(.5f,3.5f,lift)*(soft?.8f:1);
                float forward=speed*age*(1-(soft?.45f:.22f)*t);
                float up=rise*age-.5f*ShardFall*(soft?.45f:1)*age*age;
                shard.sprite=shardArt[(int)kind];
                shard.flipX=shardDirection<0;
                shard.transform.localPosition=sparkAt+new Vector3(shardDirection*forward,up+(lift-.5f)*.14f,0);
                shard.transform.localRotation=Quaternion.Euler(0,0,-shardDirection*(i*50+age*(soft?260:760)));
                float size=(kind==ShardArt.Splinter?.32f:soft?.26f:.22f)*(1-.12f*(i%3));
                shard.transform.localScale=Vector3.one*(size/shard.sprite.bounds.size.x);
                shard.color=new Color(1,1,1,1-Mathf.Pow(t,4));
            }
            dent.enabled=dented && dented.enabled && shardTime>0 && age<DentSeconds;
            if(!dent.enabled) return;
            dent.flipX=shardDirection<0;
            dent.transform.localPosition=sparkAt+dented.transform.localPosition-dentedFrom+new Vector3(shardDirection*.1f,-.13f,0);
            dent.color=new Color(1,1,1,1-age/DentSeconds);
        }
    }
}
