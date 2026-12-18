using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 寶箱（使用者 2026-12-18：不要方塊、多幾種造型、各地放幾個看看）。模型在 tools/blender/chests/build.py。
    /// 碰撞放在固定的 Root 上，外觀是可替換的子物件；蓋子繞後緣的鉸鏈掀開，開的時候裡面亮一下。
    /// </summary>
    public sealed class PetChest
    {
        public enum Kind { Acacia, Brass, Weave, Ember }

        public Kind Type { get; private set; }
        public Transform Root { get; private set; }
        /// <summary>箱子底部中心（地面上）。</summary>
        public Vector3 Pos => Root.position;
        public bool IsOpen { get; private set; }
        /// <summary>放在高處、要三顆疊起來才搆得到。</summary>
        public bool NeedsStack;
        /// <summary>打開時的橫幅（獎勵還沒決定，先放說明）。</summary>
        public string Reward;
        public float TopY { get; private set; }

        public const float Reach = 1.45f;
        private const float OpenTime = 0.7f;     // 先頓一下再彈開，比一路等速打開更像「開寶箱」
        private const float OpenAngle = 108f;    // 蓋子往後倒過垂直一點，靠在鉸鏈上
        private Transform lid;
        private Vector3 hinge, lidShutPos;
        private Quaternion lidShutRot;
        private float openT = -1f;
        private Light glow;

        public static readonly string[] Names = { "金合歡木箱", "旅人的黃銅箱", "流火之民的串珠籃箱", "燼石匣" };

        public static PetChest Spawn(Transform parent, Kind kind, Vector3 ground, float yaw, float scale = 1f)
        {
            var root = new GameObject("Chest" + kind).transform;
            root.SetParent(parent, false);
            root.position = ground;
            root.rotation = Quaternion.Euler(0f, yaw, 0f);
            var chest = new PetChest { Type = kind, Root = root, Reward = Names[(int)kind] + "打開了！（裡面放什麼還沒決定）" };
            var model = PetCozy.Spawn("Chest" + kind, root, ground, scale, yaw);
            if (model != null) chest.lid = FindDeep(model, "Lid");
            else chest.lid = Greybox(root);
            if (chest.lid == null) chest.lid = Greybox(root);

            // 鉸鏈：蓋子在 Root 座標裡的後緣、底邊（前面朝 +Z）
            var lidBounds = LocalBounds(root, chest.lid.gameObject);
            chest.hinge = new Vector3(0f, lidBounds.min.y, lidBounds.min.z);
            chest.lidShutPos = chest.lid.position; chest.lidShutRot = chest.lid.rotation;
            var all = LocalBounds(root, root.gameObject);
            chest.TopY = ground.y + all.max.y;
            var col = root.gameObject.AddComponent<BoxCollider>();
            col.center = all.center; col.size = all.size;
            return chest;
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            openT = 0f;
            var light = new GameObject("ChestGlow");
            light.transform.SetParent(Root, false);
            light.transform.localPosition = new Vector3(0f, (TopY - Root.position.y) * 0.9f, 0.05f);
            glow = light.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = Type == Kind.Ember ? new Color(1f, 0.6f, 0.25f) : new Color(1f, 0.85f, 0.5f);
            glow.range = 2.6f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
        }

        public void Step(float dt)
        {
            if (openT < 0f || lid == null) return;
            openT += dt;
            float k = Mathf.Clamp01(openT / OpenTime);
            float angle = OpenAngle * EaseOutBack(k);
            lid.SetPositionAndRotation(lidShutPos, lidShutRot);
            lid.RotateAround(Root.TransformPoint(hinge), Root.right, -angle);
            // 一打開亮一下，之後留一點餘光，看得出哪些已經開過
            float flash = Mathf.Exp(-Mathf.Pow((openT - 0.45f) / 0.25f, 2f));
            if (glow != null) glow.intensity = 1.4f * flash + 0.35f * Mathf.Clamp01(openT / 0.4f);   // 2.6 會把蓋子內面照成一片亮黄
        }

        private static float EaseOutBack(float t)
        {
            const float c = 1.6f;
            t -= 1f;
            return 1f + (c + 1f) * t * t * t + c * t * t;
        }

        private static Transform FindDeep(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        private static Bounds LocalBounds(Transform space, GameObject target)
        {
            var b = new Bounds();
            bool any = false;
            // 用網格自己的 bounds 再換到 space：世界座標的 AABB 遇到轉過的箱子會變大，鉸鏈會跑到箱子後面
            foreach (var filter in target.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null) continue;
                var mb = filter.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
                    var p = space.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>模型載不到時（例如測試環境少了資源）先用方塊頂著，互動照常。</summary>
        private static Transform Greybox(Transform root)
        {
            var wood = PetArt.NoiseMat("ChestWood", new Color(0.36f, 0.24f, 0.14f), new Color(0.5f, 0.35f, 0.2f), 8f);
            var body = PetRoom.Box(root, "Body", root.TransformPoint(new Vector3(0f, 0.22f, 0f)), new Vector3(0.8f, 0.44f, 0.55f), wood);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            var lid = PetRoom.Box(root, "Lid", root.TransformPoint(new Vector3(0f, 0.5f, 0f)), new Vector3(0.84f, 0.12f, 0.58f), wood);
            Object.DestroyImmediate(lid.GetComponent<Collider>());
            lid.transform.rotation = root.rotation; body.transform.rotation = root.rotation;
            return lid.transform;
        }
    }
}
