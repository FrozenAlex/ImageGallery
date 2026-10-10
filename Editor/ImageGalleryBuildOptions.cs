/*
 * ImageGallery — Validate and generate galleries; place them on avatars with Undo.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using nadena.dev.modular_avatar.core;

namespace ImageGalleryTools
{
    [Serializable]
    public sealed class ImageGalleryBuildOptions
    {
        public bool AddGrid;
        public bool DetachFromChest;
        public string MenuName;
        public bool AddSideContacts = true;
        public bool RemovePhysBone;
        public bool NoHandConstraint;
        public bool HideTips;
        public ImageGalleryLabelMode ImageLabels = ImageGalleryLabelMode.Filenames;
        public ImageGalleryShader Shader;
        public Material SourceMaterial;
        public ImageGalleryTarget Target = ImageGalleryTarget.PC;
        public int AndroidMaxSize = 1024;
        public bool AndroidWhiteBackground;
        // Saved preferences older than this keep the previous Numbers default, so migrate them on load.
        public const int CurrentVersion = 2;
        public int OptionsVersion;
    }

    public static partial class ImageGalleryGenerator
    {
        public static GameObject Build(string manifestFolder, string generatedRoot, ImageGalleryBuildOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            generatedRoot = ImageGalleryAssets.AssetPath(generatedRoot);
            manifestFolder = ImageGalleryAssets.AssetPath(manifestFolder);
            if (Directory.Exists(generatedRoot) || File.Exists(generatedRoot))
                throw new IOException("Choose a new output folder so existing galleries are preserved.");
            var manifest = ManifestData.Read(manifestFolder);
            if (manifest.ImageCount < 1) throw new InvalidDataException("No populated photo slots.");
            if (manifest.ImageCount > 255) throw new InvalidDataException("A gallery supports up to 255 images. Split these images into smaller atlas sets.");
            var template = ImageGalleryAssets.Template();
            var viewer = template.transform.Find(MainViewerPath);
            if (viewer == null || viewer.GetComponent<MeshRenderer>() == null || viewer.GetComponent<MeshFilter>()?.sharedMesh == null)
                throw new InvalidDataException("The template needs the regular mesh at MainViewerRoot/MainViewerArmature/Bone1/Bone2/MainViewer/default.");
            var preview = template.transform.Find(PositionPreviewPath);
            if (preview == null || preview.GetComponent<MeshRenderer>() == null || preview.GetComponent<MeshFilter>()?.sharedMesh == null ||
                !preview.parent.CompareTag("EditorOnly"))
                throw new InvalidDataException("The template needs the positioning preview mesh under its EditorOnly helper.");
            RequireTemplateMenu(template, "Setting");
            RequireTemplateMenu(template, "Setting/HideViewer");
            RequireTemplateMenu(template, "Setting/HandConstraint");
            var resize = RequireTemplateMenu(template, "Setting/Resize");
            if (template.GetComponent<ModularAvatarMenuInstaller>() == null)
                throw new InvalidDataException("The prefab template needs its authored MA Menu Installer.");
            ImageGalleryAnimator.ValidateTemplate(template, options);
            ImageGalleryMaterials.Validate(options);
            if (resize.Control.subParameters == null || resize.Control.subParameters.Length == 0)
                throw new InvalidDataException("The template Resize control needs a radial sub-parameter.");
            if (template.GetComponent<ModularAvatarMenuItem>() == null)
                throw new InvalidDataException("The template needs a root MA Menu Item.");
            if (options.DetachFromChest && template.transform.Find("MainViewerRoot/DefaultPosition") == null)
                throw new InvalidDataException("The template has no MainViewerRoot/DefaultPosition.");
            if (options.AddGrid)
            {
                if (template.transform.Find(GridViewPath) == null) throw new InvalidDataException("The template has no Grid View.");
                RequireTemplateMenu(template, "Setting/GridView");
            }
            foreach (var atlas in manifest.atlases)
            {
                AssetDatabase.ImportAsset(manifestFolder + "/" + atlas.file, ImportAssetOptions.ForceSynchronousImport);
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(manifestFolder + "/" + atlas.file) == null)
                    throw new FileNotFoundException(ImageGalleryLocalization.F("Atlas not found: {0}", atlas.file).ToString());
            }
            string name = Path.GetFileName(manifestFolder);
            GameObject root = null;
            try
            {
                Directory.CreateDirectory(generatedRoot);
                AssetDatabase.Refresh();
                root = BuildCore(manifestFolder, name, generatedRoot, options);
                string path = generatedRoot + "/" + name + ".prefab";
                if (PrefabUtility.SaveAsPrefabAsset(root, path) == null) throw new IOException("Could not save the generated prefab.");
                return root;
            }
            catch
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                // This invocation allocated the folder only after checking it did not exist.
                AssetDatabase.Refresh();
                AssetDatabase.DeleteAsset(generatedRoot);
                throw;
            }
        }
    }

    internal static class ImageGalleryPlacement
    {
        internal static VRCAvatarDescriptor Resolve(GameObject target)
        {
            if (target == null) return null;
            var ancestor = target.GetComponentInParent<VRCAvatarDescriptor>(true);
            if (ancestor != null) return ancestor;
            var descriptors = target.GetComponentsInChildren<VRCAvatarDescriptor>(true);
            if (descriptors.Length != 1) throw new InvalidOperationException(
                descriptors.Length == 0 ? "This object has no VRChat avatar descriptor." : "This object contains multiple avatars. Select one avatar.");
            return descriptors[0];
        }
        internal static GameObject Attach(GameObject gallery, GameObject target)
        {
            var descriptor = Resolve(target);
            GameObject instance = null;
            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Add ImageGallery");
            try
            {
                if (target != null && EditorUtility.IsPersistent(target))
                {
                    if (!PrefabUtility.IsPartOfPrefabAsset(target)) throw new InvalidOperationException("Choose a scene avatar or an avatar prefab.");
                    instance = (GameObject)PrefabUtility.InstantiatePrefab(target);
                    descriptor = Resolve(instance);
                    Undo.RegisterCreatedObjectUndo(instance, "Add avatar with ImageGallery");
                }
                Undo.RegisterCreatedObjectUndo(gallery, "Add ImageGallery");
                if (descriptor != null)
                {
                    // Preserve authored local placement relative to the avatar.
                    Vector3 position = gallery.transform.localPosition;
                    Quaternion rotation = gallery.transform.localRotation;
                    Vector3 scale = gallery.transform.localScale;
                    Undo.SetTransformParent(gallery.transform, descriptor.transform, "Attach ImageGallery");
                    gallery.transform.localPosition = position;
                    gallery.transform.localRotation = rotation;
                    gallery.transform.localScale = scale;
                    Undo.RecordObject(gallery, "Name ImageGallery");
                    EnsureUniqueSiblingName(gallery.transform);
                }
                EditorSceneManager.MarkSceneDirty(gallery.scene);
                Selection.activeGameObject = gallery;
                return descriptor != null ? descriptor.gameObject : null;
            }
            catch
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                throw;
            }
            finally { Undo.CollapseUndoOperations(undoGroup); }
        }

        internal static void EnsureUniqueSiblingName(Transform gallery)
        {
            if (gallery.parent == null) return;
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (Transform sibling in gallery.parent)
                if (sibling != gallery) names.Add(sibling.name);
            string original = gallery.name, unique = original;
            for (int suffix = 2; names.Contains(unique); suffix++) unique = original + " (" + suffix + ")";
            gallery.name = unique;
        }
    }
}
#endif
