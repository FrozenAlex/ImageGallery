#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using nadena.dev.modular_avatar.core;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        internal const string MenuIconsFolder = "Assets/jwwwun/Photosystemgenerator/MenuIcons";

        internal static void ApplyMenuIcons(GameObject root)
        {
            foreach (var item in root.GetComponentsInChildren<ModularAvatarMenuItem>(true))
            {
                string iconName = item.gameObject == root ? "photosystem" :
                    item.name == "MI_Setting" ? "settings" :
                    item.name == "MI_GridView" ? "grid" :
                    item.name == "MI_HideViewer" ? "hide" :
                    item.name == "MI_Shrink" ? "shrink" :
                    item.name == "MainViewerWorldFix" ? "drop-main" :
                    item.name == "GridViewWorldFix" ? "drop-grid" : null;
                if (iconName == null || item.Control.icon != null) continue;
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuIconsFolder + "/" + iconName + ".png");
                if (icon == null) continue;
                item.Control.icon = icon;
                EditorUtility.SetDirty(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }

        }
    }
}
#endif
