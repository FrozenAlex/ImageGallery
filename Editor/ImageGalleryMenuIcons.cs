/*
 * ImageGallery — Assign ImageGallery menu artwork.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using nadena.dev.modular_avatar.core;

namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        internal static string MenuIconsFolder => ImageGalleryAssets.IconsFolder;

        internal static void ApplyMenuIcons(GameObject root)
        {
            foreach (var item in root.GetComponentsInChildren<ModularAvatarMenuItem>(true))
            {
                string iconName = item.gameObject == root ? "imagegallery" :
                    item.name == "Setting" ? "settings" :
                    item.name == "GridView" ? "grid" :
                    item.name == "HideViewer" ? "hide" :
                    item.name == "Resize" ? "resize" :
                    item.name == "HandConstraint" ? "constraint-hand" :
                    item.name == "MainViewerWorldFix" ? "drop-main" :
                    item.name == "GridViewWorldFix" ? "drop-grid" : null;
                if (iconName == null) continue;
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
