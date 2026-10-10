#if UNITY_EDITOR
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Avatars.Components;
using VRC.SDK3.Dynamics.Contact.Components;
using VRC.SDK3.Dynamics.Constraint.Components;
using VRC.SDK3.Dynamics.PhysBone.Components;
using VRC.SDKBase;

namespace ImageGalleryTools
{
    public static partial class ImageGalleryValidation
    {
        public static void RunFeatures()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker")) throw new InvalidOperationException("Isolated validation project required.");
            int result = 0; TestRoot = "Assets/ImageGalleryFeatureValidation";
            try { if (Directory.Exists(TestRoot)) AssetDatabase.DeleteAsset(TestRoot); Directory.CreateDirectory(TestRoot); AssetDatabase.Refresh();
                Directory.CreateDirectory(TestRoot + "/Sources");
                var texture = new Texture2D(64, 64); File.WriteAllBytes(TestRoot + "/Sources/0.png", texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
                ValidateFeatures(); }
            catch (Exception e) { checks.Add("FAILED: " + e); Debug.LogException(e); result = 1; }
            finally { File.WriteAllLines("ImageGallery-feature-results.txt", checks); EditorApplication.Exit(result); }
        }
        private static void ValidateFeatures()
        {
            var defaults = new ImageGalleryBuildOptions();
            Check(defaults.AddSideContacts, "Next / Previous Controls defaults enabled");
            Check(defaults.ImageLabels == ImageGalleryLabelMode.Filenames && !defaults.HideTips && !defaults.NoHandConstraint, "Filename labels, Tips and hand constraint are defaults");
            var automatic = ImageGalleryMaterials.Create(new ImageGalleryBuildOptions(), false, false);
            try
            {
                Check(automatic.shader.name == (ImageGalleryMaterials.Available(ImageGalleryShader.LilToon) ? "lilToon" : "Unlit/Texture"), "Automatic uses optional lilToon or falls back to opaque Unlit");
            }
            finally { UnityEngine.Object.DestroyImmediate(automatic); }
            var help = (System.Collections.Generic.Dictionary<string,string>)typeof(ImageGalleryHelp).GetField("Help", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
            foreach (var key in help.Values.Distinct()) Check(ImageGalleryLocalization.Translations.ContainsKey(key) && ImageGalleryCjkLocalization.Translations.ContainsKey(key), "Localized tooltip: " + key);
            var labels = ImageGalleryLabels.Create(new[] { "日本語.png", "日本語.jpg", "a\u0001.png", new string('長', 40) + ".jpg", new string('長', 40) + ".png" }, ImageGalleryLabelMode.Filenames);
            Check(labels[0] == "日本語" && labels[1] == "日本語 (2)" && labels[2] == "a", "Unicode filenames, extension removal, controls and duplicate suffixes");
            Check(labels.Distinct().Count() == labels.Length && labels.All(l => new StringInfo(l).LengthInTextElements <= 32), "Filename labels are unique within 32 text elements");
            var template = ImageGalleryAssets.Template();
            var installerBefore = template.GetComponent<ModularAvatarMenuInstaller>();
            string templateHash = AssetDatabase.GetAssetDependencyHash(ImageGalleryAnimator.TemplatePath).ToString();
            string source = Fixture(2);
            var options = new ImageGalleryBuildOptions { Target = ImageGalleryTarget.Both, Shader = ImageGalleryShader.Unlit, AddGrid = true };
            var gallery = ImageGalleryGenerator.Build(source, TestRoot + "/Both", options);
            try
            {
                var viewerPhysics = gallery.transform.Find("MainViewerRoot/MainViewerArmature/Bone1").GetComponent<VRCPhysBone>();
                Check(viewerPhysics != null && viewerPhysics.enabled, "Viewer support PhysBone remains enabled");
                foreach (string path in new[] { ImageGalleryAnimator.BoneRoot + "MainViewer", ImageGalleryAnimator.LeftBone, ImageGalleryAnimator.RightBone })
                    Check(viewerPhysics.ignoreTransforms.Contains(gallery.transform.Find(path)), "PhysBone cannot override animated render branch: " + path);
                Check(gallery.GetComponents<ModularAvatarMenuInstaller>().Length == 1 && gallery.GetComponent<ModularAvatarMenuInstaller>().installTargetMenu == installerBefore.installTargetMenu && gallery.GetComponent<ModularAvatarMenuInstaller>().menuToAppend == installerBefore.menuToAppend,
                    "Exactly one authored menu installer and unchanged menu target settings");
                var contactsMenu = gallery.transform.Find(ImageGalleryGenerator.ContactsMenuPath)?.GetComponent<ModularAvatarMenuItem>();
                var contactsParameter = gallery.GetComponent<ModularAvatarParameters>().parameters.SingleOrDefault(p => p.nameOrPrefix == ImageGalleryAnimator.Contacts);
                Check(contactsMenu != null && contactsMenu.Control.parameter.name == ImageGalleryAnimator.Contacts && contactsParameter.nameOrPrefix != null &&
                    contactsParameter.localOnly && contactsParameter.saved && contactsParameter.defaultValue == 0, "Contacts menu kept, bound to a local saved switch that starts enabled");
                Check(new[] { ImageGalleryAnimator.LeftRenderer, ImageGalleryAnimator.RightRenderer }.All(p => gallery.transform.Find(p) != null && gallery.transform.Find(p).gameObject.activeSelf),
                    "Arrows stay in the saved prefab and visible for positioning");
                var tips = gallery.transform.Find(ImageGalleryGenerator.TipsMenuPath);
                Check(tips != null && tips.GetComponentsInChildren<ModularAvatarMenuItem>(true).Count(m => m.transform != tips) == 3, "Authored Syncing Tips submenu kept by default");
                // Check the template labels: the built ones are already translated into the editor language.
                foreach (var tip in template.transform.Find(ImageGalleryGenerator.TipsMenuPath).GetComponentsInChildren<ModularAvatarMenuItem>(true))
                {
                    string text = tip.label.Substring(tip.label.LastIndexOf('>') + 1);
                    Check(ImageGalleryLocalization.Translations.ContainsKey(text) && ImageGalleryCjkLocalization.Translations.ContainsKey(text), "Syncing Tips label translated: " + text);
                }
                var drops = new[] { "Setting/MainViewerWorldFix", "Setting/GridViewWorldFix" }.Select(p => gallery.transform.Find(p)?.GetComponent<ModularAvatarMenuItem>()).ToArray();
                Check(drops.All(d => d != null && !d.isSaved && !d.isDefault && d.isSynced), "World Drop toggles stay synced but start off and are never saved");
                Check(gallery.transform.Find("Setting/HandConstraint") != null && gallery.GetComponent<ModularAvatarParameters>().parameters.Any(p => p.nameOrPrefix == ImageGalleryAnimator.Hand), "Hand constraint added by default");
                var receivers = gallery.GetComponentsInChildren<VRCContactReceiver>(true);
                Check(receivers.Length == 2 && receivers.All(c => c.localOnly && c.allowOthers && c.allowSelf), "Local receivers preserve self and other-player interaction");
                foreach (var receiver in receivers)
                {
                    var original = template.GetComponentsInChildren<VRCContactReceiver>(true).Single(c => c.parameter == receiver.parameter);
                    Check(receiver.collisionTags.SequenceEqual(original.collisionTags), "Authored collision tags retained: " + receiver.parameter);
                }
                var config = gallery.GetComponent<ImageGalleryPlatformSettings>();
                Check(config.PCController != null && config.AndroidController != null, "Both includes separate platform controllers");
                string fingerprint = ImageGalleryVerification.Fingerprint(gallery);
                gallery.SetActive(false);
                Check(ImageGalleryVerification.Fingerprint(gallery) != fingerprint, "Standalone fingerprint tracks active-state changes"); gallery.SetActive(true);
                var controller = (AnimatorController)config.PCController;
                Check(controller.animationClips.All(c => AssetDatabase.GetAssetPath(c).StartsWith(TestRoot + "/Both/PC/")), "All template motions deep copied");
                Check(controller.layers.First(l => l.name == "Grid").stateMachine.anyStateTransitions.Length == 0 &&
                    controller.layers.First(l => l.name == "Hide").stateMachine.anyStateTransitions.Length == 0, "Grid and Hide use direct transitions");
                var photos = controller.layers.First(l => l.name == "PhotoIndex").stateMachine;
                Check(photos.anyStateTransitions.Length == 2 && photos.anyStateTransitions.All(t => t.duration == 0 && !t.canTransitionToSelf), "Discrete arbitrary photo selection remains zero-duration non-self Any State");
                ValidateNavigationPlayback(gallery, controller, 2);
                var hand = controller.layers.First(l => l.name == "Constraint to head or chest").stateMachine;
                var constraint = gallery.transform.Find("MainViewerRoot/WorldPosition").GetComponent<VRCParentConstraint>();
                ((AnimationClip)hand.states.Single(s => s.state.name == "OnHand").state.motion).SampleAnimation(gallery, 0);
                Check(constraint.Sources[0].Weight == 0 && constraint.Sources[1].Weight == 1, "Hand clip keys both VRC source weights");
                ((AnimationClip)hand.states.Single(s => s.state.name == "OnChest").state.motion).SampleAnimation(gallery, 0);
                Check(constraint.Sources[0].Weight == 1 && constraint.Sources[1].Weight == 0, "Chest clip keys both VRC source weights");
                Check(hand.states.All(s => s.state.transitions.All(t => t.hasFixedDuration && Mathf.Approximately(t.duration, .2f))), "Hand transitions crossfade over 0.2 seconds");
                var copy = UnityEngine.Object.Instantiate(gallery);
                try
                {
                    ImageGalleryPlatformPlugin.Apply(copy, true);
                    Check(copy.GetComponent<ImageGalleryPlatformSettings>() == null, "Platform authoring component stripped");
                    var dependencies = EditorUtility.CollectDependencies(new UnityEngine.Object[] { copy });
                    Check(dependencies.OfType<Material>().All(m => m.shader.name == ImageGalleryMaterials.MobileShader), "Android references only mobile materials");
                    Check(!dependencies.Any(o => AssetDatabase.GetAssetPath(o).StartsWith(TestRoot + "/Both/PC/")), "Android excludes PC controller, materials and atlases");
                    foreach (var texture in dependencies.OfType<Texture2D>().Where(t => AssetDatabase.GetAssetPath(t).Contains("/Android/Textures/")))
                    {
                        var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                        Check(importer.GetPlatformTextureSettings("Android").format == TextureImporterFormat.ASTC_6x6 && texture.width <= 1024, "Android atlas ASTC 6x6 and default maximum");
                    }
                }
                finally { UnityEngine.Object.DestroyImmediate(copy); }
                var performance = ImageGalleryPerformance.Estimate(source, options, null, true);
                Check(performance.Partial && performance.Scope == "Gallery only" && performance.Rows.All(r => r.Available), "SDK estimate reports available categories and partial scope");
                Check(performance.Rows.Zip(performance.Rows.Skip(1), (a,b) => a.Rating >= b.Rating).All(x => x), "Performance sorted worst to best");
                Check(performance.Rows.Single(r => r.Label == "Meshes").Added == "+" + performance.Rows.Single(r => r.Label == "Meshes").Value, "Gallery-only performance shows its full contribution");
                Check(performance.Rows.Single(r => r.Label == "Meshes").Contributes && !performance.Rows.Single(r => r.Label == "Lights").Contributes, "Metrics the gallery does not change are hidden");
                var avatar = new GameObject("Contribution test", typeof(VRCAvatarDescriptor));
                try
                {
                    var existingMesh = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    existingMesh.transform.SetParent(avatar.transform, false);
                    UnityEngine.Object.DestroyImmediate(existingMesh.GetComponent<Collider>());
                    var projected = ImageGalleryPerformance.Estimate(source, options, avatar, false);
                    Check(projected.Rows.Single(r => r.Label == "Meshes").Added == "+" + performance.Rows.Single(r => r.Label == "Meshes").Value, "Whole-avatar delta excludes existing avatar meshes");
                    gallery.transform.SetParent(avatar.transform, false);
                    // Share the actual image material to exercise texture deduplication across the baseline.
                    existingMesh.GetComponent<Renderer>().sharedMaterial = gallery.transform.Find(ImageGalleryGenerator.MainViewerPath).GetComponent<Renderer>().sharedMaterial;
                    var installed = ImageGalleryPerformance.Existing(avatar, false, true, gallery);
                    var only = ImageGalleryPerformance.Existing(gallery, false, false);
                    Check(installed.Rows.Single(r => r.Label == "Meshes").Added == only.Rows.Single(r => r.Label == "Meshes").Added, "Installed contribution excludes pre-existing avatar content");
                    Check(installed.Rows.Single(r => r.Label == "Texture memory").Added != only.Rows.Single(r => r.Label == "Texture memory").Added, "Shared atlas memory is excluded from installed contribution");
                    Check(installed.Rows.Single(r => r.Label == "Bounds").Added == null && installed.Rows.Single(r => r.Label == "Particle trails").Added == null, "Non-additive performance fields omit contribution");
                    gallery.transform.SetParent(null, false);
                }
                finally { if (gallery != null) gallery.transform.SetParent(null, false); UnityEngine.Object.DestroyImmediate(avatar); }
            }
            finally { UnityEngine.Object.DestroyImmediate(gallery); }
            Check(templateHash == AssetDatabase.GetAssetDependencyHash(ImageGalleryAnimator.TemplatePath).ToString(), "Template controller and motions unchanged by generation");
            var disabledOptions = new ImageGalleryBuildOptions { AddSideContacts = false, RemovePhysBone = true, NoHandConstraint = true, HideTips = true, Shader = ImageGalleryShader.Unlit };
            var disabled = ImageGalleryGenerator.Build(source, TestRoot + "/NoControls", disabledOptions);
            var leakAvatar = new GameObject("Leak test", typeof(VRCAvatarDescriptor));
            try
            {
                Check(disabled.transform.Find(ImageGalleryAnimator.LeftBone) == null && disabled.transform.Find(ImageGalleryAnimator.RightBone) == null, "Disabled controls remove both branches");
                Check(disabled.transform.Find("MainViewerRoot/MainViewerArmature/Bone1").GetComponent<VRCPhysBone>() == null, "Optional viewer PhysBone removal");
                var ctrl = (AnimatorController)disabled.GetComponent<ModularAvatarMergeAnimator>().animator;
                Check(ctrl.animationClips.SelectMany(AnimationUtility.GetCurveBindings).All(b => !b.path.StartsWith(ImageGalleryAnimator.LeftBone) && !b.path.StartsWith(ImageGalleryAnimator.RightBone)), "Disabled controls omit static side bindings");
                Check(disabled.transform.Find(ImageGalleryGenerator.TipsMenuPath) == null, "Syncing Tips submenu removed when world drop is understood");
                Check(disabled.transform.Find(ImageGalleryGenerator.ContactsMenuPath) == null && !disabled.GetComponent<ModularAvatarParameters>().parameters.Any(p => p.nameOrPrefix == ImageGalleryAnimator.Contacts),
                    "Disabled controls remove the contacts menu");
                Check(disabled.transform.Find("Setting/HandConstraint") == null && !disabled.GetComponent<ModularAvatarParameters>().parameters.Any(p => p.nameOrPrefix == ImageGalleryAnimator.Hand) &&
                    !ctrl.layers.Any(l => l.name == "Constraint to head or chest") && !ctrl.parameters.Any(p => p.name == ImageGalleryAnimator.Hand), "No hand constraint removes its menu, parameter and layer");
                var world = disabled.transform.Find("MainViewerRoot/WorldPosition").GetComponent<VRCParentConstraint>();
                Check(world.Sources[0].Weight == 1 && world.Sources[1].Weight == 0 && disabled.transform.Find("MainViewerRoot/RightHandPosition").GetComponent<ModularAvatarBoneProxy>() == null, "No hand constraint keeps the viewer on the chest");
                // A PC-only gallery estimated for Quest must not leave the template instance in the scene.
                disabled.transform.SetParent(leakAvatar.transform, false);
                int before = Resources.FindObjectsOfTypeAll<GameObject>().Count(g => g.scene.IsValid());
                var crossPlatform = ImageGalleryPerformance.Estimate(source, new ImageGalleryBuildOptions { Target = ImageGalleryTarget.Quest }, leakAvatar, true);
                Check(Resources.FindObjectsOfTypeAll<GameObject>().Count(g => g.scene.IsValid()) == before, "Estimating another platform leaves no objects in the scene");
                Check(crossPlatform.Details.Contains(ImageGalleryLocalization.T(ImageGalleryPerformance.SkippedPlatform)), "Other-platform gallery is estimated with its current materials");
            }
            finally { UnityEngine.Object.DestroyImmediate(disabled); UnityEngine.Object.DestroyImmediate(leakAvatar); }
            var language = nadena.dev.ndmf.localization.LanguagePrefs.Language;
            try
            {
                nadena.dev.ndmf.localization.LanguagePrefs.Language = "ja-JP";
                var translated = ImageGalleryGenerator.Build(source, TestRoot + "/Japanese", new ImageGalleryBuildOptions { Shader = ImageGalleryShader.Unlit });
                try
                {
                    Check(translated.transform.Find("Setting").GetComponent<ModularAvatarMenuItem>().label.EndsWith(">設定") &&
                        translated.transform.Find("Setting/HideViewer").GetComponent<ModularAvatarMenuItem>().label == "画像を隠す", "Menu titles use the editor language");
                    var expected = ImageGalleryLabels.Create(ManifestData.Read(source).atlases.SelectMany(a => a.slots).Where(s => !string.IsNullOrEmpty(s.source)).Select(s => s.source).ToArray(), ImageGalleryLabelMode.Filenames);
                    Check(translated.GetComponentsInChildren<ModularAvatarMenuItem>(true).Where(m => m.name.StartsWith("MI_Photo_")).Select(m => m.label).SequenceEqual(expected), "Image labels use filenames and are not translated");
                }
                finally { UnityEngine.Object.DestroyImmediate(translated); }
            }
            finally { nadena.dev.ndmf.localization.LanguagePrefs.Language = language; }
            ValidateMaterials(source);
        }

        public static void RunWithoutOptionalShaders()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker")) throw new InvalidOperationException("Isolated validation project required.");
            if (ImageGalleryMaterials.Available(ImageGalleryShader.LilToon) || ImageGalleryMaterials.Available(ImageGalleryShader.PoiyomiToon))
                throw new InvalidOperationException("Remove optional shader packages from the isolated project before this check.");
            RunFeatures();
        }

