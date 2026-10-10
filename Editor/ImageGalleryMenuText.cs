/*
 * ImageGallery — Add the Tips submenu and translate menu titles at build time.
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
        // Raises long text so it reads above the radial menu's centre, like the authored Settings label.
        internal const string TipPrefix = "<b><size=23><line-height=100%><voffset=24.5em>";
        internal static readonly string[] Tips =
        {
            "Stay still for 1 second after a world drop, otherwise other players will see it in a different position.",
            "People who load your avatar late will not see the ImageGallery in the same position.",
        };
        // Authored items with an empty label fall back to their GameObject name, which can't be translated.
        private static readonly Dictionary<string, string> DefaultLabels = new Dictionary<string, string>
        {
            { "MainViewerWorldFix", "World Drop" }, { "GridViewWorldFix", "Grid World Drop" }, { "HandConstraint", "Hand Constraint" },
            { "HideViewer", "Hide Images" }, { "Resize", "Resize" }, { "GridView", "Grid View" },
        };

        internal static void AddTips(GameObject root)
        {
            var tips = new GameObject("Tips");
            tips.transform.SetParent(RequireTemplateMenu(root, "Setting").transform, false);
            var menu = tips.AddComponent<ModularAvatarMenuItem>();
            menu.label = "Tips"; menu.MenuSource = SubmenuSource.Children;
            SetControl(menu, PortableControlType.SubMenu);
            for (int i = 0; i < Tips.Length; i++)
            {
                var tip = new GameObject("Tip " + (i + 1));
                tip.transform.SetParent(tips.transform, false);
                var item = tip.AddComponent<ModularAvatarMenuItem>();
                item.label = TipPrefix + Tips[i]; item.MenuSource = SubmenuSource.Children;
                // A button without a parameter only shows its text.
                SetControl(item, PortableControlType.Button, "");
            }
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
