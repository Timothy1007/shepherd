using UnityEngine;

namespace PetProto
{
    // A continuous ribbon through the river, fall and upper stream. Only water changes colour.
    sealed class RiverFlow : MonoBehaviour
    {
        const int Columns = 24, RiverRows = 338, FallRows = 30, Rows = RiverRows + FallRows + 56;
        const float Lip = 1.65f, RowDelay=.014f;
        Mesh mesh;
        readonly Vector3[] vertices = new Vector3[Rows * Columns];
        readonly Color[] colours = new Color[Rows * Columns];
        float phase, pendingTime;
        Material shallows, upstream;
        Texture2D contact;

        void OnDestroy()
        {
            void Release(Object asset)
            {
                if(!asset) return;
                if(Application.isPlaying) Object.Destroy(asset);
                else Object.DestroyImmediate(asset);
            }
            Release(upstream);
            Release(shallows);
            Release(contact);
            Release(mesh);
        }

        public void Build(Transform parent)
        {
            var sheet = new GameObject("\u9006\u6d41\u6cb3\u8207\u7011\u5e03");
            sheet.transform.SetParent(parent, false);
            mesh = new Mesh { name = "逆流河水面" };
            sheet.AddComponent<MeshFilter>().sharedMesh = mesh;
            mesh.MarkDynamic();
            var renderer = sheet.AddComponent<MeshRenderer>();
            upstream=PetCozy.NewMaterial("RiverGreybox");
            renderer.sharedMaterial=upstream;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var triangles = new int[(Rows-1)*(Columns-1)*6];
            int index = 0;
            for (int row = 0; row < Rows; row++)
            {
                bool above = row >= RiverRows + FallRows;
                float fall = Mathf.Clamp01((row - RiverRows) / (float)FallRows);
                float x = Mathf.Lerp(PetRiver.ScenicEnd, PetRiver.Length - .86f, row / (float)RiverRows);
                x += .68f * Mathf.Pow(fall, 5) + Mathf.Max(0, row - RiverRows - FallRows) * .35f;
                float height = Mathf.Lerp(PetRiver.Water, PetRiver.Crest, fall);
                float width = row > RiverRows ? Lip : PetRiver.Width(x) + .25f;
                float centre = above ? .26f*Mathf.Sin((x-PetRiver.Length)*.52f) : PetRiver.Bend(x);
                if(above) width+=.13f*Mathf.Sin(x*1.43f);
                for (int column = 0; column < Columns; column++)
                {
                    int n = row * Columns + column;
                    float across = 2f * column / (Columns - 1) - 1;
                    // Join the fall to the centre of the pool without folding the side strips over it.
                    float side = centre + across * width;
                    if (row == RiverRows) side = across * Lip;
                    if (row > RiverRows && !above) side *= 1 + .25f*(1-fall) + .055f*Mathf.Sin(row*.3f);
                    if (row > RiverRows && !above)
                        x = PetRiver.Length-.86f+.68f*Mathf.Pow(fall,5)
                            - Mathf.Sin(fall*Mathf.PI)*(.24f+.13f*Mathf.Sin(column*.8f));
                    float level=height;
                    if (row>=RiverRows && row<=RiverRows+FallRows)
                    {
                        float bend=Mathf.Sin(fall*Mathf.PI);
                        x-=bend*(.28f+.16f*Mathf.Cos(column*.52f));
                        side+=bend*.15f*Mathf.Sin(fall*4.2f+column*.16f);
                        level+=.08f*bend*Mathf.Cos(column*1.6f);
                    }
                    vertices[n] = PetRiver.W(x, level, side);
                    if (column == 0 || row == 0) continue;
                    triangles[index++] = n-Columns-1; triangles[index++] = n-Columns; triangles[index++] = n;
                    triangles[index++] = n-Columns-1; triangles[index++] = n; triangles[index++] = n-1;
                }
            }
            mesh.vertices = vertices;
            var shader=Resources.Load<Shader>("Cozy/FordWater");
            var field=Resources.Load<TextAsset>("Cozy/FordContact");
            if(PetGame.PaintedPreview && shader && field && PetCozy.Load("OchreFord"))
            {
                // Coordinates and resolution match tools/blender/ochre_ford/build.py.
                contact=new Texture2D(1536,512,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
                contact.LoadRawTextureData(field.bytes);
                contact.Apply(false,true);
                shallows=new Material(shader);
                shallows.SetTexture("_Contact",contact);
                var coordinates=new Vector2[vertices.Length];
                for(int n=0;n<vertices.Length;n++)
                {
                    var p=PetRiver.Lc(vertices[n]);
                    coordinates[n]=new Vector2(p.x,p.z);
                }
                mesh.uv=coordinates;
                // Pass the restoration delay along the same rows as the upstream water.
                var delays=new Vector2[vertices.Length];
                for(int n=0;n<vertices.Length;n++)
                    delays[n].x=Mathf.Max(0,RiverRows-n/Columns)*RowDelay;
                mesh.uv2=delays;
                const float blendEnd=4;
                int split=Mathf.RoundToInt(Mathf.InverseLerp(PetRiver.ScenicEnd,PetRiver.Length-.86f,blendEnd)*RiverRows);
                int count=split*(Columns-1)*6;
                mesh.subMeshCount=2;
                // Keep the same lit base under the fading shoals, including the restoration wave.
                mesh.SetTriangles(triangles,0);
                mesh.SetTriangles(triangles,0,count,1);
                renderer.sharedMaterials=new[]{upstream,shallows};
            }
            else mesh.triangles = triangles;
            mesh.RecalculateNormals();
            Draw(0, -1);
        }

        public void Draw(float dt, float seconds)
        {
            pendingTime += dt;
            if (dt > 0 && pendingTime < 1f/30f) return;
            dt = pendingTime;
            pendingTime = 0;
            float restored = Mathf.SmoothStep(0, 1, seconds / 1.8f);
            phase += dt * (1 - 2 * restored) * 1.82f;
            if(shallows)
            {
                shallows.SetFloat("_Current",phase);
                shallows.SetFloat("_RestoredSeconds",seconds);
            }
            for (int row = 0; row < Rows; row++)
            {
                float front = Mathf.Clamp01((seconds - Mathf.Max(0, RiverRows-row)*RowDelay) * 1.5f);
                bool falling = row >= RiverRows && row <= RiverRows + FallRows;
                for (int col = 0; col < Columns; col++)
                {
                    int n = row * Columns + col;
                    float stripe = Mathf.Repeat(row*.115f + Mathf.Sin(col*.8f + row*.055f)*.35f - phase, 3);
                    float foam = Mathf.Clamp01(1 - Mathf.Abs(stripe-1.5f)*4) * (.5f + .5f*Mathf.Cos(col*.75f + row*.08f));
                    if (falling)
                    {
                        float strand=.4f+.2f*Mathf.Sin(col*1.62f+row*.09f)+.12f*Mathf.Cos(col*.82f);
                        foam=Mathf.Clamp01(strand+foam*.68f+.14f*Mathf.Sin(row*.52f-phase*3+col*.44f));
                    }
                    if (row>=RiverRows-5 && row<RiverRows && Mathf.Abs(col-11.5f)<5)
                        foam=Mathf.Max(foam,.6f+.3f*Mathf.Sin(phase*4+row+col));
                    var baseColour = Color.Lerp(new Color(.43f,.45f,.47f), new Color(.06f,.65f,.74f), front);
                    colours[n] = Color.Lerp(baseColour, Color.white, foam*.88f);
                }
            }
            mesh.colors = colours;
        }
    }
}
