using System.Collections.Generic;
using UnityEngine;

namespace PetProto
{
    public static partial class PetRuins
    {
        // 把 Blender 的外觀放進原本的分片網格，讓同一面牆與架子上的器皿一起避鏡。
        static void Artwork(string name, Vector3 center, Vector3 size, float yaw,
            List<Vector3> vertices, List<Color> colors, List<int> triangles)
        {
            var asset = Resources.Load<GameObject>("Cozy/Workshop");
            var part = asset.transform.Find(name);
            var mesh = part.GetComponent<MeshFilter>().sharedMesh;
            var points = mesh.vertices;
            var paint = mesh.colors;
            var frame = asset.transform.worldToLocalMatrix * part.localToWorldMatrix;
            var bounds = new Bounds(frame.MultiplyPoint3x4(points[0]), Vector3.zero);
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = frame.MultiplyPoint3x4(points[i]);
                bounds.Encapsulate(points[i]);
            }
            var scale = new Vector3(size.x / bounds.size.x, size.y / bounds.size.y, size.z / bounds.size.z);
            var rotation = Quaternion.Euler(0, yaw, 0);
            int offset = vertices.Count;
            for (int i = 0; i < points.Length; i++)
            {
                vertices.Add(center + rotation * Vector3.Scale(points[i] - bounds.center, scale));
                colors.Add(paint[i]);
            }
            foreach (int i in mesh.triangles) triangles.Add(offset + i);
        }

        static void DressWorkshopInterior(Transform dress, Material mat)
        {
            var v = new List<Vector3>(); var c = new List<Color>(); var tr = new List<int>();
            // 拱頂獨立避鏡，留出進窯及爬煙道時的視線。
            Artwork("Vault", new Vector3(1.74f, 1.84f, 3.06f), new Vector3(3.12f, 2.25f, 3.04f), 180, v, c, tr);
            // 補齊兩側殘磚與拱頂的落差，留出窯口與最上方的拱心石。
            for (int row = 0; row < 3; row++)
                for (int i = 0; i < 10; i++)
                {
                    float x = .61f + i * .25f;
                    if (Mathf.Abs(x - 1.4f) < .51f) continue;
                    var brick = new Color(.67f,.31f,.20f) * (1 + .06f * ((i + row) % 3));
                    PetGlade.AddBox(v,c,tr,new Vector3(x,.5f + .1f * row,1.634f),
                        new Vector3(.247f,.098f,.304f),Quaternion.identity,brick);
                }
            PetGlade.MeshObject(dress, "KilnMantle", v, c, tr, mat);
            v.Clear(); c.Clear(); tr.Clear();
            var oak = new Color(.49f,.26f,.19f);
            var bronze = new Color(.85f,.52f,.27f);
            void Post(float x, float z)
            {
                var foot = new Vector3(x,0,z);
                PetGlade.AddBox(v,c,tr,foot + Vector3.up * 1.47f,new Vector3(.16f,2.94f,.16f),Quaternion.identity,oak);
                foreach (float y in new[]{.22f,2.32f,2.43f})
                    PetGlade.AddBox(v,c,tr,foot + Vector3.up * y,new Vector3(.18f,.044f,.18f),Quaternion.identity,bronze);
            }
            foreach (float x in new[]{-5.97f,-4.02f,-1.46f,3.73f}) Post(x,-4.97f);
            foreach (float x in new[]{-5.97f,-3.65f,-1.24f,3.62f}) Post(x,4.55f);
            foreach (float z in new[]{-4.38f,-3.01f,-.54f,1.72f,3.94f}) { Post(-6.26f,z); Post(4.26f,z); }
            Artwork("SunCloth", new Vector3(-4.92f,1.87f,-4.86f), new Vector3(.86f,1.48f,.076f),0,v,c,tr);
            Artwork("SunCloth", new Vector3(4.16f,1.84f,2.7f), new Vector3(.72f,1.31f,.076f),90,v,c,tr);
            Artwork("SunCloth", new Vector3(-6.17f,1.74f,-3.68f), new Vector3(.61f,1.55f,.076f),90,v,c,tr);
            NoShadow(PetGlade.MeshObject(dress,"WallsUpper",v,c,tr,mat));
        }
    }
}
