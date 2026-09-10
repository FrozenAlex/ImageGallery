#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PhotoSystemTools
{
    internal static class PSGAssets
    {
        internal static string ToolFolder
        {
            get
            {
                var path = AssetDatabase.GUIDToAssetPath("cb74889bd33b9f34b9e6a5c52fed5cff");
                var script = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script != null && script.GetClass() == typeof(PhotoSystemWindow))
                    return Path.GetDirectoryName(path).Replace(Path.DirectorySeparatorChar, '/');
                // Also handle a copied installation whose .meta files were regenerated.
                foreach (var guid in AssetDatabase.FindAssets("PSG_Window t:MonoScript"))
                {
                    path = AssetDatabase.GUIDToAssetPath(guid);
                    script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                    if (script != null && script.GetClass() == typeof(PhotoSystemWindow))
                        return Path.GetDirectoryName(path).Replace(Path.DirectorySeparatorChar, '/');
                }
                throw new FileNotFoundException("Photo System tool scripts could not be located. Reimport the complete package.");
            }
        }

        internal static T Load<T>(string guid, string relativePath) where T : UnityEngine.Object
        {
            var path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
            return asset != null ? asset : AssetDatabase.LoadAssetAtPath<T>(ToolFolder + "/" + relativePath);
        }

        internal static GameObject Template()
        {
            var prefab = Load<GameObject>("98ce44d82d2cedf40be298cb167b7566", "PhotoSystem.prefab");
            if (prefab == null)
                throw new FileNotFoundException("PhotoSystem.prefab is missing. Import the complete Photo System package, including its template prefab.");
            return prefab;
        }

        internal static string IconsFolder
        {
            get
            {
                var path = AssetDatabase.GUIDToAssetPath("300eb4004ae35104fa0d34c3da6799ee");
                return AssetDatabase.IsValidFolder(path) ? path : ToolFolder + "/MenuIcons";
            }
        }
    }
}
#endif