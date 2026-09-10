// PSG_Helpers.cs
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using nadena.dev.modular_avatar.core;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        private static ModularAvatarMenuItem RequireTemplateMenu(GameObject root, string path)
        {
            var item = root.transform.Find(path)?.GetComponent<ModularAvatarMenuItem>();
            if (item == null) throw new InvalidDataException("Template is missing its MA menu item: " + path);
            return item;
        }

        private static void BindTemplateMenuParameter(GameObject root, string path, string parameter, bool radial = false)
        {
            var item = RequireTemplateMenu(root, path);
            var control = item.Control;
            if (radial)
            {
                if (control.subParameters == null || control.subParameters.Length == 0)
                    throw new InvalidDataException("Template radial menu needs a sub-parameter: " + path);
                control.subParameters[0].name = parameter;
            }
            else
            {
                if (control.parameter == null)
                    control.parameter = new VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.Parameter();
                control.parameter.name = parameter;
            }
            EditorUtility.SetDirty(item);
        }
        internal static Vector2 GetUvOffsetForSlot(int slotIndex)
        {
            switch (slotIndex)
            {
                case 0: return new Vector2(0f, 0.5f);
                case 1: return new Vector2(0.5f, 0.5f);
                case 2: return new Vector2(0f, 0f);
                case 3: return new Vector2(0.5f, 0f);
                default: throw new ArgumentOutOfRangeException(nameof(slotIndex));
            }
        }

        internal static void ConfigureTextureImport(string assetPath, ManifestData manifest = null)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = false; // Thumbnails sample the GPU texture, including Crunch formats.
            if (manifest != null)
            {
                if (manifest.atlas_size > 0) importer.maxTextureSize = manifest.atlas_size;
                if (!string.IsNullOrEmpty(manifest.texture_compression))
                {
                    importer.textureCompression = manifest.texture_compression == "uncompressed"
                        ? TextureImporterCompression.Uncompressed : TextureImporterCompression.Compressed;
                    importer.crunchedCompression = manifest.texture_compression == "crunch";
                    importer.compressionQuality = Mathf.Clamp(manifest.compression_quality, 0, 100);
                }
            }
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        internal static void SetControl(
            ModularAvatarMenuItem item, PortableControlType type,
            string param = null, float value = 1f, Texture2D icon = null)
        {
            if (item.Control == null)
                item.Control = new VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control();
            var ctrl = item.Control;
            ctrl.type = (VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.ControlType)(int)type;
            ctrl.value = value;

            if (type == PortableControlType.RadialPuppet)
            {
                // Radial puppets drive subParameters[0], NOT parameter
                ctrl.parameter = null;
                ctrl.subParameters = param != null
                    ? new[] { new VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.Parameter { name = param } }
                    : new VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.Parameter[0];
            }
            else
            {
                ctrl.subParameters = new VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.Parameter[0];
                ctrl.parameter = param != null
                    ? new VRC.SDK3.Avatars.ScriptableObjects.VRCExpressionsMenu.Control.Parameter { name = param }
                    : null;
            }
            ctrl.icon = icon;

            // Force the whole control into serialized data - some MA versions
            // drop object-only assignments (this is what fixed the icons).
            EditorUtility.SetDirty(item);
            var so = new SerializedObject(item);
            var it = so.GetIterator();
            bool first = true;
            while (it.NextVisible(true))
            {
                if (first) { first = false; continue; }
                if (it.propertyType == SerializedPropertyType.ObjectReference
                    && (it.propertyPath.EndsWith("icon") || it.propertyPath.EndsWith("Icon")))
                {
                    it.objectReferenceValue = icon;
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // Make sure subParameters[0].name is set in serialized data for radials
            if (type == PortableControlType.RadialPuppet && param != null)
            {
                var so2 = new SerializedObject(item);
                var sp = so2.FindProperty("Control.subParameters");
                if (sp != null)
                {
                    if (sp.arraySize < 1) sp.arraySize = 1;
                    var nameProp = sp.GetArrayElementAtIndex(0).FindPropertyRelative("name");
                    if (nameProp != null) nameProp.stringValue = param;
                    so2.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private const int IconSize = 128;

        internal static Texture2D ExtractIcon(Texture2D atlas, Vector2 uvOffset, Vector2 uvScale, string assetPath)
        {
            // Sample the imported GPU texture so compressed/non-readable atlases work too.
            var rt = RenderTexture.GetTemporary(IconSize, IconSize, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var previous = RenderTexture.active;
            bool previousSrgb = GL.sRGBWrite;
            var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            try
            {
                GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                Graphics.Blit(atlas, rt, uvScale, uvOffset);
                RenderTexture.active = rt;
                icon.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0, false);
                string absPath = Path.Combine(Path.GetFullPath(Application.dataPath + "/.."), assetPath);
                Directory.CreateDirectory(Path.GetDirectoryName(absPath));
                File.WriteAllBytes(absPath, icon.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgb;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(icon);
            }
            AssetDatabase.ImportAsset(assetPath);

            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Default;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.maxTextureSize = IconSize;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        internal static string FindScriptFolder()
        {
            var guids = AssetDatabase.FindAssets($"t:MonoScript {nameof(PhotoSystemGenerator)}");
            if (guids.Length == 0) return "Assets";
            string path = AssetDatabase.GetAssetPath(
                AssetDatabase.LoadAssetAtPath<MonoScript>(guids[0]));
            return Path.GetDirectoryName(path).Replace("\\", "/");
        }
    }
}
#endif
