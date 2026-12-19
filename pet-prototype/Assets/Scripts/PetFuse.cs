using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    /// <summary>
    /// 引線（使用者 2026-12-19：點火不要每次都吐火，可以做引線一路燒到一個地方）。
    /// 地上一串浸過油的繩子，從頭點著以後火自己沿著線走；燒過的地方變黑。
    /// 這裡只管外觀和「燒到哪裡」，誰點、燒完要做什麼由遊戲決定（PetGame.CellarPuzzle）。
    /// </summary>
    public sealed class PetFuse
    {
        private const float PieceLength = 0.24f;   // 一段一段的繩子，燒過就換成焦黑；短一點燒起來才連續
        private static Material rope, charred;

        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<float> along = new List<float>();
        private readonly List<(Renderer renderer, float at)> pieces = new List<(Renderer, float)>();
        public float Length { get; private set; }
        public Transform Root { get; private set; }       // 段落用世界座標擺；整條要一起動（例如被吊起來）就移這個
        public float Burnt { get; private set; } = -1f;    // 燒到第幾公尺；-1 = 還沒點
        public bool Burning => Burnt >= 0f && Burnt < Length;
        public bool BurntOut => Burnt >= Length;

        public static PetFuse Lay(Transform parent, string name, IList<Vector3> worldPoints)
        {
            if (rope == null)
            {
                rope = PetArt.NoiseMat("FuseRope", new Color(0.42f, 0.3f, 0.18f), new Color(0.58f, 0.43f, 0.26f), 9f);
                charred = PetArt.NoiseMat("FuseCharred", new Color(0.05f, 0.045f, 0.04f), new Color(0.14f, 0.11f, 0.09f), 9f);
            }
            var fuse = new PetFuse();
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            fuse.Root = root;
            float total = 0f;
            for (int i = 0; i < worldPoints.Count; i++)
            {
                if (i > 0) total += Vector3.Distance(worldPoints[i - 1], worldPoints[i]);
                fuse.points.Add(worldPoints[i]);
                fuse.along.Add(total);
            }
            fuse.Length = total;
            int count = Mathf.Max(1, Mathf.CeilToInt(total / PieceLength));
            var random = new System.Random(name.GetHashCode());
            for (int k = 0; k < count; k++)
            {
                float a = total * k / count, b = total * (k + 1) / count;
                var from = fuse.PointAt(a);
                var to = fuse.PointAt(b);
                var mid = (from + to) * 0.5f;
                var dir = to - from;
                float wobble = (float)(random.NextDouble() - 0.5) * 14f;   // 繩子不要直得像尺畫的
                var piece = PetRoom.Part(root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.07f, 0.045f, dir.magnitude + 0.02f), rope);
                piece.transform.position = mid;
                piece.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 1e-6f ? dir : Vector3.forward) * Quaternion.Euler(0f, wobble, 0f);
                piece.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fuse.pieces.Add((piece.GetComponent<Renderer>(), b));
            }
            return fuse;
        }

        public Vector3 PointAt(float distance)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            for (int i = 1; i < points.Count; i++)
                if (distance <= along[i] || i == points.Count - 1)
                {
                    float span = along[i] - along[i - 1];
                    return Vector3.Lerp(points[i - 1], points[i], span > 1e-5f ? (distance - along[i - 1]) / span : 1f);
                }
            return points[0];
        }

        public Vector3 Start => points[0];
        public Vector3 End => points[points.Count - 1];

        public void Ignite() { if (Burnt < 0f) Burnt = 0f; }

        /// <summary>往前燒；回傳這一幀是不是剛好燒完。</summary>
        public bool Step(float speed, float dt)
        {
            if (!Burning) return false;
            Burnt = Mathf.Min(Length, Burnt + speed * dt);
            foreach (var (renderer, at) in pieces)
                if (at <= Burnt + 0.05f && renderer.sharedMaterial != charred) renderer.sharedMaterial = charred;
            return BurntOut;
        }

        /// <summary>油線熄了還浸著油，可以再點一次。</summary>
        public void Restore()
        {
            Burnt = -1f;
            foreach (var (renderer, _) in pieces) renderer.sharedMaterial = rope;
        }
    }
}
