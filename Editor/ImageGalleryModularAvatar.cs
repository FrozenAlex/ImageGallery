/*
 * ImageGallery — Generate isolated parameters and numbered image menus.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Avatars.Components;

namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        private static void BuildMAIntegration(
            GameObject root, AnimatorController ctrl,
            List<PhotoEntry> entries, string generatedRoot,
            List<Texture2D> atlases, string instanceName,
            string pIndex, string pHidden, string pGrid, bool addGrid, ImageGalleryBuildOptions options)
        {
            string projectRoot = Path.GetFullPath(Application.dataPath + "/..");
            string iconsFolder = generatedRoot + "/Icons";

            // Private parameters are remapped independently for each installed gallery.
            var prms = root.AddComponent<ModularAvatarParameters>();
            prms.parameters = new List<ParameterConfig>
            {
                new ParameterConfig { nameOrPrefix = pIndex, internalParameter = true, syncType = ParameterSyncType.Int,
                    saved = false, defaultValue = 0, hasExplicitDefaultValue = true },
                new ParameterConfig { nameOrPrefix = pHidden, internalParameter = true, syncType = ParameterSyncType.Bool,
                    localOnly = false, saved = false, defaultValue = 0, hasExplicitDefaultValue = true },
            };
            if (addGrid)
                prms.parameters.Add(new ParameterConfig { nameOrPrefix = pGrid, internalParameter = true,
                    syncType = ParameterSyncType.Bool, saved = false,
                    defaultValue = 0, hasExplicitDefaultValue = true, localOnly = false });
            if (!options.NoHandConstraint)
            {
                prms.parameters.Add(new ParameterConfig { nameOrPrefix = ImageGalleryAnimator.Hand, internalParameter = true,
                    syncType = ParameterSyncType.Bool, saved = false, defaultValue = 0, hasExplicitDefaultValue = true });
                BindTemplateMenuParameter(root, "Setting/HandConstraint", ImageGalleryAnimator.Hand);
                RequireTemplateMenu(root, "Setting/HandConstraint").label = "Hand Constraint";
            }
            if (options.AddSideContacts)
            {
                foreach (string parameter in new[] { ImageGalleryAnimator.Next, ImageGalleryAnimator.Prev })
                    prms.parameters.Add(new ParameterConfig { nameOrPrefix = parameter, internalParameter = true,
                        syncType = ParameterSyncType.Bool, localOnly = true, saved = false });
                // Only the owner evaluates the contacts, so the switch stays local; it is saved so the choice persists.
                prms.parameters.Add(new ParameterConfig { nameOrPrefix = ImageGalleryAnimator.Contacts, internalParameter = true,
                    syncType = ParameterSyncType.Bool, localOnly = true, saved = true, defaultValue = 0, hasExplicitDefaultValue = true });
                if (root.transform.Find(ContactsMenuPath) != null)
                {
                    BindTemplateMenuParameter(root, ContactsMenuPath, ImageGalleryAnimator.Contacts);
                    var contacts = RequireTemplateMenu(root, ContactsMenuPath);
                    contacts.label = "Disable Next/Previous Contacts";
                    contacts.isSynced = false; contacts.isSaved = true; contacts.isDefault = false;
                }
            }
            var imageLabels = ImageGalleryLabels.Create(entries.Select(e => e.sourceName).ToArray(), options.ImageLabels);
            // NOTE: root MenuItem submenu comes from the prefab itself - not added here.

            // --- installer + animator merge ---
            // The MA Menu Installer is authored in the prefab and retains its settings.
            var merge = root.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = ctrl;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Relative;
            merge.matchAvatarWriteDefaults = true;

            // Settings and world-fix behavior belong to the template. Only bind the
            // generated parameters; preserve labels, icons, toggles and references.
            RequireTemplateMenu(root, "Setting");
            var hide = RequireTemplateMenu(root, "Setting/HideViewer");
            hide.label = "Hide Images";
            SetControl(hide, PortableControlType.Toggle, pHidden, 1, hide.Control.icon);
            if (addGrid)
                BindTemplateMenuParameter(root, "Setting/GridView", pGrid);
            else
            {
                foreach (string path in new[] { "Setting/GridView", "Setting/GridViewWorldFix" })
                {
                    var item = root.transform.Find(path);
                    if (item != null) UnityEngine.Object.DestroyImmediate(item.gameObject);
                }
            }
            // A remembered world drop would come back at a stale world position after reloading, so drops always start off.
            foreach (string path in new[] { "Setting/MainViewerWorldFix", "Setting/GridViewWorldFix" })
            {
                var drop = root.transform.Find(path)?.GetComponent<ModularAvatarMenuItem>();
                if (drop == null) continue;
                drop.isSaved = false; drop.isDefault = false;
                EditorUtility.SetDirty(drop);
            }
            // --- helper: full-atlas thumbnail for page icons ---
            Texture2D GetAtlasIcon(int atlasIndex)
            {
                if (atlasIndex < 0 || atlasIndex >= atlases.Count) return null;
                string iconAssetPath = $"{iconsFolder}/{instanceName}_atlas_icon_{atlasIndex:000}.png";
                string absIconPath = Path.Combine(projectRoot, iconAssetPath);
                try
                {
                    return File.Exists(absIconPath)
                        ? AssetDatabase.LoadAssetAtPath<Texture2D>(iconAssetPath)
                        : ExtractIcon(atlases[atlasIndex], Vector2.zero, Vector2.one, iconAssetPath);
                }
                catch
                {
                    return null; // icon is cosmetic - never fail the build over it
                }
            }

            // --- photo items, paged, page submenu iconed with its atlas ---
            int pageCount = Mathf.CeilToInt(entries.Count / (float)ItemsPerPage);
            for (int page = 0; page < pageCount; page++)
            {
                var slice = entries.Skip(page * ItemsPerPage).Take(ItemsPerPage).ToList();

                Transform parent = root.transform;
                if (entries.Count > 7)
                {
                    var pageGO = new GameObject($"{instanceName}_P{page + 1}");
                    pageGO.transform.SetParent(root.transform, false);
                    var pageItem = pageGO.AddComponent<ModularAvatarMenuItem>();
                    pageItem.label = $"{page * ItemsPerPage + 1}–{page * ItemsPerPage + slice.Count}";
                    pageItem.MenuSource = SubmenuSource.Children;
                    SetControl(pageItem, PortableControlType.SubMenu, null, 1f,
                        GetAtlasIcon(slice[0].atlasIndex));
                    parent = pageGO.transform;
                }

                foreach (var e in slice)
                {
                    string iconAssetPath = $"{iconsFolder}/{instanceName}_icon_{e.photoIndex:000}.png";
                    string absIconPath = Path.Combine(projectRoot, iconAssetPath);
                    Texture2D icon = File.Exists(absIconPath)
                        ? AssetDatabase.LoadAssetAtPath<Texture2D>(iconAssetPath)
                        : ExtractIcon(atlases[e.atlasIndex], e.uvOffset, e.uvScale, iconAssetPath);

                    var go = new GameObject($"MI_Photo_{e.photoIndex:000}");
                    go.transform.SetParent(parent, false);
                    var item = go.AddComponent<ModularAvatarMenuItem>();
                    item.label = imageLabels[e.photoIndex];
                    item.MenuSource = SubmenuSource.Children;
                    SetControl(item, PortableControlType.Toggle, pIndex, e.photoIndex + 1, icon);
                }
            }
        }
    }
}
#endif
