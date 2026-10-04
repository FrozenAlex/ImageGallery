/*
 * ImageGallery — Locate tool resources and allocate output paths.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace ImageGalleryTools
{
    internal static class ImageGalleryAssets
    {
        internal static string ToolFolder
        {
            get
            {
                var path = AssetDatabase.GUIDToAssetPath("cb74889bd33b9f34b9e6a5c52fed5cff");
                if (string.IsNullOrEmpty(path))
                    foreach (var guid in AssetDatabase.FindAssets("ImageGalleryWindow t:MonoScript"))
                    {
                        var candidate = AssetDatabase.GUIDToAssetPath(guid);
                        if (AssetDatabase.LoadAssetAtPath<MonoScript>(candidate)?.GetClass() == typeof(ImageGalleryWindow))
                        { path = candidate; break; }
                    }
                if (string.IsNullOrEmpty(path)) throw new FileNotFoundException("ImageGallery scripts are missing. Reimport the complete tool.");
                return Path.GetDirectoryName(Path.GetDirectoryName(path)).Replace('\\', '/');
            }
        }
        internal static string DownloadFolder => ToolFolder + "/Step 0. VRCImgDL";
        internal static string AtlasFolder => ToolFolder + "/Step 1. Gen. Atlas";
        internal static string BuildFolder => ToolFolder + "/Step 2. Gen. Prefab";
        internal static string UpdatedOutputFolder(string path, string oldName, string newFolder)
        {
            if (string.IsNullOrEmpty(path)) return path;
            string full = Path.GetFullPath(path).Replace('\\', '/').TrimEnd('/');
            string old = Path.GetFullPath(ToolFolder + "/" + oldName).Replace('\\', '/');
            if (string.Equals(full, old, StringComparison.OrdinalIgnoreCase) || full.StartsWith(old + "/", StringComparison.OrdinalIgnoreCase))
                return newFolder + full.Substring(old.Length);
            return path;
        }
        internal static string IconsFolder => ToolFolder + "/Resources/MenuIcons";
        internal static T Load<T>(string guid, string relativePath) where T : UnityEngine.Object
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : AssetDatabase.LoadAssetAtPath<T>(ToolFolder + "/Resources/" + relativePath);
        }
        internal static GameObject Template()
        {
            var prefab = Load<GameObject>("21c4be20d3e09e941a7cc5274a4916ba", "Template for script.prefab");
            if (prefab == null) throw new FileNotFoundException("Template for script.prefab is missing. Reimport ImageGallery.");
            return prefab;
        }
        internal static string SafeName(string value)
        {
            foreach (char c in Path.GetInvalidFileNameChars()) value = value.Replace(c, '_');
            value = value.Trim().TrimEnd('.');
            if (string.IsNullOrEmpty(value)) value = "Image Atlases";
            string stem = value.Split('.')[0].ToUpperInvariant();
            if (System.Text.RegularExpressions.Regex.IsMatch(stem, @"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])$")) value = "_" + value;
            return value;
        }
        internal static string UniqueFolder(string path)
        {
            string result = path;
            for (int i = 2; Directory.Exists(result) || File.Exists(result); i++) result = path + " " + i;
            return result.Replace('\\', '/');
        }
        internal static bool IsOutsideAssets(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                string full = Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string assets = Path.GetFullPath(Application.dataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return !string.Equals(full, assets, StringComparison.OrdinalIgnoreCase) &&
                    !full.StartsWith(assets + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            }
            catch (ArgumentException) { return false; }
            catch (NotSupportedException) { return false; }
        }
        internal static string AssetPath(string path)
        {
            string full = Path.GetFullPath(path).Replace('\\', '/');
            string assets = Path.GetFullPath(Application.dataPath).Replace('\\', '/');
            if (!full.StartsWith(assets + "/", StringComparison.OrdinalIgnoreCase))
                throw new ArgumentException("Choose a folder inside Assets.");
            return "Assets" + full.Substring(assets.Length);
        }
    }
}
#endif
