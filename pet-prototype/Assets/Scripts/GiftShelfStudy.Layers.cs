using System.Collections.Generic;
using UnityEngine;

namespace PetProto.ToyFactory
{
    // All artwork moves relative to the same camera, with the walkable surfaces at ratio 1.
    public sealed partial class GiftShelfStudy
    {
        readonly List<Sprite> cuts = new List<Sprite>();
        readonly List<SpriteRenderer> dust = new List<SpriteRenderer>();
        readonly List<Transform> wheels = new List<Transform>();
        readonly List<Transform> lights = new List<Transform>();
        readonly Dictionary<float,Transform> planes = new Dictionary<float,Transform>();
        GameObject theatre;
        Transform lift;
        Sprite bar, cog, spool, parcels, rack, glint, idle;
        Sprite[] poses;
        float clock, stride, landed;
        bool inAir;
        Material haze;

        Sprite Cut(Texture2D source, float x, float top, float w, float h)
        {
            var rect = new Rect(source.width*x,source.height*(1-top-h),source.width*w,source.height*h);
            var sprite = Sprite.Create(source,rect,Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
            cuts.Add(sprite);
            return sprite;
        }

        SpriteRenderer Piece(Sprite sprite, float rate, int order, float x, float y,
                             float width, float height, Color tint, float angle=0)
        {
            if (!planes.TryGetValue(rate,out Transform plane))
            {
                plane = new GameObject("Travel "+rate).transform;
                plane.SetParent(theatre.transform,false);
                planes.Add(rate,plane);
            }
            var sr = new GameObject(sprite.texture.name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(plane,false);
            sr.sprite = sprite;
            sr.sortingOrder = order;
            sr.color = tint;
            sr.transform.localPosition = new Vector3(x,y,0);
            sr.transform.localRotation = Quaternion.Euler(0,0,angle);
            sr.transform.localScale = new Vector3(width/sprite.bounds.size.x,height/sprite.bounds.size.y,1);
            if (rate>1) sr.sharedMaterial = haze;
            return sr;
        }

        void BuildLayers()
        {
            theatre = new GameObject("Paper stage");
            theatre.transform.SetParent(transform,false);
            theatre.transform.localPosition = new Vector3(0,0,-11);
            haze = new Material(Resources.Load<Shader>("Cozy/NearPaper"));
            var props = Resources.Load<Texture2D>("Cozy/DispatchProps");
            var sky = Resources.Load<Texture2D>("Cozy/DispatchDistance");
            var wood = Resources.Load<Texture2D>("Cozy/SideDispatch");
            rack = Cut(props,.008f,.004f,.477f,.49f);
            spool = Cut(props,.507f,.004f,.49f,.49f);
            parcels = Cut(props,.004f,.514f,.49f,.48f);
            cog = Cut(props,.501f,.496f,.491f,.49f);
            bar = Cut(wood,.28f,.594f,.137f,.024f);
            glint = Cut(Texture2D.whiteTexture,0,0,1,1);
            Piece(Cut(sky,0,0,1,1),.1f,-80,0,5.75f,26,15.3f,new Color(.38f,.4f,.59f));
            // A recessed silhouette beyond the playable wall lets the camera track to the ladder.
            foreach (int sign in new[]{-1,1})
            {
                Piece(glint,1,-12,sign*12.45f,4.5f,5.9f,18,new Color(.055f,.042f,.116f));
                Piece(rack,1,-11,sign*11.53f,3.9f,4.13f,8.3f,new Color(.22f,.19f,.35f));
                Piece(bar,1,-10,sign*9.53f,4.7f,16,.18f,new Color(.38f,.33f,.49f),90);
            }
            var deep = new Color(.24f,.28f,.46f,.82f);
            foreach(float x in new[]{-10f,-4.6f,4.1f,10f})
            {
                float y = x<0 ? 4.8f : 5.6f;
                wheels.Add(Piece(cog,.28f,-72,x,y,4.85f,4.85f,deep).transform);
                Piece(bar,.38f,-70,x,y,19,.28f,deep,90);
            }
            for (int j=-3;j<=3;j++)
            {
                float h = j==0 ? 2.15f : (j%2==0?5.6f:3.75f);
                Piece(rack,.51f,-60,j*3.76f,h*.5f-.22f,4.34f,h,new Color(.35f,.32f,.47f));
            }
            for (int j=-2;j<=2;j++)
            {
                float x = j*5.2f+1.25f;
                Piece(bar,.68f,-54,x,4.7f,18,.31f,deep,90);
                Piece(bar,.68f,-54,x+1.13f,5,3.4f,.23f,deep,38);
                Piece(j%2==0?spool:parcels,.8f,-45,x,.91f,2.55f,2.41f,new Color(.38f,.33f,.52f));
            }
            Piece(bar,.68f,-53,0,6.03f,25,.28f,deep);
            Piece(Cut(wood,0,.888f,1,.111f),1,-19,0,-.62f,20,1.27f,Color.white);
            // Platform positions match the independent traversal prototype.
            foreach (float x in new[]{-9.28f,-4.88f})
                Piece(bar,1,-33,x,1.62f,3.28f,.2f,new Color(.57f,.59f,.81f),90);
            foreach (float x in new[]{-7.85f,-6.55f})
            {
                Piece(bar,1,-28,x,1.8f,3.32f,.123f,Color.white,90);
                Piece(cog,1,-25,x,.19f,.41f,.41f,Color.white);
            }
            for(int j=0;j<10;j++) Piece(bar,1,-26,-7.2f,.29f+j*.31f,1.35f,.106f,Color.white);
            lift = new GameObject("Moving deck").transform;
            lift.SetParent(planes[1],false);
            foreach (float x in new[]{-4.32f,-1.68f})
                Piece(bar,1,-30,x,8.3f,10,.068f,Color.white,90).transform.SetParent(lift,false);
            Piece(bar,1,-23,-7.1f,3.17f,4.8f,.26f,Color.white);
            Piece(bar,1,-23,-3,3.17f,3,.26f,Color.white).transform.SetParent(lift,false);
            foreach(float edge in new[]{-.78f,.78f})
                Piece(bar,1,-32,edge,8.19f,1.52f,.14f,Color.white,90);
            Piece(bar,1,-32,0,8.94f,1.7f,.14f,Color.white);
            Piece(glint,1,-36,0,8.17f,1.95f,2.14f,Color.white).sharedMaterial=haze;
            Piece(bar,1,-23,2,7.05f,3.3f,.26f,Color.white);
            Piece(bar,1,-23,0,7.41f,1.44f,.18f,Color.white);
            foreach(var spot in new[]{new Vector2(-8.8f,0),new Vector2(-5.62f,3.3f),new Vector2(3.43f,7.18f),new Vector2(7,0)})
            {
                Piece(bar,1,-21,spot.x,spot.y+.23f,.48f,.39f,new Color(.7f,.68f,.94f),90);
                Piece(bar,1,-19,spot.x,spot.y+.47f,.56f,.1f,Color.white);
                lights.Add(Piece(glint,1,-18,spot.x,spot.y+.78f,1.58f,1.58f,Color.white).transform);
                lights[lights.Count-1].GetComponent<SpriteRenderer>().sharedMaterial=haze;
            }
            var near = new Color(.16f,.13f,.26f);
            for(int j=-2;j<=2;j++)
            {
                Piece(j%2==0?spool:parcels,1.24f,5,j*5.65f,-1.32f,2.91f,2.68f,near);
                wheels.Add(Piece(cog,1.43f,6,j*6.8f+3.4f,-1.52f,3.2f,3.2f,near).transform);
            }
            var random = new System.Random(244);
            for(int j=0;j<112;j++)
            {
                float size = .04f+.105f*(float)random.NextDouble();
                var p = Piece(glint,j%2==0?.56f:1.12f,j%2==0?-48:4,(float)random.NextDouble()*22-11,0,
                              size,size,new Color(1,.79f,1,.52f));
                p.sharedMaterial=haze;
                dust.Add(p);
            }
            idle=character.sprite;
            BuildCompanion();
            var sheet=Resources.Load<Texture2D>("Cozy/PillowMotion");
            poses=new Sprite[9];
            for (int i=0;i<9;i++)
                poses[i]=Cut(sheet,(i%3)/3f+.003f,(i/3)/3f+.005f,.326f,.322f);
        }

        void AnimateSide(float dt, float cameraX)
        {
            clock+=dt;
            theatre.SetActive(flat);
            if(flat)
            {
                foreach(var pair in planes)
                    pair.Value.localPosition = Vector3.right*cameraX*(1-pair.Key);
                for(int j=0;j<wheels.Count;j++)
                    wheels[j].localRotation=Quaternion.Euler(0,0,clock*(j%2==0?6:-5));
                for(int j=0;j<dust.Count;j++)
                {
                    var t=dust[j].transform;
                    t.localPosition=new Vector3(t.localPosition.x,
                        Mathf.Repeat(j*4.076f+clock*(.065f+.033f*(j%5)),11)-1,0);
                }
            }
            float speed = Mathf.Abs(Player.Velocity.x);
            bool climbing = Route.Pose == SidePose.Climb;
            bool supported = Route.Gripping || Route.Riding || Player.Grounded || dt == 0;
            if (supported && inAir) landed=.085f;
            inAir = !supported;
            landed = Mathf.Max(0,landed-dt);
            if (supported) stride = Mathf.Repeat(stride+dt*speed*3.45f,6);
            int pose = inAir ? (Player.Velocity.y>0 ? 7 : 8)
                : Route.Gripping || speed < .14f ? -1 : (int)stride;
            var foot = character.transform.position;
            if (supported) foot.y -= .028f;
            if (pose < 0)
            {
                // Level the two original sleeve tips without stretching the silhouette.
                character.sprite = idle;
                character.transform.localScale = Vector3.one*1.01f;
                float lean = climbing ? Mathf.Sin(foot.y*10)*3 : 0;
                character.transform.Rotate(0,0,facing*(-9+lean));
                character.transform.position = foot + Vector3.up*(.411f+.004f*Mathf.Sin(clock*3)-landed*.35f);
            }
            else
            {
                character.sprite = poses[pose];
                float scale = 1.018f / character.sprite.bounds.size.x;
                // Retain all six drawings, reduce only the variation in crown height.
                float stretch = inAir ? 1 : Mathf.Lerp(1,309f/(ContactRow[pose]-CrownRow[pose]),.64f);
                character.transform.localScale = new Vector3(scale,scale*stretch,1);
                float rise = (ContactRow[pose]/1254f-.166f)*1.018f/.326f * stretch;
                character.transform.position = foot + character.transform.up*(rise-landed*.32f);
            }
            FollowCompanion(dt,foot);
        }

        static readonly float[] CrownRow = {44,54,66,70,50,36};
        static readonly float[] ContactRow = {365,361,363,351,353,359,369,307,327};
        SpriteRenderer companion, pinkHalo, aquaHalo;
        Vector2 hover, hoverVelocity;
        int companionSide;
        bool snapCompanion;
        const float CompanionWidth = 1.32f, HoverSpacing = 1.16f;

        SpriteRenderer Halo(string label, Color tint, float diameter)
        {
            var halo = new GameObject(label).AddComponent<SpriteRenderer>();
            halo.transform.SetParent(transform,false);
            halo.sprite = glint;
            halo.sortingOrder = -2;
            halo.sharedMaterial = haze;
            halo.color = tint;
            halo.transform.localScale = Vector3.one*(diameter/glint.bounds.size.x);
            return halo;
        }

        void BuildCompanion()
        {
            companion = Illustration("MofuHover",CompanionWidth,0);
            pinkHalo = Halo("Rose",new Color(1,.24f,.49f,.32f),1.84f);
            aquaHalo = Halo("Dream",new Color(.14f,.69f,1,.27f),1.72f);
        }

        void FollowCompanion(float dt,Vector3 foot)
        {
            // Keep the hovering partner outside the ladder and lift hints. Cross over the ears on a turnaround.
            bool climb = Route.Pose == SidePose.Climb;
            if (climb || foot.x < -7.55f) companionSide = 1;
            else if (foot.x > 7.55f) companionSide = -1;
            else if (Mathf.Abs(Player.Velocity.x)>.55f && Player.Grounded) companionSide = -facing;

            float phase = clock*3.35f;
            float height = climb ? 1.12f : .87f;
            Vector2 target = new Vector2(foot.x+companionSide*HoverSpacing,foot.y+height+.078f*Mathf.Sin(phase));
            if (snapCompanion || (hover-target).sqrMagnitude>16)
            {
                hover = target;
                hoverVelocity = Vector2.zero;
                snapCompanion = false;
            }
            hover = Vector2.SmoothDamp(hover,target,ref hoverVelocity,.16f,12,dt);
            float gap = hover.x-foot.x;
            float arch = 1-Mathf.SmoothStep(0,1,Mathf.Abs(gap)/HoverSpacing);
            float y = Mathf.Max(foot.y+.68f,hover.y) + arch*.76f;
            if (Mathf.Abs(gap)>.18f) companion.flipX = gap<0;
            var at = new Vector3(hover.x,y,foot.z);
            companion.transform.position = at;
            companion.transform.rotation = Quaternion.Euler(flat ? 0 : 8,0,3*Mathf.Sin(phase-.6f)-hoverVelocity.x*1.2f);
            pinkHalo.transform.position = foot + Vector3.up*.39f;
            aquaHalo.transform.position = at;
            pinkHalo.transform.rotation = aquaHalo.transform.rotation = Quaternion.Euler(flat ? 0 : 8,0,0);
        }

        void ReleaseLayers()
        {
            if(character && idle) character.sprite=idle;
            foreach(var sprite in cuts) if(sprite) Destroy(sprite);
            if(haze) Destroy(haze);
            if(companion) Destroy(companion.sprite);

        }
    }
}
