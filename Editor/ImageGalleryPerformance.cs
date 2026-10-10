#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using VRC.Dynamics;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;

namespace ImageGalleryTools
{
    internal sealed class ImageGalleryPerformance
    {
        internal sealed class Row
        {
            internal string Label, Value, Added, Help;
            internal PerformanceRating Rating;
            internal bool Available, Contributes = true;
        }
        internal readonly List<Row> Rows = new List<Row>();
        internal PerformanceRating Overall;
        internal string Scope, Details;
        internal bool Partial = true;
        internal static AvatarPerformanceStats Calculate(GameObject root, bool android)
        {
            ImageGalleryMaterials.FindType("VRC.Dynamics.VRCConstraintManager")?.GetMethod("Sdk_ManuallyRefreshGroups", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.Invoke(null, new object[] { root.GetComponentsInChildren<VRCConstraintBase>(true) });
            var stats = new AvatarPerformanceStats(android);
            AvatarPerformance.CalculatePerformanceStats(root.name, root, stats, android);
            return stats;
        }
        internal static ImageGalleryPerformance FromStats(AvatarPerformanceStats stats, bool android, bool partial, string scope,
            AvatarPerformanceStats baseline = null, bool showContribution = false)
        {
            stats.CalculateAllPerformanceRatings(android);
            var report = new ImageGalleryPerformance { Partial = partial, Scope = scope,
                Overall = stats.GetPerformanceRatingForCategory(AvatarPerformanceCategory.Overall) };
            var definitions = new[] {
                ("Polygons", "PolyCount", "polyCount"), ("Skinned meshes", "SkinnedMeshCount", "skinnedMeshCount"),
                ("Meshes", "MeshCount", "meshCount"), ("Material slots", "MaterialCount", "materialCount"),
                ("Texture memory", "TextureMegabytes", "textureMegabytes"), ("Bounds", "AABB", "aabb"),
                ("Animators", "AnimatorCount", "animatorCount"), ("Bones", "BoneCount", "boneCount"),
                ("PhysBone components", "PhysBoneComponentCount", "physBone.componentCount"),
                ("PhysBone transforms", "PhysBoneTransformCount", "physBone.transformCount"),
                ("PhysBone colliders", "PhysBoneColliderCount", "physBone.colliderCount"),
                ("PhysBone collision checks", "PhysBoneCollisionCheckCount", "physBone.collisionCheckCount"),
                ("Non-local contacts", "ContactCount", "contactCount"), ("Constraints", "ConstraintsCount", "constraintsCount"),
                ("Constraint depth", "ConstraintDepth", "constraintDepth"), ("Particle systems", "ParticleSystemCount", "particleSystemCount"),
                ("Particles", "ParticleTotalCount", "particleTotalCount"), ("Lights", "LightCount", "lightCount"),
                ("Audio sources", "AudioSourceCount", "audioSourceCount"), ("Physics colliders", "PhysicsColliderCount", "physicsColliderCount"),
                ("Rigidbodies", "PhysicsRigidbodyCount", "physicsRigidbodyCount"), ("Cloth", "ClothCount", "clothCount"),
                ("Cloth vertices", "ClothMaxVertices", "clothMaxVertices"),
                ("Particle mesh polygons", "ParticleMaxMeshPolyCount", "particleMaxMeshPolyCount"),
                ("Particle trails", "ParticleTrailsEnabled", "particleTrailsEnabled"),
                ("Particle collision", "ParticleCollisionEnabled", "particleCollisionEnabled"),
                ("Trail renderers", "TrailRendererCount", "trailRendererCount"), ("Line renderers", "LineRendererCount", "lineRendererCount") };
            foreach (var definition in definitions)
            {
                if (!Enum.TryParse(definition.Item2, out AvatarPerformanceCategory category)) continue;
                object value = Read(stats, definition.Item3);
                string display = Format(value, definition.Item3);
                var limits = new List<string>();
                foreach (var rating in new[] { PerformanceRating.Excellent, PerformanceRating.Good, PerformanceRating.Medium, PerformanceRating.Poor })
                    limits.Add(ImageGalleryLocalization.T(rating.ToString()) + ": " + Format(Read(AvatarPerformanceStats.GetStatLevelForRating(rating, android), definition.Item3), definition.Item3));
                object before = baseline == null ? null : Read(baseline, definition.Item3);
                string added = showContribution ? Contribution(value, before, definition.Item3) : null;
                report.Rows.Add(new Row { Label = definition.Item1, Value = display, Added = added, Available = value != null, Rating = stats.GetPerformanceRatingForCategory(category),
                    Contributes = !showContribution || Differs(value, before), Help = (android ? "Android" : "PC") + " · " + string.Join(" · ", limits) });
            }
            report.Rows.Sort((a, b) => { int rank = b.Rating.CompareTo(a.Rating); return rank != 0 ? rank : string.CompareOrdinal(a.Label, b.Label); });
            return report;
        }
        private static object Read(object instance, string path)
        {
            foreach (var part in path.Split('.'))
            {
                if (instance == null) return null;
                var type = instance.GetType();
                instance = type.GetField(part)?.GetValue(instance) ?? type.GetProperty(part)?.GetValue(instance);
            }
            return instance;
        }
        private static string Format(object value, string field) => value == null ? ImageGalleryLocalization.T("Unavailable") :
            field == "textureMegabytes" ? Convert.ToDouble(value).ToString("0.##", CultureInfo.CurrentCulture) + " MiB" :
            value is Bounds bounds ? bounds.size.ToString("F2") + " m" : value is bool flag ? ImageGalleryLocalization.T(flag ? "Enabled" : "Disabled") : Convert.ToString(value, CultureInfo.CurrentCulture);

        private static string Contribution(object value, object baseline, string field)
        {
            if (value == null || value is Bounds || value is bool) return null;
            double difference = Convert.ToDouble(value) - (baseline == null ? 0 : Convert.ToDouble(baseline));
            string amount = Math.Abs(difference).ToString(field == "textureMegabytes" ? "0.###" : "0", CultureInfo.CurrentCulture);
            return (difference < 0 ? "−" : "+") + amount + (field == "textureMegabytes" ? " MiB" : "");
        }

        // Whether the gallery changes this metric: against the baseline, or from zero when measured alone.
        private static bool Differs(object value, object baseline)
        {
            if (value == null) return false;
            if (value is bool flag) return baseline == null ? flag : !flag.Equals(baseline);
            if (value is Bounds bounds) return baseline == null ? bounds.size != Vector3.zero : !bounds.Equals(baseline);
            return Math.Abs(Convert.ToDouble(value) - (baseline == null ? 0 : Convert.ToDouble(baseline))) > 1e-6;
        }

        private static void MeasureTextures(GameObject root, AvatarPerformanceStats stats, bool android, ref bool complete)
        {
            long bytes = 0;
            foreach (var texture in EditorUtility.CollectDependencies(new UnityEngine.Object[] { root }).OfType<Texture>().Distinct())
                bytes += TextureBytes(texture, android, ref complete);
            stats.textureMegabytes = bytes / (1024f * 1024f);
        }

        internal const string SkippedPlatform = "A gallery on this avatar was not built for this platform; it is estimated with its current materials.";
        internal static ImageGalleryPerformance Existing(GameObject root, bool android, bool wholeAvatar, GameObject gallery = null)
        {
            var clone = UnityEngine.Object.Instantiate(root);
            clone.hideFlags = HideFlags.HideAndDontSave;
            try
            {
                int skipped = ImageGalleryPlatformPlugin.Apply(clone, android, true);
                foreach (var transform in clone.GetComponentsInChildren<Transform>(true).Reverse())
                    if (transform != null && transform.CompareTag("EditorOnly")) UnityEngine.Object.DestroyImmediate(transform.gameObject);
                var stats = Calculate(clone, android);
                bool complete = true;
                MeasureTextures(clone, stats, android, ref complete);
                AvatarPerformanceStats baseline = null;
                if (wholeAvatar && gallery != null && gallery != root && gallery.transform.IsChildOf(root.transform))
                {
                    // Match by sibling indices, since two installed galleries can have the same name.
                    // EditorOnly removal can alter indices, so use the original hierarchy before stripping it.
                    var baselineRoot = UnityEngine.Object.Instantiate(root);
                    baselineRoot.hideFlags = HideFlags.HideAndDontSave;
                    try
                    {
                        var indices = new Stack<int>();
                        for (var t = gallery.transform; t != root.transform; t = t.parent) indices.Push(t.GetSiblingIndex());
                        var removed = baselineRoot.transform;
                        while (indices.Count > 0) removed = removed.GetChild(indices.Pop());
                        UnityEngine.Object.DestroyImmediate(removed.gameObject);
                        ImageGalleryPlatformPlugin.Apply(baselineRoot, android, true);
                        foreach (var t in baselineRoot.GetComponentsInChildren<Transform>(true).Reverse())
                            if (t != null && t.CompareTag("EditorOnly")) UnityEngine.Object.DestroyImmediate(t.gameObject);
                        baseline = Calculate(baselineRoot, android);
                        MeasureTextures(baselineRoot, baseline, android, ref complete);
                    }
                    finally { UnityEngine.Object.DestroyImmediate(baselineRoot); }
                }
                var report = FromStats(stats, android, true, wholeAvatar ? "Whole-avatar estimate" : "Gallery only", baseline, !wholeAvatar || baseline != null);
                report.Details = ImageGalleryLocalization.T("Estimates include hidden components. Only an SDK build can verify the final avatar and download size.");
                if (!complete) report.Details += "\n" + ImageGalleryLocalization.T("Some texture formats are unavailable; texture memory is a partial estimate.");
                if (skipped > 0) report.Details += "\n" + ImageGalleryLocalization.T(SkippedPlatform);
                return report;
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }

        internal static ImageGalleryPerformance Estimate(string folder, ImageGalleryBuildOptions options, GameObject avatar, bool android)
        {
            var manifest = ManifestData.Read(folder);
            GameObject gallery = null, clone = null;
            var temporaryMaterials = new List<Material>();
            var textureSet = new HashSet<Texture>();
            AvatarPerformanceStats baseline = null;
            int skipped = 0;
            try
            {
                gallery = UnityEngine.Object.Instantiate(ImageGalleryAssets.Template());
                gallery.hideFlags = HideFlags.HideAndDontSave;
                if (avatar != null)
                {
                    clone = UnityEngine.Object.Instantiate(ImageGalleryPlacement.Resolve(avatar).gameObject);
                    clone.hideFlags = HideFlags.HideAndDontSave;
                    skipped = ImageGalleryPlatformPlugin.Apply(clone, android, true);
                    foreach (var transform in clone.GetComponentsInChildren<Transform>(true).Reverse())
                        if (transform != null && transform.CompareTag("EditorOnly")) UnityEngine.Object.DestroyImmediate(transform.gameObject);
                    foreach (var texture in EditorUtility.CollectDependencies(new UnityEngine.Object[] { clone }).OfType<Texture>()) textureSet.Add(texture);
                    baseline = Calculate(clone, android);
                    bool baselineComplete = true;
                    MeasureTextures(clone, baseline, android, ref baselineComplete);
                    gallery.transform.SetParent(clone.transform, false);
                }
                else clone = gallery;
                foreach (var transform in clone.GetComponentsInChildren<Transform>(true).Reverse())
                    if (transform != null && transform.CompareTag("EditorOnly")) UnityEngine.Object.DestroyImmediate(transform.gameObject);
                if (!options.AddSideContacts)
                {
                    foreach (var path in new[] { ImageGalleryAnimator.LeftBone, ImageGalleryAnimator.RightBone })
                        if (gallery.transform.Find(path) != null) UnityEngine.Object.DestroyImmediate(gallery.transform.Find(path).gameObject);
                }
                else
                    foreach (var receiver in gallery.GetComponentsInChildren<VRC.SDK3.Dynamics.Contact.Components.VRCContactReceiver>(true)) receiver.localOnly = true;
                if (options.RemovePhysBone)
                    UnityEngine.Object.DestroyImmediate(gallery.transform.Find("MainViewerRoot/MainViewerArmature/Bone1").GetComponent<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>());
                if (options.NoHandConstraint) ImageGalleryGenerator.RemoveHandConstraint(gallery);
                ImageGalleryGenerator.ConfigureResizePhysics(gallery);
                var grid = gallery.transform.Find(ImageGalleryGenerator.GridViewPath);
                if (!options.AddGrid) UnityEngine.Object.DestroyImmediate(gallery.transform.Find("GridViewRoot").gameObject);
                else
                    for (int a = 0; a < manifest.atlases.Count; a++)
                    {
                        var cell = GameObject.CreatePrimitive(PrimitiveType.Quad); cell.transform.SetParent(grid, false);
                        UnityEngine.Object.DestroyImmediate(cell.GetComponent<Collider>());
                        int columns = Mathf.CeilToInt(Mathf.Sqrt(manifest.atlases.Count));
                        cell.transform.localPosition = new Vector3((a % columns - (columns - 1) / 2f) * 1.1f, -(a / columns) * 1.1f, 0);
                    }
                var atlases = manifest.atlases.Select(a => AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + a.file)).Where(t => t != null).Distinct().ToArray();
                bool alpha = !android && manifest.background_mode == "transparent";
                var material = ImageGalleryMaterials.Create(options, alpha, android); temporaryMaterials.Add(material);
                // No shader optimization or asset writes during estimation.
                if (material.shader.name.StartsWith("Hidden/Locked/", StringComparison.Ordinal)) material.shader = ImageGalleryMaterials.OriginalShader(material);
                ImageGalleryMaterials.Configure(material, alpha, atlases.FirstOrDefault(), Vector2.zero, Vector2.one, !android && options.Shader == ImageGalleryShader.CopyMaterial);
                foreach (var renderer in gallery.GetComponentsInChildren<Renderer>(true)) renderer.sharedMaterial = material;
                foreach (var texture in EditorUtility.CollectDependencies(new UnityEngine.Object[] { material }).OfType<Texture>().Where(t => !atlases.Contains(t))) textureSet.Add(texture);
                foreach (var icon in gallery.GetComponentsInChildren<nadena.dev.modular_avatar.core.ModularAvatarMenuItem>(true)
                    .Select(m => m.Control?.icon).Where(t => t != null)) textureSet.Add(icon);
                var stats = Calculate(clone, android);
                bool completeMemory = true;
                long bytes = 0;
                foreach (var texture in textureSet.Where(t => !atlases.Contains(t) || android)) bytes += TextureBytes(texture, android, ref completeMemory);
                foreach (var atlas in atlases)
                    bytes += android ? Blocks(AndroidDimensions(atlas, options.AndroidMaxSize).x, AndroidDimensions(atlas, options.AndroidMaxSize).y, 6, 6, 16, false) : TextureBytes(atlas, false, ref completeMemory);
                // 128px generated image/page icons, including Android defaults; counts are estimates until imported.
                bytes += (manifest.ImageCount + (manifest.ImageCount > 7 ? Math.Min(atlases.Length, (manifest.ImageCount + 7) / 8) : 0)) * 128L * 128;
                stats.textureMegabytes = bytes / (1024f * 1024f);
                var report = FromStats(stats, android, true, avatar != null ? "Whole-avatar estimate" : "Gallery only", baseline, true);
                report.Details = ImageGalleryLocalization.F("{0} images · {1} atlases · {2} × {2}", manifest.ImageCount, atlases.Length,
                    android ? Math.Min(manifest.atlas_size, options.AndroidMaxSize) : manifest.atlas_size) + "\n" +
                    ImageGalleryLocalization.F("Base: 1 mesh · Grid: +{0} meshes · Controls: +{1} meshes, +{2} local contacts", options.AddGrid ? manifest.atlases.Count : 0, options.AddSideContacts ? 2 : 0, options.AddSideContacts ? 2 : 0) + "\n" +
                    ImageGalleryLocalization.F("Materials: {0} assets · Shader passes: {1} · Synced parameters: {2} bits", manifest.ImageCount + (options.AddGrid ? manifest.atlases.Count : 0), material.passCount, 18 + (options.AddGrid ? 1 : 0) - (options.NoHandConstraint ? 1 : 0)) + "\n" +
                    ImageGalleryLocalization.T(android ? "Android atlases: ASTC 6×6, opaque." : alpha ? "Transparent materials can have sorting issues and overdraw." : "Opaque materials write depth.");
                report.Details += "\n" + ImageGalleryLocalization.T("Texture formats") + ": " + (android ? "ASTC 6×6" : string.Join(", ", atlases.Select(t => TextureFormatName(t, false)).Distinct()));
                if (!completeMemory) report.Details += "\n" + ImageGalleryLocalization.T("Some texture formats are unavailable; texture memory is a partial estimate.");
                if (skipped > 0) report.Details += "\n" + ImageGalleryLocalization.T(SkippedPlatform);
                return report;
            }
            finally
            {
                // The template instance is only inside the clone once parented; an earlier failure must not leave it in the scene.
                if (gallery != null && (clone == null || clone == gallery || !gallery.transform.IsChildOf(clone.transform))) UnityEngine.Object.DestroyImmediate(gallery);
                if (clone != null) UnityEngine.Object.DestroyImmediate(clone);
                foreach (var material in temporaryMaterials) UnityEngine.Object.DestroyImmediate(material);
            }
        }

        private static Vector2Int AndroidDimensions(Texture2D texture, int max)
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
            if (importer == null) return new Vector2Int(Math.Min(texture.width, max), Math.Min(texture.height, max));
            importer.GetSourceTextureWidthAndHeight(out int width, out int height);
            return new Vector2Int(Math.Min(width, max), Math.Min(height, max));
        }

