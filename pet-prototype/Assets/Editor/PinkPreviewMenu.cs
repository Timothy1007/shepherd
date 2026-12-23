using UnityEditor;
using UnityEngine;

namespace PetProto.EditorTools
{
    public static class PinkPreviewMenu
    {
        const string Menu = "PetProto/工坊切換粉寶造型";

        [MenuItem(Menu, true)]
        static bool CanSwitch() => Application.isPlaying && Object.FindObjectOfType<PinkWorkshop>() != null;

        [MenuItem(Menu)]
        static void Switch() => Object.FindObjectOfType<PinkWorkshop>()?.SwapModel();
    }
}
