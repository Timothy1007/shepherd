using UnityEngine;

namespace PetProto.ToyFactory
{
    // 定位點和碰撞歸 FactoryHands。這條軟臂只在角色的局部座標內補上袖口到手腕的距離。
    sealed class PinkSpirit
    {
        const int Rings = 13, Sides = 10;
        const float ExtendSeconds = .075f, ReturnSeconds = .19f;
        readonly SpiritHand hand;
        readonly Transform root, palm, look;
        readonly float side;
        readonly Vector3[] vertices = new Vector3[Rings * Sides], normals = new Vector3[Rings * Sides];
        readonly Mesh tube;
        readonly GameObject arm;
        Vector3 lastTarget;
        float amount;


        public PinkSpirit(SpiritHand source, Transform owner, GameObject prefab, Material material)
        {
            hand = source;
            root = owner;
            side = source.Side == HandSide.Left ? -1 : 1;
            look = hand.Anchor.Find("Look");
            if (look) look.gameObject.SetActive(false);
            palm = new GameObject("SpiritPalm").transform;
            palm.SetParent(hand.Anchor, false);
            Object.Instantiate(prefab, palm, false);
            foreach (var skin in palm.GetComponentsInChildren<Renderer>()) skin.sharedMaterial = material;
            arm = new GameObject("Jelly " + hand.Side, typeof(MeshFilter), typeof(MeshRenderer));
            arm.transform.SetParent(owner, false);
            tube = new Mesh { name = arm.name };
            tube.MarkDynamic();
            var indices = new int[(Rings-1)*Sides*6];
            var colors = new Color32[vertices.Length];
            int index = 0;
            for (int ring = 0; ring < Rings; ring++)
            for (int j = 0; j < Sides; j++)
            {
                int a = ring*Sides + j, b = ring*Sides + (j+1)%Sides;
                colors[a] = new Color32(60, (byte)(75+ring*6), 255, 255);
                if (ring == Rings-1) continue;
                indices[index++] = a; indices[index++] = b; indices[index++] = a+Sides;
                indices[index++] = b; indices[index++] = b+Sides; indices[index++] = a+Sides;
            }
            tube.vertices = vertices;
            tube.colors32 = colors;
            tube.triangles = indices;
            arm.GetComponent<MeshFilter>().sharedMesh = tube;
            arm.GetComponent<MeshRenderer>().sharedMaterial = material;
            arm.SetActive(false);
            palm.gameObject.SetActive(false);
        }

        public void Pose(float dt, bool heavy)
        {
            bool active = hand.Held != null || hand.Stretch > 0 || heavy;
            amount = Mathf.MoveTowards(amount, active ? 1 : 0, dt/(active ? ExtendSeconds : ReturnSeconds));
            bool shown = amount > 0;
            if (arm.activeSelf != shown)
            {
                arm.SetActive(shown);
                palm.gameObject.SetActive(shown);
            }
            if (!shown) return;
            float t = Mathf.SmoothStep(0, 1, amount);
            if (active)
            {
                lastTarget = root.InverseTransformPoint(hand.Anchor.position);
                if (hand.Held != null)
                {
                    // 讓手掌貼住物件外側，避免被整顆小物或大箱遮住。
                    var item = hand.Held;
                    var contact = item.transform.position + item.transform.rotation *
                        new Vector3(side*(item.Size.x*.5f+.024f), heavy ? -.024f : -.06f, 0);
                    lastTarget = root.InverseTransformPoint(contact);
                }
            }
            Vector3 start = new Vector3(side*.291f, .064f, .016f);
            if (hand.Held == null && active)
                lastTarget.x = side*Mathf.Max(.35f, side*lastTarget.x);
            Vector3 wrist = lastTarget + new Vector3(side*.015f, -.067f, -.032f);
            Vector3 end = Vector3.Lerp(start, wrist, t);
            Vector3 bend = (start+end)*.5f + new Vector3(side*.16f, -.145f, .13f)*t;
            // 掌心朝向物件，抓住時手指向內收，投擲時向前送。
            palm.position = root.TransformPoint(end);
            palm.rotation = root.rotation * Quaternion.Euler(
                hand.Held == null ? 65 : 19, hand.Held == null ? 0 : -side*73, side*5);
            float size = t*(heavy ? 1.15f : 1);
            palm.localScale = new Vector3(side*size, size*(1 + .22f*hand.Stretch), size);
            // 軟臂的最後一圈埋入掌心，避免彎腕時露出截面。
            end += root.InverseTransformDirection(palm.up)*(.061f*size);
            Vector3 across = Vector3.forward;
            for (int ring = 0; ring < Rings; ring++)
            {
                float f = ring/(Rings-1f);
                Vector3 p = Vector3.Lerp(start,bend,f), q = Vector3.Lerp(bend,end,f);
                Vector3 center = Vector3.Lerp(p,q,f);
                Vector3 axis = (q-p).normalized;
                if (axis.sqrMagnitude < .5f) axis = Vector3.up;
                if (Mathf.Abs(Vector3.Dot(across,axis)) > .995f) across = Mathf.Abs(axis.y)<.8f ? Vector3.up : Vector3.right;
                Vector3 other = Vector3.Cross(axis,across).normalized;
                across = Vector3.Cross(other,axis);
                float radius = (.052f - .012f*Mathf.Sin(f*Mathf.PI))*size
                    * Mathf.Lerp(1,.46f,Mathf.SmoothStep(0,1,(f-.83f)/.17f));
                for (int j = 0; j < Sides; j++)
                {
                    float a = j*2*Mathf.PI/Sides;
                    int i = ring*Sides+j;
                    normals[i] = across*Mathf.Cos(a) + other*Mathf.Sin(a);
                    vertices[i] = center + normals[i]*radius;
                }
            }
            tube.vertices = vertices;
            tube.normals = normals;
            tube.RecalculateBounds();
        }

        public void Release()
        {
            if (look) look.gameObject.SetActive(true);
            if (palm) Object.Destroy(palm.gameObject);
            if (arm) Object.Destroy(arm);
            Object.Destroy(tube);
        }
    }
}
