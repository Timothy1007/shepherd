using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace PetProto.Study {
public sealed class SewingStudio:MonoBehaviour {
    readonly Mesh[] meshes=new Mesh[3];
    readonly Transform[] stands=new Transform[3];
    readonly string[] labels={"A   /   Original","B   /   Blender","C   /   Sculta"};
    readonly int[] counts=new int[3];
    Camera cam;
    Material mat;
    int focus=3,mode;
    float yaw=24,pitch=17,zoom=1;
    Vector2 pan;
    bool hidden;
    public void Build(){
        if(cam)return;
        cam=new GameObject("Studio").AddComponent<Camera>();
        cam.transform.SetParent(transform,false);
        cam.transform.position=new Vector3(0,0,-2);
        cam.orthographic=true;cam.nearClipPlane=.1f;cam.farClipPlane=5;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.12f,.16f,.19f);
        mat=new Material(Resources.Load<Shader>("SewingStudio"));
        var palette=new[]{new Color(.4f,.139f,.043f,.05f),new Color(.025f,.038f,.044f,.46f),new Color(.94f,.49f,.105f,.84f),new Color(.46f,.52f,.56f,.72f),new Color(.61f,.017f,.04f,0)};
        for(int j=0;j<3;j++){
            var bytes=Resources.Load<TextAsset>("Machine"+"ABC"[j]).bytes;
            int size=bytes.Length/25;counts[j]=size/3;
            var vertices=new Vector3[size];var normals=new Vector3[size];var colors=new Color[size];
            var bary=new List<Vector3>(size);var tris=new int[size];
            using(var reader=new BinaryReader(new MemoryStream(bytes))){
                for(int i=0;i<size;i++){
                    vertices[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                    colors[i]=palette[reader.ReadByte()];
                    bary.Add(i%3==0?Vector3.right:i%3==1?Vector3.up:Vector3.forward);
                    tris[i]=i;
                }
            }
            var mesh=meshes[j]=new Mesh{name=labels[j],indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=vertices;mesh.normals=normals;mesh.colors=colors;mesh.SetUVs(0,bary);mesh.triangles=tris;
            stands[j]=new GameObject(labels[j]).transform;stands[j].SetParent(transform,false);
            var model=new GameObject("Machine",typeof(MeshFilter),typeof(MeshRenderer));
            model.transform.SetParent(stands[j],false);model.transform.localPosition=Vector3.down*.153f;
            model.GetComponent<MeshFilter>().sharedMesh=mesh;model.GetComponent<MeshRenderer>().sharedMaterial=mat;
        }
        Show(3,0);
    }
    public void Show(int which,int view){
        focus=which;mode=view;mat.SetFloat("_Mode",mode);
        cam.orthographicSize=Mathf.Max(.243f,(focus==3?.864f:.31f)/cam.aspect)/zoom;
        cam.transform.position=new Vector3(pan.x,pan.y,-2);
        for(int i=0;i<3;i++){
            stands[i].gameObject.SetActive(focus==3||focus==i);
            stands[i].localPosition=Vector3.right*(focus==3?(i-1)*.56f:0);
            stands[i].localRotation=Quaternion.Euler(-pitch,yaw,0);
        }
    }
    void Start(){Build();}
    void Update(){
        for(int j=0;j<4;j++)if(Input.GetKeyDown(KeyCode.Alpha1+j)){focus=j;pan=Vector2.zero;zoom=1;}
        if(Input.GetKeyDown(KeyCode.H))hidden=!hidden;
        if(Input.GetKeyDown(KeyCode.M))mode=(mode+1)%3;
        if(Input.GetKeyDown(KeyCode.R)){yaw=24;pitch=17;pan=Vector2.zero;zoom=1;}
        var move=new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"));
        if(Input.GetMouseButton(0)){yaw-=move.x*4;pitch=Mathf.Clamp(pitch+move.y*4,-89,89);}
        if(Input.GetMouseButton(1))pan-=move*.04f/zoom;
        zoom=Mathf.Clamp(zoom*Mathf.Pow(1.14f,Input.mouseScrollDelta.y),.55f,6);
        Show(focus,mode);
    }
    void OnGUI(){
        if(hidden||!cam)return;
        int selected=GUI.Toolbar(new Rect(10,10,Mathf.Min(460,Screen.width-20),25),focus,new[]{"1   Original","2   Blender","3   Sculta","4   Compare"});
        if(selected!=focus){focus=selected;zoom=1;pan=Vector2.zero;}
        mode=GUI.Toolbar(new Rect(10,38,285,24),mode,new[]{"Material","Clay","Wire"});
        for(int j=0;j<3;j++)if(focus==3||focus==j){
            float x=cam.WorldToScreenPoint(stands[j].position).x;
            GUI.Box(new Rect(x-94,Screen.height-57,188,25),labels[j]+"    "+counts[j].ToString("N0")+" tris");
        }
        GUI.Label(new Rect(12,Screen.height-26,720,24),"Drag  Orbit    Right drag  Pan    Wheel  Zoom    M  Surface    R  Reset    H  Hide");
    }
    void OnDestroy(){foreach(var m in meshes)if(m)Destroy(m);if(mat)Destroy(mat);}
}
}
