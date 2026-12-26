using UnityEngine;

namespace PetProto.ToyFactory
{
    public sealed partial class GiftShelfStudy
    {
        [SerializeField] bool sideStudy;
        const float Lane = 5.4f, SideHeight = 6.25f, CameraRise = 2.04f;
        const float SideSpeed = 3.5f, Ease = .19f, DeadBand = .72f;
        const float FirstX = -4.35f;
        float trackingX, trackingSpeed;
        int facing;
        bool flat = true, useModel;
        SpriteRenderer paper, character;

        SpriteRenderer Illustration(string resource, float width, int order)
        {
            Texture2D art = Resources.Load<Texture2D>("Cozy/" + resource);
            var layer = new GameObject(resource).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(transform,false);
            layer.sprite = Sprite.Create(art,new Rect(0,0,art.width,art.height),Vector2.one*.5f,
                                        art.width/width,0,SpriteMeshType.FullRect);
            layer.sortingOrder = order;
            return layer;
        }

        void ReleaseIllustrations()
        {
            if (paper) Destroy(paper.sprite);
            if (character) Destroy(character.sprite);
        }

        void BeginSide()
        {
            foreach (var m in paints) m.SetFloat("_Side",1);
            paper = Illustration("SideDispatch",20,0);
            // 原畫地板線在高度的 89%，明確固定畫布高度，避免匯入設定改變比例。
            paper.transform.localScale = new Vector3(1,11.25f/paper.sprite.bounds.size.y,1);
            paper.transform.position = new Vector3(0,4.38f,-11);
            character = Illustration("SidePillow",.92f,1);
            Eye.nearClipPlane = .06f;
            Physics.SyncTransforms();
            ResetSide();
            FrameSide(0);
        }

        void ResetSide()
        {
            Player.Teleport(new Vector3(FirstX,.02f,Lane), 142);
            trackingX = FirstX + .58f;
            trackingSpeed = 0;
            facing = 1;
        }

        void StepSide(float dt)
        {
            if (Input.GetKeyDown(KeyCode.R)) { Wide = false; ResetSide(); }
            if (Input.GetKeyDown(KeyCode.Tab)) flat = !flat;
            if (Input.GetKeyDown(KeyCode.V)) Wide = !Wide;
            if (!flat && Input.GetKeyDown(KeyCode.M)) useModel = !useModel;
            float x = Mathf.Clamp(Keys(KeyCode.A,KeyCode.D,KeyCode.S,KeyCode.W).x +
                        Keys(KeyCode.LeftArrow,KeyCode.RightArrow,KeyCode.DownArrow,KeyCode.UpArrow).x,-1,1);
            if (x != 0) facing = x>0 ? 1 : -1;
            Player.Step(dt, Vector3.right*x, Input.GetKeyDown(KeyCode.Space),SideSpeed);
            Player.transform.rotation = Quaternion.Euler(0,142*facing,0);
        }

        void FrameSide(float dt)
        {
            var pos = Player.transform.position;
            paints[1].SetVector("_PillowFoot",pos);
            bool drawModel = !flat && useModel;
            if (Player.Visual.gameObject.activeSelf != drawModel) Player.Visual.gameObject.SetActive(drawModel);
            character.enabled = !drawModel;
            character.flipX = facing<0;
            character.transform.position = new Vector3(pos.x,pos.y+.401f,flat ? -12 : Lane);
            character.transform.rotation = Quaternion.Euler(flat ? 0 : 8,0,0);
            paper.enabled = flat;
            Eye.farClipPlane = flat ? 12 : 85;
            float halfWidth = SideHeight * .5f * Eye.aspect;
            float bound = Mathf.Max(0,9.82f-halfWidth);
            float delta = Player.transform.position.x - trackingX;
            float target = trackingX+delta-Mathf.Clamp(delta,-DeadBand,DeadBand);
            trackingX = Mathf.Clamp(Mathf.SmoothDamp(trackingX,target,ref trackingSpeed,Ease,8,dt),-bound,bound);
            float heightSpan = Mathf.Min(SideHeight,19.96f/Eye.aspect);
            // 全景只用來比較構圖，不因角色移動而切換或追焦。
            if (Wide) heightSpan = Mathf.Max(11.25f,20/Eye.aspect);
            Eye.orthographic = flat;
            Eye.orthographicSize = heightSpan*.5f;
            Eye.fieldOfView = 45;
            Quaternion angle = Quaternion.Euler(flat ? 0 : 8,0,0);
            float arm = flat ? 7 : heightSpan*.5f/Mathf.Tan(Eye.fieldOfView*.5f*Mathf.Deg2Rad);
            float centre = Wide ? 4.34f : CameraRise*heightSpan/SideHeight;
            var focus = new Vector3(Wide ? 0 : trackingX, centre, flat ? -12 : Lane);
            Eye.transform.SetPositionAndRotation(focus + angle*Vector3.back*arm,angle);
        }
    }
}