        private static string TextureFormatName(Texture texture, bool android)
        {
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
            if (importer == null) return ImageGalleryLocalization.T("Unavailable");
            string platform = android ? "Android" : "Standalone";
            var settings = importer.GetPlatformTextureSettings(platform);
            return (settings.overridden && settings.format != TextureImporterFormat.Automatic ? settings.format : importer.GetAutomaticFormat(platform)).ToString();
        }

        internal static long TextureBytes(Texture texture, bool android, ref bool complete)
        {
            if (texture == null) return 0;
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture)) as TextureImporter;
            if (importer == null) { complete = false; return UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture); }
            string platform = android ? "Android" : "Standalone";
            var settings = importer.GetPlatformTextureSettings(platform);
            int max = settings.overridden ? settings.maxTextureSize : importer.maxTextureSize;
            importer.GetSourceTextureWidthAndHeight(out int sourceWidth, out int sourceHeight);
            float ratio = Math.Min(1f, max / (float)Math.Max(sourceWidth, sourceHeight));
            int w = Math.Max(1, Mathf.RoundToInt(sourceWidth * ratio)), h = Math.Max(1, Mathf.RoundToInt(sourceHeight * ratio));
            string format = (settings.overridden && settings.format != TextureImporterFormat.Automatic ? settings.format : importer.GetAutomaticFormat(platform)).ToString();
            if (format.StartsWith("ASTC_", StringComparison.Ordinal))
            {
                string dimensions = format.Substring(5); var parts = dimensions.Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y)) return Blocks(w, h, x, y, 16, importer.mipmapEnabled);
            }
            if (format == "DXT1" || format == "DXT1Crunched" || format == "ETC_RGB4" || format == "ETC2_RGB4" || format == "BC4") return Blocks(w, h, 4, 4, 8, importer.mipmapEnabled);
            if (format == "DXT5" || format == "DXT5Crunched" || format == "ETC2_RGBA8" || format == "BC7" || format == "BC5" || format == "BC6H") return Blocks(w, h, 4, 4, 16, importer.mipmapEnabled);
            int bpp = format == "RGB24" ? 3 : format == "RGBA32" || format == "ARGB32" ? 4 : format == "Alpha8" || format == "R8" ? 1 : format == "RGB16" || format == "RGBA16" ? 2 : 0;
            if (bpp > 0) return Blocks(w, h, 1, 1, bpp, importer.mipmapEnabled);
            complete = false; return UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture);
        }
        internal static long Blocks(int width, int height, int blockWidth, int blockHeight, int bytes, bool mipmaps)
        {
            long total = 0;
            do
            {
                total += ((width + blockWidth - 1L) / blockWidth) * ((height + blockHeight - 1L) / blockHeight) * bytes;
                if (!mipmaps || width == 1 && height == 1) break;
                width = Math.Max(1, width / 2); height = Math.Max(1, height / 2);
            } while (true);
            return total;
        }
    }
}
#endif
