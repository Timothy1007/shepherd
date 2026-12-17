using UnityEngine;

namespace PetProto
{
    // A continuous ribbon through the river, fall and upper stream. Only water changes colour.
    sealed class RiverFlow
    {
        const int Columns = 24, RiverRows = 310, FallRows = 30, Rows = RiverRows + FallRows + 56;
        const float Lip = 1.65f;
        readonly Mesh mesh;
        readonly Vector3[] vertices = new Vector3[Rows * Columns];
        readonly Color[] colours = new Color[Rows * Columns];
        float phase, pendingTime;

        public RiverFlow(Transform parent)
        {
            var sheet = new GameObject("\u9006\u6d41\u6cb3\u8207\u7011\u5e03");
            sheet.transform.SetParent(parent, false);
            mesh = new Mesh { name = "逆流河水面" };
            sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
            mesh.MarkDynamic();
            var renderer = sheet.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = PetCozy.NewMaterial("RiverGreybox");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var triangles = new int[(Rows-1)*(Columns-1)*6];
            int index = 0;
            for (int row = 0; row < Rows; row++)
            {
                bool above = row >= RiverRows + FallRows;
                float fall = Mathf.Clamp01((row - RiverRows) / (float)FallRows);
                float x = Mathf.Lerp(PetRiver.Downstream, PetRiver.Length - .86f, row / (float)RiverRows);
                x += .68f * Mathf.Pow(fall, 5) + Mathf.Max(0, row - RiverRows - FallRows) * .35f;
                float height = Mathf.Lerp(PetRiver.Water, PetRiver.Crest, fall);
                float width = row > RiverRows ? Lip : PetRiver.Width(x) + .25f;
                for (int column = 0; column < Columns; column++)
                {
                    int n = row * Columns + column;
                    float across = 2f * column / (Columns - 1) - 1;
                    // Join the fall to the centre of the pool without folding the side strips over it.
                    float side = across * width;
                    if (row == RiverRows) side = across * Lip;
                    if (row > RiverRows && !above) side *= 1 + .04f * Mathf.Sin(row*.55f);
                    vertices[n] = PetRiver.W(x, height, side);
                    if (column == 0 || row == 0) continue;
                    triangles[index++] = n-Columns-1; triangles[index++] = n-Columns; triangles[index++] = n;
                    triangles[index++] = n-Columns-1; triangles[index++] = n; triangles[index++] = n-1;
                }
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            Draw(0, -1, Vector3.zero, 0);
        }

        public void Draw(float dt, float seconds, Vector3 feet, float lightRadius)
        {
            pendingTime += dt;
            if (dt > 0 && pendingTime < 1f/30f) return;
            dt = pendingTime;
            pendingTime = 0;
            float restored = Mathf.SmoothStep(0, 1, seconds / 1.8f);
            phase += dt * (1 - 2 * restored) * 3.1f;
            for (int row = 0; row < Rows; row++)
            {
                float front = Mathf.Clamp01((seconds - Mathf.Max(0, RiverRows-row)*.014f) * 1.5f);
                bool falling = row >= RiverRows && row <= RiverRows + FallRows;
                for (int col = 0; col < Columns; col++)
                {
                    int n = row * Columns + col;
                    float stripe = Mathf.Repeat(row*.115f + Mathf.Sin(col*.8f + row*.055f)*.35f - phase, 3);
                    float foam = Mathf.Clamp01(1 - Mathf.Abs(stripe-1.5f)*4) * (.5f + .5f*Mathf.Cos(col*.75f + row*.08f));
                    if (falling) foam = Mathf.Max(foam, .35f + .24f*Mathf.Sin(col*2f + phase));
                    float light = Mathf.Clamp01((lightRadius - (vertices[n]-feet).magnitude)*1.7f);
                    var baseColour = Color.Lerp(new Color(.43f,.45f,.47f), new Color(.06f,.65f,.74f), Mathf.Max(front,light));
                    colours[n] = Color.Lerp(baseColour, Color.white, foam*.88f);
                }
            }
            mesh.colors = colours;
        }
    }
}
