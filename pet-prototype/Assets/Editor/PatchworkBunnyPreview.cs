using UnityEditor;
using UnityEngine;

public sealed class PatchworkBunnyPreview : EditorWindow
{
    PreviewRenderUtility preview;
    Material fabric;
    Bounds bounds;
    float yaw = 16f;

    [MenuItem("PetProto/拼布兔預覽")]
    static void Open() => GetWindow<PatchworkBunnyPreview>("拼布兔");

    void OnDisable()
    {
        preview?.Cleanup();
        preview = null;
        if (fabric) DestroyImmediate(fabric);
    }

    void OnGUI()
    {
        if (preview == null)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Cozy/PatchworkBunny.fbx");
            var shader = Shader.Find("PetProto/CozyToon");
            if (!model || !shader)
            {
                EditorGUILayout.HelpBox("請確認拼布兔模型和 CozyToon 已匯入。", MessageType.Warning);
                return;
            }
            preview = new PreviewRenderUtility();
            var bunny = preview.InstantiatePrefabInScene(model);
            fabric = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            fabric.SetFloat("_VoidImmune", 1);
            var meshes = bunny.GetComponentsInChildren<MeshRenderer>();
            bounds = meshes[0].bounds;
            foreach (var mesh in meshes)
            {
                mesh.sharedMaterial = fabric;
                bounds.Encapsulate(mesh.bounds);
            }
            // Use the satchel to identify the front after FBX axis conversion.
            foreach (var mesh in meshes)
                if (mesh.name == "Bag" && mesh.bounds.center.z > bounds.center.z) yaw += 180;
        }

        GUILayout.Label("按住滑鼠左右拖曳旋轉");
        var area = GUILayoutUtility.GetRect(1, 10000, 1, 10000);
        var e = Event.current;
        if (e.type == EventType.MouseDrag && area.Contains(e.mousePosition))
        {
            yaw += e.delta.x;
            e.Use();
            Repaint();
        }
        if (e.type != EventType.Repaint || area.height < 1 || area.width < 1) return;
        preview.BeginPreview(area, GUIStyle.none);
        var cam = preview.camera;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.89f, .86f, .93f);
        cam.orthographic = true;
        cam.orthographicSize = 1.16f * Mathf.Max(bounds.extents.y, bounds.extents.x * area.height / area.width);
        var rotation = Quaternion.Euler(9, yaw, 0);
        cam.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * bounds.size.y * 2, rotation);
        preview.lights[0].transform.rotation = rotation * Quaternion.Euler(35, -30, 0);
        preview.lights[0].intensity = 1;
        preview.Render(true);
        GUI.DrawTexture(area, preview.EndPreview());
    }
}
