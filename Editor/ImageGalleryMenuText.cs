/*
 * ImageGallery — Trim the Syncing Tips submenu and translate menu titles at build time.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using nadena.dev.modular_avatar.core;

namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        // Authored in the template; its rich-text labels are translated with the other Settings titles.
        internal const string TipsMenuPath = "Setting/Syncing Tips";
        // Authored items with an empty label fall back to their GameObject name, which can't be translated.
        private static readonly Dictionary<string, string> DefaultLabels = new Dictionary<string, string>
        {
            { "MainViewerWorldFix", "World Drop" }, { "GridViewWorldFix", "Grid World Drop" }, { "HandConstraint", "Hand Constraint" },
            { "HideViewer", "Hide Images" }, { "Resize", "Resize" }, { "GridView", "Grid View" },
        };

        internal static void RemoveTips(GameObject root)
        {
            var tips = root.transform.Find(TipsMenuPath);
            if (tips != null) UnityEngine.Object.DestroyImmediate(tips.gameObject);
        }

        // Uses the editor language at build time. Image labels and the user's menu name are never translated.
        internal static void TranslateMenuLabels(GameObject root)
        {
            var setting = root.transform.Find("Setting");
            if (setting == null) return;
            foreach (var item in setting.GetComponentsInChildren<ModularAvatarMenuItem>(true))
            {
                string label = item.label ?? "";
                if (label.Length == 0 && DefaultLabels.TryGetValue(item.name, out var fallback)) label = fallback;
                int split = label.LastIndexOf('>') + 1;
                string result = label.Substring(0, split) + ImageGalleryLocalization.T(label.Substring(split));
                if (result == item.label) continue;
                item.label = result;
                EditorUtility.SetDirty(item);
            }
        }
    }
}
#endif
