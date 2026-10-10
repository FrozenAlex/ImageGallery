#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ImageGalleryTools
{
    internal static class ImageGalleryMaterials
    {
        internal const string MobileShader = "VRChat/Mobile/Toon Lit";
        internal const string PoiShader = ".poiyomi/Poiyomi Toon";
        internal static Type FindType(string name) => AppDomain.CurrentDomain.GetAssemblies()
            .Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);
        internal static bool Available(ImageGalleryShader kind) => kind == ImageGalleryShader.LilToon
            ? Shader.Find("lilToon") != null : kind == ImageGalleryShader.PoiyomiToon
            ? Shader.Find(PoiShader) != null && FindType("Thry.ShaderEditor") != null
            : kind != ImageGalleryShader.MobileToonLit || Shader.Find(MobileShader) != null;

        internal static void Validate(ImageGalleryBuildOptions options)
        {
            if (options.AndroidMaxSize != 512 && options.AndroidMaxSize != 1024 && options.AndroidMaxSize != 2048 && options.AndroidMaxSize != 4096)
                throw new ArgumentException("Choose an Android atlas maximum of 512, 1024, 2048 or 4096.");
            if (options.Target != ImageGalleryTarget.PC && Shader.Find(MobileShader) == null)
                throw new InvalidOperationException("VRChat/Mobile/Toon Lit is missing. Reimport the VRChat SDK.");
            if (options.Target == ImageGalleryTarget.Quest) return;
            if (!Available(options.Shader)) throw new InvalidOperationException("The selected shader is not installed.");
            if (options.Shader != ImageGalleryShader.CopyMaterial) return;
            var source = options.SourceMaterial;
            if (source == null || source.shader == null) throw new ArgumentException("Choose a source material to copy.");
            var original = OriginalShader(source);
            if (original == null) throw new ArgumentException("The locked material's original shader is missing. Restore that shader before copying the material.");
            string name = original.name;
            bool supported = name == PoiShader || name.Contains("lilToon") && !name.Contains("Fur") && !name.Contains("Gem") && !name.Contains("FakeShadow") && !name.Contains("Refraction") ||
                name == "Unlit/Texture" || name == "Unlit/Transparent" || name == MobileShader;
            if (!supported || !source.HasProperty("_MainTex"))
                throw new ArgumentException("Copy Material supports standard Poiyomi Toon, lilToon, Unlit and Mobile Toon Lit materials with a main texture. Specialized shaders are not supported.");
        }

        internal static Shader OriginalShader(Material material)
        {
            if (!material.shader.name.StartsWith("Hidden/Locked/", StringComparison.Ordinal)) return material.shader;
            var method = (FindType("Thry.ThryEditor.ShaderOptimizer") ?? FindType("Thry.ShaderOptimizer"))?.GetMethod("GetOriginalShader", new[] { typeof(Material), typeof(bool) });
            return method?.Invoke(null, new object[] { material, false }) as Shader;
        }

        internal static Material Create(ImageGalleryBuildOptions options, bool alpha, bool android)
        {
            Material material;
            var kind = android ? ImageGalleryShader.MobileToonLit : options.Shader;
            if (kind == ImageGalleryShader.Automatic) kind = Available(ImageGalleryShader.LilToon) ? ImageGalleryShader.LilToon : ImageGalleryShader.Unlit;
            if (kind == ImageGalleryShader.CopyMaterial)
            {
                material = CopyAppearance(options.SourceMaterial);
                // The caller saves this copy before invoking the optimizer; source assets are never unlocked.
            }
            else
            {
                string shader = kind == ImageGalleryShader.LilToon ? "lilToon" : kind == ImageGalleryShader.PoiyomiToon ? PoiShader :
                    kind == ImageGalleryShader.MobileToonLit ? MobileShader : alpha ? "Unlit/Transparent" : "Unlit/Texture";
                var found = Shader.Find(shader);
                if (found == null) throw new InvalidOperationException("Shader unavailable: " + shader);
                material = new Material(found);
            }
            material.enableInstancing = true;
            return material;
        }

        // Restore a locked copy without the optimizer's unlock side effects on sibling source assets.
        internal static Material CopyAppearance(Material source)
        {
            var copy = new Material(source);
            if (!source.shader.name.StartsWith("Hidden/Locked/", StringComparison.Ordinal)) return copy;
            var original = OriginalShader(source);
            if (original == null) { UnityEngine.Object.DestroyImmediate(copy); throw new InvalidOperationException("The original Poiyomi shader is missing."); }
            string suffix = source.GetTag("thry_locked_rename_suffix", false, "");
            if (string.IsNullOrEmpty(suffix))
                suffix = (FindType("Thry.ThryEditor.ShaderOptimizer") ?? FindType("Thry.ShaderOptimizer"))?
                    .GetMethod("GetRenamedPropertySuffix", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { source }) as string;
            var properties = MaterialEditor.GetMaterialProperties(new UnityEngine.Object[] { source });
            int queue = copy.renderQueue; string renderType = copy.GetTag("RenderType", false, "");
            copy.shader = original; copy.renderQueue = queue; copy.SetOverrideTag("RenderType", renderType);
            copy.shaderKeywords = source.GetTag("OriginalKeywords", false, string.Join(" ", source.shaderKeywords)).Split(' ');
            foreach (string tex in copy.GetTexturePropertyNames())
            {
                string guid = source.GetTag("_stripped_tex_" + tex, false, "");
                if (!string.IsNullOrEmpty(guid)) copy.SetTexture(tex, AssetDatabase.LoadAssetAtPath<Texture>(AssetDatabase.GUIDToAssetPath(guid)));
            }
            foreach (var property in properties)
            {
                if (string.IsNullOrEmpty(suffix) || !property.name.EndsWith("_" + suffix, StringComparison.Ordinal)) continue;
                string name = property.name.Substring(0, property.name.Length - suffix.Length - 1);
                if (!copy.HasProperty(name) || source.GetTag(name + "Animated", false, "") != "2") continue;
                switch (property.type)
                {
                    case MaterialProperty.PropType.Color: copy.SetColor(name, property.colorValue); break;
                    case MaterialProperty.PropType.Vector: copy.SetVector(name, property.vectorValue); break;
                    case MaterialProperty.PropType.Texture:
                        copy.SetTexture(name, property.textureValue);
                        var st = property.textureScaleAndOffset; copy.SetTextureScale(name, new Vector2(st.x, st.y)); copy.SetTextureOffset(name, new Vector2(st.z, st.w)); break;
                    case MaterialProperty.PropType.Int: copy.SetInt(name, property.intValue); break;
                    default: copy.SetFloat(name, property.floatValue); break;
                }
            }
            copy.SetOverrideTag("thry_locked_rename_suffix", "");
            return copy;
        }

        internal static void Configure(Material material, bool alpha, Texture texture, Vector2 offset, Vector2 scale, bool preserveRendering = false)
        {
            if (material.shader.name.StartsWith("Hidden/Locked/", StringComparison.Ordinal))
                throw new InvalidOperationException("Unlock a generated material copy before configuring it.");
            var name = material.shader.name;
            if (name == PoiShader)
            {
                // New Poiyomi materials are already opaque, so only a transparent background strictly needs the preset.
                if (!preserveRendering && !ApplyPoiyomiPreset(material, alpha ? 3f : 0f) && alpha)
                    throw new InvalidOperationException("This Poiyomi version could not switch the material to Transparent. Use a black or white atlas background, or another shader.");
                SetFloat(material, "_MainTexUV", 0);
                SetVector(material, "_MainTexPan", Vector4.zero);
                SetFloat(material, "_MainTexStochastic", 0);
                SetFloat(material, "_MainPixelMode", 0);
                SetFloat(material, "_MainIgnoreTexAlpha", alpha ? 0 : 1);
                SetFloat(material, "_EnableUVManipulation", 0);
                SetFloat(material, "_ParallaxEnabled", 0);
                SetFloat(material, "_EnableParallax", 0);
                SetFloat(material, "_UVSettingsAngle0", 0);
                SetFloat(material, "_UVSettingsRotate0", 0);
                SetVector(material, "_UVSettingsPan0", Vector4.zero);
                SetVector(material, "_UVSettingsOffset0", Vector4.zero);
                SetVector(material, "_UVSettingsTiling0", new Vector4(1, 1, 0, 0));
            }
            else if (name.Contains("lilToon"))
            {
                var method = (FindType("lilToon.lilToonInspector") ?? FindType("lilToon.lilInspector"))?.GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "SetupMaterialWithRenderingMode" && m.GetParameters().Length == 3);
                if (method == null) throw new InvalidOperationException("This lilToon version does not expose its rendering-mode API.");
                var parameters = method.GetParameters();
                if (!preserveRendering) method.Invoke(null, new[] { (object)material, Enum.Parse(parameters[1].ParameterType, alpha ? "Transparent" : "Opaque"),
                    Enum.Parse(parameters[2].ParameterType, "Normal") });
                SetVector(material, "_MainTex_ScrollRotate", Vector4.zero);
                SetFloat(material, "_ShiftBackfaceUV", 0);
                SetFloat(material, "_UseParallax", 0);
                SetFloat(material, "_UsePOM", 0);
                SetFloat(material, "_MainTexUVMode", 0);
            }
            material.SetTexture("_MainTex", texture);
            material.SetTextureOffset("_MainTex", offset);
            material.SetTextureScale("_MainTex", scale);
            EditorUtility.SetDirty(material);
        }
        // Applies a Poiyomi rendering preset (_Mode) outside the inspector. Some ThryEditor builds have a static helper;
        // released Poiyomi 9/10 don't, so drive a temporary ShaderEditor the same way the inspector does.
        private static bool ApplyPoiyomiPreset(Material material, float mode)
        {
            var editorType = FindType("Thry.ShaderEditor") ?? FindType("Thry.ThryEditor.ShaderEditor");
            if (editorType == null) return false;
            var direct = editorType.GetMethod("ApplyRenderingPresetToMaterial", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Material), typeof(float) }, null);
            const BindingFlags any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            var active = editorType.GetProperty("Active", any);
            object previous = null;
            MaterialEditor materialEditor = null;
            try
            {
                if (direct != null) direct.Invoke(null, new object[] { material, mode });
                else
                {
                    previous = active?.GetValue(null);
                    var editor = Activator.CreateInstance(editorType, true);
                    void Set(string member, object value)
                    {
                        var property = editorType.GetProperty(member, any);
                        if (property != null) property.SetValue(editor, value); else editorType.GetField(member, any)?.SetValue(editor, value);
                    }
                    materialEditor = (MaterialEditor)Editor.CreateEditor(new UnityEngine.Object[] { material });
                    Set("Materials", new[] { material });
                    Set("Editor", materialEditor);
                    Set("Properties", MaterialEditor.GetMaterialProperties(new UnityEngine.Object[] { material }));
                    Set("RenamedPropertySuffix", (FindType("Thry.ThryEditor.ShaderOptimizer") ?? FindType("Thry.ShaderOptimizer"))?
                        .GetMethod("GetRenamedPropertySuffix", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { material }));
                    active?.SetValue(null, editor);
                    editorType.GetMethod("SetShader", any, null, new[] { typeof(Shader), typeof(Shader) }, null)?.Invoke(editor, new object[] { material.shader, null });
                    editorType.GetMethod("CollectAllProperties", any, null, Type.EmptyTypes, null)?.Invoke(editor, null);
                    var preset = editorType.GetProperty("ShaderRenderingPreset", any);
                    if (preset == null || editorType.GetProperty("InShaderPresetsProperty", any)?.GetValue(editor) == null) return false;
                    preset.SetValue(editor, mode);
                }
            }
            catch (Exception) { return false; } // Internal ThryEditor API differs in this version.
            finally
            {
                if (materialEditor != null) UnityEngine.Object.DestroyImmediate(materialEditor);
                if (direct == null) try { active?.SetValue(null, previous); } catch (Exception) { }
            }
            // Only report success when the preset actually took effect.
            return mode < 1 ? material.renderQueue < 2450 : material.renderQueue >= 2450;
        }
        private static void SetFloat(Material m, string property, float value) { if (m.HasProperty(property)) m.SetFloat(property, value); }
        private static void SetVector(Material m, string property, Vector4 value) { if (m.HasProperty(property)) m.SetVector(property, value); }
        internal static void LockPoiyomi(IEnumerable<Material> materials)
        {
            var selected = materials.Where(m => m != null && m.shader.name == PoiShader).Distinct().ToArray();
            if (selected.Length > 0) InvokeOptimizer("LockMaterials", selected);
        }
        private static void InvokeOptimizer(string operation, Material[] materials)
        {
            var method = (FindType("Thry.ThryEditor.ShaderOptimizer") ?? FindType("Thry.ShaderOptimizer"))?.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .FirstOrDefault(m => m.Name == operation && m.GetParameters().Length == 2);
            if (method == null) throw new InvalidOperationException("Poiyomi / ThryEditor material locking API is unavailable.");
            var args = new[] { (object)materials, Enum.ToObject(method.GetParameters()[1].ParameterType, 0) };
            if (!(bool)method.Invoke(null, args)) throw new InvalidOperationException("Poiyomi could not " + operation + " for the generated material copies.");
        }

        internal static List<Texture2D> AndroidAtlases(string folder, ManifestData manifest, string output, ImageGalleryBuildOptions options)
        {
            Directory.CreateDirectory(output);
            var result = new List<Texture2D>();
            var shared = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            for (int index = 0; index < manifest.atlases.Count; index++)
            {
                string sourcePath = folder + "/" + manifest.atlases[index].file;
                if (shared.TryGetValue(sourcePath, out var existing)) { result.Add(existing); continue; }
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                RenderTexture rt = null;
                Texture2D pixels = null;
                var previous = RenderTexture.active;
                bool previousSrgb = GL.sRGBWrite;
                try
                {
                    if (!source.LoadImage(File.ReadAllBytes(sourcePath))) throw new InvalidDataException("Could not decode the atlas.");
                    int width = Mathf.Min(source.width, options.AndroidMaxSize), height = Mathf.Min(source.height, options.AndroidMaxSize);
                    rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    GL.sRGBWrite = QualitySettings.activeColorSpace == ColorSpace.Linear;
                    Graphics.Blit(source, rt);
                    RenderTexture.active = rt;
                    pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                    // Read alpha before flattening; Toon Lit always renders opaque.
                    var rgba = new Texture2D(width, height, TextureFormat.RGBA32, false);
                    try
                    {
                        rgba.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                        var colors = rgba.GetPixels32();
                        int background = options.AndroidWhiteBackground ? 255 : 0;
                        for (int i = 0; i < colors.Length; i++)
                        {
                            var c = colors[i]; int a = c.a;
                            colors[i] = new Color32((byte)((c.r * a + background * (255 - a)) / 255),
                                (byte)((c.g * a + background * (255 - a)) / 255), (byte)((c.b * a + background * (255 - a)) / 255), 255);
                        }
                        pixels.SetPixels32(colors); pixels.Apply();
                    }
                    finally { UnityEngine.Object.DestroyImmediate(rgba); }
                    string path = output + "/Atlas_" + index.ToString("000") + ".png";
                    File.WriteAllBytes(path, pixels.EncodeToPNG());
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.mipmapEnabled = false; importer.isReadable = false; importer.wrapMode = TextureWrapMode.Clamp;
                    importer.maxTextureSize = options.AndroidMaxSize; importer.alphaSource = TextureImporterAlphaSource.None;
                    importer.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    { name = "Android", overridden = true, maxTextureSize = options.AndroidMaxSize, format = TextureImporterFormat.ASTC_6x6 });
                    importer.SaveAndReimport();
                    var imported = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    result.Add(imported); shared[sourcePath] = imported;
                }
                finally
                {
                    RenderTexture.active = previous;
                    GL.sRGBWrite = previousSrgb;
                    if (rt != null) RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.DestroyImmediate(source);
                    if (pixels != null) UnityEngine.Object.DestroyImmediate(pixels);
                }
            }
            return result;
        }
    }
}
#endif