        public static void RunMergeChecks()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker")) throw new InvalidOperationException("Isolated validation project required.");
            int result = 0;
            try
            {
                for (int i = 0; i < 2; i++) AssetDatabase.DeleteAsset(TestRoot + "/Merged " + i);
                ValidateMergedGalleries();
            }
            catch (Exception e) { result = 1; checks.Add("FAILED: " + e); Debug.LogException(e); }
            finally { File.WriteAllLines("ImageGallery-merge-results.txt", checks); EditorApplication.Exit(result); }
        }

        private static Avatar CreateHumanoidRig(GameObject root)
        {
            Transform Bone(string name, Transform parent, Vector3 position)
            {
                var bone = new GameObject(name).transform; bone.SetParent(parent, false); bone.localPosition = position; return bone;
            }
            var hips = Bone("Hips", root.transform, new Vector3(0, 1, 0));
            var spine = Bone("Spine", hips, new Vector3(0, .2f, 0));
            var chest = Bone("Chest", spine, new Vector3(0, .2f, 0));
            var neck = Bone("Neck", chest, new Vector3(0, .15f, 0));
            Bone("Head", neck, new Vector3(0, .15f, 0));
            foreach (var side in new[] { ("Left", -1f), ("Right", 1f) })
            {
                var upperArm = Bone(side.Item1 + "UpperArm", chest, new Vector3(.15f * side.Item2, .1f, 0));
                var lowerArm = Bone(side.Item1 + "LowerArm", upperArm, new Vector3(.3f * side.Item2, 0, 0));
                Bone(side.Item1 + "Hand", lowerArm, new Vector3(.25f * side.Item2, 0, 0));
                var upperLeg = Bone(side.Item1 + "UpperLeg", hips, new Vector3(.1f * side.Item2, -.1f, 0));
                var lowerLeg = Bone(side.Item1 + "LowerLeg", upperLeg, new Vector3(0, -.45f, 0));
                Bone(side.Item1 + "Foot", lowerLeg, new Vector3(0, -.45f, .08f));
            }
            var transforms = root.GetComponentsInChildren<Transform>();
            var description = new HumanDescription
            {
                human = transforms.Where(t => t != root.transform).Select(t => new HumanBone
                {
                    boneName = t.name, humanName = HumanTrait.BoneName[(int)Enum.Parse(typeof(HumanBodyBones), t.name)], limit = new HumanLimit { useDefaultValues = true }
                }).ToArray(),
                skeleton = transforms.Select(t => new SkeletonBone { name = t.name, position = t.localPosition, rotation = t.localRotation, scale = t.localScale }).ToArray(),
                upperArmTwist = .5f, lowerArmTwist = .5f, upperLegTwist = .5f, lowerLegTwist = .5f, armStretch = .05f, legStretch = .05f
            };
            var avatar = AvatarBuilder.BuildHumanAvatar(root, description);
            Check(avatar.isValid && avatar.isHuman, "Valid humanoid rig for authored hand/chest bone proxies");
            return avatar;
        }

