// PSG_ModularAvatar.cs
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Avatars.Components;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        private static void BuildMAIntegration(
            GameObject root, AnimatorController ctrl,
            List<PhotoEntry> entries, string generatedRoot,
            List<Texture2D> atlases, string instanceName,
            string pIndex, string pGrid, string pHide, bool addGrid)
        {
            string projectRoot = Path.GetFullPath(Application.dataPath + "/..");
            string iconsFolder = generatedRoot + "/Icons";

            // --- parameters (Size removed) ---
            var prms = root.AddComponent<ModularAvatarParameters>();
            prms.parameters = new List<ParameterConfig>
            {
                new ParameterConfig { nameOrPrefix = pIndex, syncType = ParameterSyncType.Int,
                    saved = false, defaultValue = 0, hasExplicitDefaultValue = true },
            };
            if (addGrid)
                prms.parameters.Add(new ParameterConfig { nameOrPrefix = pGrid,
                    syncType = ParameterSyncType.Bool, saved = false,
                    defaultValue = 0, hasExplicitDefaultValue = true, localOnly = false });
            prms.parameters.Add(new ParameterConfig { nameOrPrefix = pHide,
                syncType = ParameterSyncType.Bool, saved = false,
                defaultValue = 0, hasExplicitDefaultValue = true, localOnly = false });

            // NOTE: root MenuItem submenu comes from the prefab itself - not added here.

            // --- head attachment ---
            var proxy = root.AddComponent<ModularAvatarBoneProxy>();
            proxy.boneReference = HumanBodyBones.Chest;
            proxy.attachmentMode = BoneProxyAttachmentMode.AsChildKeepWorldPose;
            EditorUtility.SetDirty(proxy);

            // --- installer + animator merge ---
            root.AddComponent<ModularAvatarMenuInstaller>();
            var merge = root.AddComponent<ModularAvatarMergeAnimator>();
            merge.animator = ctrl;
            merge.layerType = VRCAvatarDescriptor.AnimLayerType.FX;
            merge.pathMode = MergeAnimatorPathMode.Relative;
            merge.matchAvatarWriteDefaults = true;

            // --- Setting submenu (holds Grid View + Hide Viewer) ---
            var settingsGO = new GameObject("MI_Setting");
            settingsGO.transform.SetParent(root.transform, false);
            var settingsItem = settingsGO.AddComponent<ModularAvatarMenuItem>();
            settingsItem.label = "Setting";
            settingsItem.MenuSource = SubmenuSource.Children;
            SetControl(settingsItem, PortableControlType.SubMenu);

            // --- Grid toggle (inside Setting) ---
            if (addGrid)
            {
                var gridMenuGO = new GameObject("MI_GridView");
                gridMenuGO.transform.SetParent(settingsGO.transform, false);
                var gridItem = gridMenuGO.AddComponent<ModularAvatarMenuItem>();
                gridItem.label = "Grid View";
                gridItem.MenuSource = SubmenuSource.Children;
                SetControl(gridItem, PortableControlType.Toggle, pGrid, 1f);
            }

            // --- Hide Viewer toggle (inside Setting) ---
            var hideGO = new GameObject("MI_HideViewer");
            hideGO.transform.SetParent(settingsGO.transform, false);
            var hideItem = hideGO.AddComponent<ModularAvatarMenuItem>();
            hideItem.label = "Hide Viewer";
            hideItem.MenuSource = SubmenuSource.Children;
            SetControl(hideItem, PortableControlType.Toggle, pHide, 1f);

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
                if (pageCount > 1)
                {
                    var pageGO = new GameObject($"{instanceName}_P{page + 1}");
                    pageGO.transform.SetParent(root.transform, false);
                    var pageItem = pageGO.AddComponent<ModularAvatarMenuItem>();
                    pageItem.label = $"Page {page + 1}";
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
                    item.label = $"{e.photoIndex + 1}";
                    item.MenuSource = SubmenuSource.Children;
                    SetControl(item, PortableControlType.Toggle, pIndex, e.photoIndex, icon);
                }
            }
        }
    }
}
#endif
