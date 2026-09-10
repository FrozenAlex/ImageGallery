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

        internal static void ConfigureTextureImport(string assetPath)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;
            importer.textureType = TextureImporterType.Default;
            importer.isReadable = true;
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
            int x = Mathf.RoundToInt(uvOffset.x * atlas.width);
            int y = Mathf.RoundToInt(uvOffset.y * atlas.height);
            int w = Mathf.RoundToInt(uvScale.x * atlas.width);
            int h = Mathf.RoundToInt(uvScale.y * atlas.height);

            var raw = new Texture2D(w, h, TextureFormat.RGBA32, false);
            raw.SetPixels(atlas.GetPixels(x, y, w, h));
            raw.Apply();

            var rt = RenderTexture.GetTemporary(IconSize, IconSize, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            Graphics.Blit(raw, rt);
            RenderTexture.active = rt;
            var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            icon.ReadPixels(new Rect(0, 0, IconSize, IconSize), 0, 0);
            icon.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.DestroyImmediate(raw);

            string absPath = Path.Combine(
                Path.GetFullPath(Application.dataPath + "/.."), assetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absPath));
            File.WriteAllBytes(absPath, icon.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(icon);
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