        private static void ValidateNavigationPlayback(GameObject gallery, AnimatorController controller, int count)
        {
            var animator = gallery.AddComponent<Animator>();
            var graph = PlayableGraph.Create("Navigation validation"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            try
            {
                var playable = AnimatorControllerPlayable.Create(graph, controller);
                AnimationPlayableOutput.Create(graph, "Navigation", animator).SetSourcePlayable(playable); graph.Play();
                int layer = Array.FindIndex(controller.layers, l => l.name == "Next Previous Controls");
                var states = controller.layers[layer].stateMachine.states.Select(s => s.state).ToArray();
                int last = 0;
                // Unity runs actual transitions. SDK parameter drivers execute in VRChat, so reproduce only their documented Set/Add effects on state entry.
                void Tick(int frames = 12)
                {
                    for (int i = 0; i < frames; i++)
                    {
                        graph.Evaluate(1f / 60);
                        int hash = playable.GetCurrentAnimatorStateInfo(layer).shortNameHash;
                        if (hash != last)
                        {
                            var state = states.FirstOrDefault(s => Animator.StringToHash(s.name) == hash);
                            var driver = state?.behaviours.OfType<VRCAvatarParameterDriver>().FirstOrDefault();
                            if (driver != null && driver.localOnly && playable.GetBool("IsLocal"))
                                foreach (var parameter in driver.parameters)
                                    playable.SetInteger(parameter.name, parameter.type == VRC_AvatarParameterDriver.ChangeType.Add ? playable.GetInteger(parameter.name) + (int)parameter.value : (int)parameter.value);
                            last = hash;
                        }
                    }
                }
                playable.SetBool(ImageGalleryAnimator.Hand, true); Tick(7);
                var handConstraint = gallery.transform.Find("MainViewerRoot/WorldPosition").GetComponent<VRCParentConstraint>();
                Check(handConstraint.Sources[0].Weight > 0 && handConstraint.Sources[0].Weight < 1, "Hand constraint playback interpolates source weights");
                Tick(20); Check(Mathf.Approximately(handConstraint.Sources[1].Weight, 1), "Hand constraint playback reaches hand source");
                playable.SetBool(ImageGalleryAnimator.Grid, true); Tick(); Check(gallery.transform.Find(ImageGalleryGenerator.GridViewPath).gameObject.activeSelf, "Grid playback shows all images");
                playable.SetBool(ImageGalleryAnimator.Grid, false); Tick(); Check(!gallery.transform.Find(ImageGalleryGenerator.GridViewPath).gameObject.activeSelf, "Grid playback hides grid");
                playable.SetFloat(ImageGalleryAnimator.Resize, 0); Tick(); Check(Mathf.Approximately(gallery.transform.Find(ImageGalleryGenerator.MainViewerPath).localScale.x, .1f), "Resize playback reaches 10 percent");
                playable.SetFloat(ImageGalleryAnimator.Resize, 1); Tick(); Check(Mathf.Approximately(gallery.transform.Find(ImageGalleryGenerator.MainViewerPath).localScale.x, 1), "Resize playback reaches 100 percent");
                playable.SetBool("IsLocal", true); playable.SetInteger(ImageGalleryAnimator.Index, 1); Tick();
                playable.SetBool(ImageGalleryAnimator.Next, true); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == 2, "Right touch advances exactly one image while held");
                Tick(60); Check(playable.GetInteger(ImageGalleryAnimator.Index) == 2, "Held touch does not repeat");
                playable.SetBool(ImageGalleryAnimator.Next, false); Tick(); playable.SetBool(ImageGalleryAnimator.Next, true); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == 1, "Next wraps last to first after release");
                playable.SetBool(ImageGalleryAnimator.Next, false); Tick(); playable.SetBool(ImageGalleryAnimator.Prev, true); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == count, "Previous wraps first to last");
                playable.SetBool(ImageGalleryAnimator.Prev, false); Tick();
                playable.SetBool(ImageGalleryAnimator.Next, true); playable.SetBool(ImageGalleryAnimator.Prev, true); Tick();
                playable.SetBool(ImageGalleryAnimator.Prev, false); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == count, "Simultaneous touches require both to release");
                playable.SetBool(ImageGalleryAnimator.Next, false); Tick(); playable.SetBool("IsLocal", false); Tick();
                playable.SetBool(ImageGalleryAnimator.Next, true); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == count, "Remote animator does not process navigation");
                playable.SetBool(ImageGalleryAnimator.Next, false); playable.SetBool("IsLocal", true); playable.SetBool(ImageGalleryAnimator.Contacts, true); Tick();
                playable.SetBool(ImageGalleryAnimator.Next, true); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == count, "Disabled contacts ignore touches");
                playable.SetBool(ImageGalleryAnimator.Next, false); playable.SetBool(ImageGalleryAnimator.Contacts, false); Tick();
                playable.SetBool(ImageGalleryAnimator.Next, true); Tick();
                Check(playable.GetInteger(ImageGalleryAnimator.Index) == 1, "Re-enabled contacts navigate again");
            }
            finally { graph.Destroy(); UnityEngine.Object.DestroyImmediate(animator); }
        }

        private static void ValidateMaterials(string source)
        {
            foreach (var shader in new[] { ImageGalleryShader.Unlit, ImageGalleryShader.LilToon, ImageGalleryShader.PoiyomiToon, ImageGalleryShader.MobileToonLit })
            {
                if (!ImageGalleryMaterials.Available(shader)) continue;
                var gallery = ImageGalleryGenerator.Build(source, TestRoot + "/Shader" + shader, new ImageGalleryBuildOptions { Shader = shader });
                try
                {
                    var original = gallery.transform.Find(ImageGalleryGenerator.MainViewerPath).GetComponent<MeshRenderer>().sharedMaterial;
                    string before = EditorJsonUtility.ToJson(original);
                    var duplicate = ImageGalleryGenerator.Build(source, TestRoot + "/Copy" + shader, new ImageGalleryBuildOptions { Shader = ImageGalleryShader.CopyMaterial, SourceMaterial = original });
                    try { Check(EditorJsonUtility.ToJson(original) == before, "Copy Material preserves source: " + shader); }
                    finally { UnityEngine.Object.DestroyImmediate(duplicate); }
                }
                finally { UnityEngine.Object.DestroyImmediate(gallery); }
            }
        }
    }
}
#endif
