#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;

namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        private const int ItemsPerPage = 8;
        internal const string MainViewerPath = "MainViewerRoot/MainViewerArmature/Bone1/Bone2/MainViewer/default";
        internal const string PositionPreviewHelper = "this is just an EditorOnly tag preview. it will be deleted on build";
        internal const string PositionPreviewPath = "MainViewerRoot/MainViewerArmature/Bone1/Bone2/" + PositionPreviewHelper + "/move DefaultPosition and RightHandPosition";
        internal const string GridViewPath = "GridViewRoot/GridView";
        internal const string ContactsMenuPath = "Setting/Next Previous Contacts";

        private static GameObject BuildCore(string manifestFolder, string instanceName, string generatedRoot, ImageGalleryBuildOptions options)
        {
            var manifest = ManifestData.Read(manifestFolder);
            var atlases = manifest.atlases.Select(a => AssetDatabase.LoadAssetAtPath<Texture2D>(manifestFolder + "/" + a.file)).ToList();
            var entries = new List<PhotoEntry>();
            for (int a = 0; a < manifest.atlases.Count; a++)
                foreach (var slot in manifest.atlases[a].slots)
                {
                    if (string.IsNullOrEmpty(slot.source)) continue;
                    var uv = ImageGalleryAtlasLayout.Uv(slot.index, manifest);
                    var inset = new Vector2(1.5f / atlases[a].width, 1.5f / atlases[a].height);
                    entries.Add(new PhotoEntry { photoIndex = entries.Count, atlasIndex = a, slotIndex = slot.index,
                        sourceName = slot.source, atlasTexture = atlases[a], uvOffset = uv.position + inset, uvScale = uv.size - 2 * inset });
                }
            var root = (GameObject)PrefabUtility.InstantiatePrefab(ImageGalleryAssets.Template());
            try
            {
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                root.name = instanceName;
                root.GetComponent<ModularAvatarMenuItem>().label = string.IsNullOrWhiteSpace(options.MenuName) ? "Gallery" : options.MenuName.Trim();
                if (options.DetachFromChest)
                    UnityEngine.Object.DestroyImmediate(root.transform.Find("MainViewerRoot/DefaultPosition").GetComponent<ModularAvatarBoneProxy>());
                if (options.RemovePhysBone)
                    UnityEngine.Object.DestroyImmediate(root.transform.Find("MainViewerRoot/MainViewerArmature/Bone1").GetComponent<VRCPhysBone>());
                if (options.NoHandConstraint) RemoveHandConstraint(root);
                var contactsMenu = root.transform.Find(ContactsMenuPath);
                if (contactsMenu != null && !options.AddSideContacts) UnityEngine.Object.DestroyImmediate(contactsMenu.gameObject);
                foreach (string path in new[] { ImageGalleryAnimator.LeftBone, ImageGalleryAnimator.RightBone })
                    if (!options.AddSideContacts && root.transform.Find(path) != null) UnityEngine.Object.DestroyImmediate(root.transform.Find(path).gameObject);
                if (options.AddSideContacts)
                    foreach (var pair in new[] { (ImageGalleryAnimator.LeftRenderer, ImageGalleryAnimator.Prev), (ImageGalleryAnimator.RightRenderer, ImageGalleryAnimator.Next) })
                    {
                        var contact = root.transform.Find(pair.Item1).GetComponent<VRCContactReceiver>();
                        contact.localOnly = true;
                        contact.parameter = pair.Item2;
                        var serialized = new SerializedObject(contact);
                        serialized.FindProperty("receiverType").enumValueIndex = 0;
                        serialized.ApplyModifiedPropertiesWithoutUndo();
                        // Stay active so the arrows are visible for positioning; the Hide layer's default state hides them in-game.
                    }
                var viewer = root.transform.Find(MainViewerPath).GetComponent<MeshRenderer>();
                viewer.gameObject.SetActive(false);
                var gridRenderers = new List<MeshRenderer>();
                if (options.AddGrid)
                {
                    var grid = root.transform.Find(GridViewPath);
                    for (int i = grid.childCount - 1; i >= 0; i--)
                        if (grid.GetChild(i).name.StartsWith("AtlasCell_", StringComparison.Ordinal)) UnityEngine.Object.DestroyImmediate(grid.GetChild(i).gameObject);
                    int columns = Mathf.CeilToInt(Mathf.Sqrt(atlases.Count));
                    int rows = Mathf.CeilToInt(atlases.Count / (float)columns);
                    for (int a = 0; a < atlases.Count; a++)
                    {
                        var cell = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        cell.name = "AtlasCell_" + a.ToString("000"); cell.transform.SetParent(grid, false);
                        UnityEngine.Object.DestroyImmediate(cell.GetComponent<Collider>());
                        cell.transform.localPosition = new Vector3((a % columns - (columns - 1) / 2f) * 1.1f, -(a / columns - (rows - 1) / 2f) * 1.1f, 0);
                        gridRenderers.Add(cell.GetComponent<MeshRenderer>());
                    }
                    grid.gameObject.SetActive(false);
                }
                else if (root.transform.Find("GridViewRoot") != null) UnityEngine.Object.DestroyImmediate(root.transform.Find("GridViewRoot").gameObject);

                var platform = root.AddComponent<ImageGalleryPlatformSettings>();
                platform.Target = options.Target;
                var bindings = new Dictionary<Renderer, ImageGalleryPlatformSettings.RendererMaterials>();
                void Bind(Renderer renderer, Material material, bool android)
                {
                    if (!bindings.TryGetValue(renderer, out var b)) bindings[renderer] = b = new ImageGalleryPlatformSettings.RendererMaterials { Renderer = renderer };
                    if (android) b.Android = new[] { material }; else b.PC = new[] { material };
                }
                var preview = root.transform.Find(PositionPreviewPath).GetComponent<MeshRenderer>();
                foreach (bool android in new[] { false, true })
                {
                    if (android && options.Target == ImageGalleryTarget.PC || !android && options.Target == ImageGalleryTarget.Quest) continue;
                    string variant = android ? "Android" : "PC";
                    string folder = generatedRoot + "/" + variant;
                    Directory.CreateDirectory(folder + "/Materials"); AssetDatabase.Refresh();
                    var textures = android ? ImageGalleryMaterials.AndroidAtlases(manifestFolder, manifest, folder + "/Textures", options) : atlases;
                    bool alpha = !android && manifest.background_mode == "transparent" && options.Shader != ImageGalleryShader.MobileToonLit;
                    var mats = new List<Material>();
                    var allMaterials = new List<Material>();
                    Material Make(string name, Texture2D texture, Vector2 offset, Vector2 scale)
                    {
                        var material = ImageGalleryMaterials.Create(options, alpha, android); material.name = name;
                        AssetDatabase.CreateAsset(material, folder + "/Materials/" + name + ".mat");
                        ImageGalleryMaterials.Configure(material, alpha, texture, offset, scale, !android && options.Shader == ImageGalleryShader.CopyMaterial);
                        allMaterials.Add(material); return material;
                    }
                    foreach (var entry in entries)
                    {
                        var texture = textures[entry.atlasIndex];
                        var uv = ImageGalleryAtlasLayout.Uv(entry.slotIndex, manifest);
                        var inset = new Vector2(1.5f / texture.width, 1.5f / texture.height);
                        mats.Add(Make(instanceName + "_V_" + entry.photoIndex.ToString("000"), texture, uv.position + inset, uv.size - 2 * inset));
                    }
                    Bind(viewer, mats[0], android); Bind(preview, mats[0], android);
                    if (options.AddSideContacts)
                    {
                        Bind(root.transform.Find(ImageGalleryAnimator.LeftRenderer).GetComponent<MeshRenderer>(), mats.Last(), android);
                        Bind(root.transform.Find(ImageGalleryAnimator.RightRenderer).GetComponent<MeshRenderer>(), mats[mats.Count > 1 ? 1 : 0], android);
                    }
                    for (int a = 0; a < gridRenderers.Count; a++)
                        Bind(gridRenderers[a], Make(instanceName + "_Grid_" + a.ToString("000"), textures[a], Vector2.zero, Vector2.one), android);
                    ImageGalleryMaterials.LockPoiyomi(allMaterials);
                    var controller = ImageGalleryAnimator.Create(folder + "/Animations", instanceName, mats, options);
                    if (android) platform.AndroidController = controller; else platform.PCController = controller;
                }
                platform.Renderers = bindings.Values.ToArray();
                bool useAndroid = options.Target == ImageGalleryTarget.Quest || options.Target == ImageGalleryTarget.Both && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
                var activeController = (AnimatorController)(useAndroid ? platform.AndroidController : platform.PCController);
                foreach (var binding in platform.Renderers) binding.Renderer.sharedMaterials = useAndroid ? binding.Android : binding.PC;
                BuildMAIntegration(root, activeController, entries, generatedRoot, atlases, instanceName,
                    ImageGalleryAnimator.Index, ImageGalleryAnimator.Hidden, ImageGalleryAnimator.Grid, options.AddGrid, options);
                BuildResizeControl(root, activeController, generatedRoot, instanceName);
                if (options.HideTips) RemoveTips(root);
                TranslateMenuLabels(root);
                preview.enabled = true; preview.transform.localScale *= DefaultScale;
                preview.transform.parent.gameObject.SetActive(true); preview.gameObject.SetActive(true);
                ApplyMenuIcons(root);
                AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
                return root;
            }
            catch { UnityEngine.Object.DestroyImmediate(root); throw; }
        }

        // Keeps the viewer on the chest: no hand menu, no hand bone proxy, and the chest source at full weight.
        internal static void RemoveHandConstraint(GameObject root)
        {
            var menu = root.transform.Find("Setting/HandConstraint");
            if (menu != null) UnityEngine.Object.DestroyImmediate(menu.gameObject);
            var proxy = root.transform.Find("MainViewerRoot/RightHandPosition")?.GetComponent<ModularAvatarBoneProxy>();
            if (proxy != null) UnityEngine.Object.DestroyImmediate(proxy);
            var constraint = root.transform.Find("MainViewerRoot/WorldPosition")?.GetComponent<VRC.SDK3.Dynamics.Constraint.Components.VRCParentConstraint>();
            if (constraint == null) return;
            var serialized = new SerializedObject(constraint);
            foreach (var (path, weight) in new[] { ("Sources.source0.Weight", 1f), ("Sources.source1.Weight", 0f) })
            { var property = serialized.FindProperty(path); if (property != null) property.floatValue = weight; }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
#endif
