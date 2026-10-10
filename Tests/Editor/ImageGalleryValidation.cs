/*
 * ImageGallery — Explicit isolated-project integration checks.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Avatars.ScriptableObjects;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;
using nadena.dev.modular_avatar.core;

namespace ImageGalleryTools
{
    // Explicit batch entry point. Never runs automatically in an artist's project.
    public static partial class ImageGalleryValidation
    {
        private static readonly List<string> checks = new List<string>();
        private static string TestRoot = "Assets/ImageGalleryValidation";
        private static void Check(bool condition, string description)
        {
            if (!condition) throw new Exception("Validation failed: " + description);
            checks.Add(description);
        }
        private static void Throws(Action action, string description)
        {
            bool threw = false;
            try { action(); } catch (Exception) { threw = true; }
            Check(threw, description);
        }
        public static async void Run()
        {
            // Protect the user's project from accidentally running batch fixtures there.
            if (!Application.isBatchMode || !Directory.Exists("ProjectSettings") ||
                !File.Exists("ImageGalleryValidationProject.marker"))
                throw new InvalidOperationException("Run this check only in the isolated ImageGallery validation project.");
            int result = 0;
            try
            {
                if (Directory.Exists(TestRoot)) AssetDatabase.DeleteAsset(TestRoot);
                Directory.CreateDirectory(TestRoot);
                AssetDatabase.Refresh();
                while (EditorApplication.isUpdating || EditorApplication.isCompiling) await Task.Delay(100);
                ValidateLayout();
                ValidateTranslations();
                await ValidatePacking();
                foreach (int count in new[] { 1, 2, 8, 9, 255 }) ValidateBuild(count);
                ValidateRejection();
                ValidatePlacement();
                ValidateFeatures();
                ValidateMergedGalleries();
                Check(ImageGalleryUI.Icon(true) != null && ImageGalleryUI.Icon(false) != null, "SDK status icons load");
            }
            catch (Exception e) { checks.Add("FAILED: " + e); Debug.LogException(e); result = 1; }
            finally
            {
                File.WriteAllLines("ImageGallery-validation-results.txt", checks);
                Debug.Log("ImageGallery validation: " + checks.Count + " checks; exit " + result);
                EditorApplication.Exit(result);
            }
        }
        private static void ValidateLayout()
        {
            foreach (int capacity in ImageGalleryAtlasLayout.Capacities)
                foreach (int size in new[] { 512, 1024, 2048, 4096, 8192 })
                {
                    var cells = Enumerable.Range(0, capacity).Select(i => ImageGalleryAtlasLayout.Cell(size, i, capacity)).ToArray();
                    Check(cells.All(c => c.x >= 0 && c.y >= 0 && c.xMax <= size && c.yMax <= size), "Cells fit " + size + "/" + capacity);
                    Check(!cells.Where((a, i) => cells.Skip(i + 1).Any(b => a.Overlaps(b))).Any(), "Cells do not overlap " + size + "/" + capacity);
                }
            Check(ImageGalleryAtlasLayout.Cell(4096, 0, 16).width == 1024, "4096/16 gives 1024-pixel cells");
            var estimate = new ImageGalleryAtlasEstimate(125, 2048, 4, ImageGalleryAtlasBuilder.Compression.Compressed, ImageGalleryAtlasBuilder.Background.Transparent);
            Check(estimate.AtlasCount == 32 && estimate.UnusedSlots == 3 && estimate.MemoryTotal == 32L * 2048 * 2048, "125-image atlas count, waste and DXT5 memory");
            Check(new ImageGalleryAtlasEstimate(0, 2048, 4, ImageGalleryAtlasBuilder.Compression.Compressed, ImageGalleryAtlasBuilder.Background.Transparent).MemoryTotal == 0, "Empty memory estimate");
            foreach (var rating in new[] { PerformanceRating.Excellent, PerformanceRating.Good, PerformanceRating.Medium, PerformanceRating.Poor })
            {
                var level = AvatarPerformanceStats.GetStatLevelForRating(rating, false);
                var stats = new AvatarPerformanceStats(false) { textureMegabytes = level.textureMegabytes };
                stats.CalculateAllPerformanceRatings(false);
                Check(stats.GetPerformanceRatingForCategory(AvatarPerformanceCategory.TextureMegabytes) == rating, "SDK rating threshold " + rating);
            }
            Check(estimate.Rating() == PerformanceRating.Poor, "Estimate uses SDK texture category");
        }
        private static void ValidateTranslations()
        {
            foreach (var key in ImageGalleryLocalization.Translations.Keys)
            {
                Check(ImageGalleryCjkLocalization.Translations.ContainsKey(key), "Translation parity: " + key);
                var a = ImageGalleryLocalization.Translations[key];
                var b = ImageGalleryCjkLocalization.Translations[key];
                Check(new[] { a.ja, a.ru, b.ko, b.hans, b.hant }.All(s => !string.IsNullOrWhiteSpace(s)), "Translations populated: " + key);
            }
        }
        private static async Task ValidatePacking()
        {
            string input = TestRoot + "/Sources";
            Directory.CreateDirectory(input);
            for (int i = 0; i < 5; i++)
            {
                var image = new Texture2D(32, 16);
                image.SetPixels(Enumerable.Repeat(i % 2 == 0 ? Color.red : Color.blue, 512).ToArray());
                image.Apply();
                File.WriteAllBytes(input + "/" + i + ".png", image.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(image);
            }
            string output = TestRoot + "/Packed";
            var manifest = await ImageGalleryAtlasBuilder.BuildAsync(input, output, ImageGalleryAtlasBuilder.Background.Transparent,
                ImageGalleryAtlasBuilder.SortBy.Name, false, CancellationToken.None, atlasSize: 512, useGpu: false, ownerDisplayName: "Bob");
            Check(manifest.ImageCount == 5 && manifest.atlases.Count == 2, "CPU pack publishes five images in two atlases");
            var loaded = ManifestData.Read(output);
            Check(loaded.owner_display_name == "Bob" && DateTime.TryParse(loaded.created_utc, out _), "Manifest owner and creation date round trip");
            Check(loaded.schema_version == ManifestData.CurrentVersion, "Versioned manifest");
            var cancelled = new CancellationTokenSource();
            cancelled.Cancel();
            bool threw = false;
            try { await ImageGalleryAtlasBuilder.BuildAsync(input, TestRoot + "/Cancelled", ImageGalleryAtlasBuilder.Background.Transparent,
                ImageGalleryAtlasBuilder.SortBy.Name, false, cancelled.Token, atlasSize: 512, useGpu: false); }
            catch (OperationCanceledException) { threw = true; }
            Check(threw && !Directory.Exists(TestRoot + "/Cancelled"), "Cancelled packing publishes no output");
            cancelled.Dispose();
            AssetDatabase.Refresh();
        }
        private static string Fixture(int count)
        {
            string folder = TestRoot + "/Images " + count;
            Directory.CreateDirectory(folder);
            File.Copy(TestRoot + "/Sources/0.png", folder + "/atlas.png", true);
            var manifest = new ManifestData
            {
                schema_version = ManifestData.CurrentVersion, created_utc = DateTime.UtcNow.ToString("O"),
                owner_display_name = "Bob", atlas_size = 512, cell_size = 128, slots_per_atlas = 16,
                texture_compression = "compressed", background_mode = "transparent", compression_quality = 50,
                atlases = new List<AtlasInfo>()
            };
            for (int offset = 0; offset < count; offset += 16)
                manifest.atlases.Add(new AtlasInfo { file = "atlas.png", slots = Enumerable.Range(0, Math.Min(16, count - offset))
                    .Select(i => new SlotInfo { index = i, source = "photo" + (offset + i) }).ToList() });
            File.WriteAllText(folder + "/manifest.json", JsonUtility.ToJson(manifest));
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            AssetDatabase.ImportAsset(folder + "/atlas.png", ImportAssetOptions.ForceSynchronousImport);
            return folder;
        }
        private static void ValidateBuild(int count)
        {
            string source = Fixture(count), output = TestRoot + "/Build " + count;
            var gallery = ImageGalleryGenerator.Build(source, output,
                new ImageGalleryBuildOptions { AddGrid = count == 9, DetachFromChest = count == 9, MenuName = count == 1 ? "" : "Holiday photos" });
            try
            {
                Check(gallery.name == Path.GetFileName(source), "Root named after atlas folder: " + count);
                Check(gallery.GetComponent<ModularAvatarMenuItem>().label == (count == 1 ? "Gallery" : "Holiday photos"), "Custom menu label with Gallery fallback: " + count);
                var viewer = gallery.transform.Find(ImageGalleryGenerator.MainViewerPath);
                Check(viewer.GetComponent<MeshRenderer>() != null && viewer.GetComponent<SkinnedMeshRenderer>() == null, "Regular renderer: " + count);
                Check(!viewer.gameObject.activeSelf, "Viewer saved hidden: " + count);
                Check(Mathf.Approximately(viewer.localScale.x, .33f), "Default mesh scale: " + count);
                Check(viewer.GetComponent<MeshRenderer>().sharedMaterial.mainTexture != null, "Atlas replaces default material: " + count);
                var preview = gallery.transform.Find(ImageGalleryGenerator.PositionPreviewPath);
                Check(preview != null && preview.parent.CompareTag("EditorOnly") && preview.gameObject.activeInHierarchy,
                    "EditorOnly positioning preview stays visible: " + count);
                Check(preview.GetComponent<MeshRenderer>().sharedMaterial == viewer.GetComponent<MeshRenderer>().sharedMaterial,
                    "Positioning preview uses first image including atlas UVs: " + count);
                Check(Mathf.Approximately(preview.localScale.x, viewer.localScale.x), "Preview matches initial viewer scale: " + count);
                Check((gallery.transform.Find("GridViewRoot") != null) == (count == 9), "Grid option: " + count);
                Check((gallery.transform.Find("MainViewerRoot/DefaultPosition").GetComponent<ModularAvatarBoneProxy>() == null) == (count == 9), "Chest proxy option: " + count);
                var parameters = gallery.GetComponent<ModularAvatarParameters>().parameters;
                // The contacts switch is the only saved one: it is a local preference, not gallery state.
                Check(parameters.All(p => p.internalParameter && p.nameOrPrefix.StartsWith("ImageGallery_") && (!p.saved || p.nameOrPrefix == ImageGalleryAnimator.Contacts)),
                    "Independent, unsaved ImageGallery parameters: " + count);
                var controller = (AnimatorController)gallery.GetComponent<ModularAvatarMergeAnimator>().animator;
                var visibility = controller.layers.First(l => l.name == "Hide").stateMachine;
                Check(visibility.defaultState.name == "Hidden", "Animator defaults hidden: " + count);
                var hidden = (AnimationClip)visibility.defaultState.motion;
                var shown = (AnimationClip)visibility.states.First(s => s.state.name == "Shown").state.motion;
                var arrow = gallery.transform.Find(ImageGalleryAnimator.LeftRenderer).gameObject;
                Check(arrow.activeSelf, "Arrows saved visible for positioning: " + count);
                shown.SampleAnimation(gallery, 0);
                Check(viewer.gameObject.activeSelf && arrow.activeSelf, "Show animation: " + count);
                hidden.SampleAnimation(gallery, 0);
                Check(!viewer.gameObject.activeSelf && !arrow.activeSelf, "Hide animation: " + count);
                var resize = (BlendTree)controller.layers.First(l => l.name == "Resize").stateMachine.defaultState.motion;
                ((AnimationClip)resize.children[0].motion).SampleAnimation(gallery, 0);
                Check(Mathf.Approximately(viewer.localScale.x, .1f), "Minimum scale: " + count);
                ((AnimationClip)resize.children[1].motion).SampleAnimation(gallery, 0);
                Check(Mathf.Approximately(viewer.localScale.x, 1f), "Maximum scale: " + count);
                var photos = gallery.GetComponentsInChildren<ModularAvatarMenuItem>(true).Where(m => m.name.StartsWith("MI_Photo_")).ToArray();
                Check(photos.Length == count && photos.Select(p => p.Control.value).OrderBy(v => v).SequenceEqual(Enumerable.Range(1, count).Select(i => (float)i)), "All image selections 1..N: " + count);
                Check(photos.All(p => p.Control.type == VRCExpressionsMenu.Control.ControlType.Toggle &&
                    p.Control.parameter.name == "ImageGallery_ImageIndex"), "Image controls remain selection toggles: " + count);
                var hideControl = gallery.transform.Find("Setting/HideViewer").GetComponent<ModularAvatarMenuItem>().Control;
                Check(hideControl.type == VRCExpressionsMenu.Control.ControlType.Toggle &&
                    hideControl.parameter.name == "ImageGallery_Hidden" && hideControl.value == 1,
                    "Hide toggle is independent of image selection: " + count);
                var hideParameter = parameters.Single(p => p.nameOrPrefix == "ImageGallery_Hidden");
                Check(hideParameter.syncType == ParameterSyncType.Bool && !hideParameter.localOnly &&
                    hideParameter.hasExplicitDefaultValue && hideParameter.defaultValue == 0,
                    "Visibility is synced and defaults off: " + count);
                ValidateVisibility(gallery, controller, count);
                if (count >= 8) Check(gallery.GetComponentsInChildren<ModularAvatarMenuItem>(true).Any(m => m.label == "1–8"), "Numbered page range: " + count);
                Check(File.Exists(output + "/" + gallery.name + ".prefab"), "Prefab saved: " + count);
            }
            finally { UnityEngine.Object.DestroyImmediate(gallery); }
        }
        private static void ValidateVisibility(GameObject gallery, AnimatorController controller, int count)
        {
            var viewer = gallery.transform.Find(ImageGalleryGenerator.MainViewerPath).gameObject;
            var renderer = viewer.GetComponent<MeshRenderer>();
            var animator = gallery.GetComponent<Animator>();
            if (animator == null) animator = gallery.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var graph = PlayableGraph.Create("ImageGallery visibility regression");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            try
            {
                var playable = AnimatorControllerPlayable.Create(graph, controller);
                AnimationPlayableOutput.Create(graph, "Gallery", animator).SetSourcePlayable(playable);
                graph.Play();
                void Tick() { for (int frame = 0; frame < 3; frame++) graph.Evaluate(1f / 60f); }
                Tick();
                Check(!viewer.activeSelf, "Animator evaluation starts hidden: " + count);
                playable.SetInteger("ImageGallery_ImageIndex", count);
                Tick();
                var selectedMaterial = renderer.sharedMaterial;
                Check(viewer.activeSelf && selectedMaterial.name.EndsWith("_V_" + (count - 1).ToString("000")),
                    "Selecting an image reveals its material: " + count);
                for (int cycle = 0; cycle < 2; cycle++)
                {
                    playable.SetBool("ImageGallery_Hidden", true);
                    Tick();
                    Check(!viewer.activeSelf && playable.GetInteger("ImageGallery_ImageIndex") == count &&
                        renderer.sharedMaterial == selectedMaterial, "Hide preserves selection and material: " + count + "/" + cycle);
                    playable.SetBool("ImageGallery_Hidden", false);
                    Tick();
                    Check(viewer.activeSelf && renderer.sharedMaterial == selectedMaterial,
                        "Unhide restores the same image: " + count + "/" + cycle);
                }
                playable.SetBool("ImageGallery_Hidden", true);
                playable.SetInteger("ImageGallery_ImageIndex", 1);
                Tick();
                Check(!viewer.activeSelf && renderer.sharedMaterial.name.EndsWith("_V_000"),
                    "Changing image while hidden keeps viewer hidden: " + count);
                playable.SetBool("ImageGallery_Hidden", false);
                Tick();
                Check(viewer.activeSelf && renderer.sharedMaterial.name.EndsWith("_V_000"),
                    "Unhide displays updated selection: " + count);
                playable.SetInteger("ImageGallery_ImageIndex", 0);
                Tick();
                Check(!viewer.activeSelf, "Toggling the selected image off hides viewer: " + count);
                playable.SetBool("ImageGallery_Hidden", true);
                Tick();
                playable.SetBool("ImageGallery_Hidden", false);
                Tick();
                Check(!viewer.activeSelf, "Toggling hide without a selection does not reveal stale material: " + count);
                playable.SetInteger("ImageGallery_ImageIndex", 1);
                Tick();
                Check(viewer.activeSelf && renderer.sharedMaterial.name.EndsWith("_V_000"),
                    "Toggling the same image on again reveals it: " + count);
            }
            finally { graph.Destroy(); }
        }
        private static void ValidateRejection()
        {
            string source = Fixture(256);
            Throws(() => ImageGalleryGenerator.Build(source, TestRoot + "/TooMany", new ImageGalleryBuildOptions()), "Reject 256 images");
            Check(!Directory.Exists(TestRoot + "/TooMany"), "Oversized gallery creates no output");
            string invalid = TestRoot + "/Old";
            Directory.CreateDirectory(invalid);
            File.WriteAllText(invalid + "/manifest.json", "{\"atlas_size\":512}");
            Throws(() => ManifestData.Read(invalid), "Reject old manifest schema");
            Throws(() => ImageGalleryGenerator.Build(TestRoot + "/Images 1", TestRoot + "/Build 1", new ImageGalleryBuildOptions()), "Reject output collision");
            var data = ManifestData.Read(TestRoot + "/Images 1");
            data.atlases[0].file = "../outside.png";
            File.WriteAllText(invalid + "/manifest.json", JsonUtility.ToJson(data));
            Throws(() => ManifestData.Read(invalid), "Reject manifest path escape");
        }
        private static void ValidatePlacement()
        {
            var avatar = new GameObject("Test avatar", typeof(Animator), typeof(VRCAvatarDescriptor));
            var gallery = new GameObject("Test gallery");
            try
            {
                Check(ImageGalleryPlacement.Attach(gallery, avatar) == avatar && gallery.transform.parent == avatar.transform, "Scene avatar attachment");
                Undo.PerformUndo();
                Check(gallery == null, "Undo removes placed gallery");
                string path = TestRoot + "/Avatar.prefab";
                var asset = PrefabUtility.SaveAsPrefabAsset(avatar, path);
                byte[] before = File.ReadAllBytes(path);
                gallery = new GameObject("Prefab gallery");
                var instance = ImageGalleryPlacement.Attach(gallery, asset);
                Check(instance != asset && instance.scene.IsValid() && gallery.transform.parent == instance.transform, "Prefab asset creates scene instance");
                Check(File.ReadAllBytes(path).SequenceEqual(before), "Avatar prefab asset unchanged");
                UnityEngine.Object.DestroyImmediate(instance);
                gallery = new GameObject("Standalone");
                Check(ImageGalleryPlacement.Attach(gallery, null) == null && gallery.transform.parent == null, "Standalone gallery placement");
                var invalid = new GameObject("Invalid");
                try { Throws(() => ImageGalleryPlacement.Resolve(invalid), "Missing avatar descriptor rejected"); }
                finally { UnityEngine.Object.DestroyImmediate(invalid); }
            }
            finally
            {
                if (gallery != null) UnityEngine.Object.DestroyImmediate(gallery);
                UnityEngine.Object.DestroyImmediate(avatar);
            }
        }
        private static void ValidateMergedGalleries()
        {
            var avatar = new GameObject("Two galleries", typeof(Animator), typeof(VRCAvatarDescriptor));
            var rig = CreateHumanoidRig(avatar);
            avatar.GetComponent<Animator>().avatar = rig;
            try
            {
                for (int i = 0; i < 2; i++)
                {
                    var gallery = ImageGalleryGenerator.Build(TestRoot + "/Images 1", TestRoot + "/Merged " + i,
                        new ImageGalleryBuildOptions { DetachFromChest = true });
                    gallery.transform.SetParent(avatar.transform, false);
                }
                nadena.dev.ndmf.AvatarProcessor.ProcessAvatar(avatar);
                Check(!avatar.GetComponentsInChildren<Transform>(true).Any(t => t.name == "this is just to help position and is EditorOnly tag. it will be deleted on build"),
                    "Avatar build strips positioning previews");
                var descriptor = avatar.GetComponent<VRCAvatarDescriptor>();
                var parameters = descriptor.expressionParameters.parameters.Where(p => p.name.Contains("ImageGallery_ImageIndex")).ToArray();
                Check(parameters.Length == 2 && parameters[0].name != parameters[1].name, "MA build isolates both gallery selections");
                Check(parameters.All(p => !p.saved && p.defaultValue == 0), "Merged gallery selections start hidden and unsaved");
                var hiddenParameters = descriptor.expressionParameters.parameters.Where(p => p.name.Contains("ImageGallery_Hidden")).ToArray();
                Check(hiddenParameters.Length == 2 && hiddenParameters[0].name != hiddenParameters[1].name,
                    "MA build isolates both gallery visibility toggles");
                Check(hiddenParameters.All(p => p.valueType == VRCExpressionParameters.ValueType.Bool &&
                    p.networkSynced && !p.saved && p.defaultValue == 0), "Merged visibility toggles are synced, unsaved and off by default");
                var controls = avatar.GetComponentsInChildren<Transform>(true).Where(t => t.name == "Bone3.L.001" || t.name == "Bone3.R.001").ToArray();
                Check(controls.Length == 4, "Both merged galleries retain their resize control bones");
                foreach (var control in controls)
                {
                    var physics = control.GetComponentInParent<VRC.SDK3.Dynamics.PhysBone.Components.VRCPhysBone>();
                    Check(physics != null && physics.ignoreTransforms.Any(t => t != null && control.IsChildOf(t)), "Merged controls excluded from PhysBone simulation: " + control.name);
                }
                var fx = (AnimatorController)descriptor.baseAnimationLayers.Single(l => l.type == VRCAvatarDescriptor.AnimLayerType.FX).animatorController;
                var resizeParameters = fx.parameters.Where(p => p.name.Contains(ImageGalleryAnimator.Resize)).Select(p => p.name).ToArray();
                Check(resizeParameters.Length == 2, "Both merged resize parameters survive MA processing");
                var graph = PlayableGraph.Create("Merged resize validation");
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var playable = AnimatorControllerPlayable.Create(graph, fx);
                    avatar.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    AnimationPlayableOutput.Create(graph, "Merged resize", avatar.GetComponent<Animator>()).SetSourcePlayable(playable);
                    graph.Play();
                    foreach (string parameter in resizeParameters) playable.SetFloat(parameter, 1);
                    for (int i = 0; i < 4; i++) graph.Evaluate(.1f);
                    var large = controls.Select(t => t.localPosition).ToArray();
                    foreach (string parameter in resizeParameters) playable.SetFloat(parameter, 0);
                    for (int i = 0; i < 4; i++) graph.Evaluate(.1f);
                    for (int i = 0; i < controls.Length; i++)
                    {
                        Check(Vector3.Distance(large[i], controls[i].localPosition) > .1f, "Merged resize moves arrow toward center: " + controls[i].name);
                        Check(Mathf.Approximately(controls[i].localScale.x, .1f), "Merged resize scales preview and contact branch: " + controls[i].name);
                    }
                }
                finally { graph.Destroy(); }
            }
            finally { UnityEngine.Object.DestroyImmediate(avatar); UnityEngine.Object.DestroyImmediate(rig); }
        }
    }
}
#endif
