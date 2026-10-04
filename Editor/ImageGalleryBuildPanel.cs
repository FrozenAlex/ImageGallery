#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace ImageGalleryTools
{
    public sealed class ImageGalleryBuildPanel : ImageGalleryPanel
    {
        private sealed class Candidate { internal string Folder, Date; internal ManifestData Manifest; internal Texture2D Preview; }
        [NonSerialized] private List<Candidate> candidates = new List<Candidate>();
        [SerializeField] private string selectedFolder, menuName = "";
        [SerializeField] private bool menuNameEdited;
        [SerializeField] private GameObject avatar;
        [SerializeField] private bool optional, addGrid, detach, addControls = true, removePhysBone, platforms, platformInitialized, androidWhite;
        [SerializeField] private ImageGalleryTarget target;
        [SerializeField] private ImageGalleryShader shader;
        [SerializeField] private Material sourceMaterial;
        [SerializeField] private ImageGalleryLabelMode imageLabels;
        [SerializeField] private int androidMaxSize = 1024;
        private Vector2 scroll, performanceScroll;
        private string error, estimateError, estimateKey;
        private ImageGalleryText completion;
        private bool performanceAndroid, details;
        private double nextEstimate;
        private ImageGalleryPerformance report;
        private ImageGalleryVerification verification = new ImageGalleryVerification();
        private GameObject installedAvatar, installedGallery, verificationAvatar;
        private static string PreferenceKey => "ImageGallery.Build." + Hash128.Compute(Application.dataPath);
        private void OnEnable()
        {
            if (!Application.isBatchMode && EditorPrefs.HasKey(PreferenceKey))
            {
                var saved = JsonUtility.FromJson<ImageGalleryBuildOptions>(EditorPrefs.GetString(PreferenceKey));
                if (saved != null)
                {
                    addGrid = saved.AddGrid; detach = saved.DetachFromChest; addControls = saved.AddSideContacts;
                    removePhysBone = saved.RemovePhysBone; imageLabels = saved.ImageLabels; shader = saved.Shader;
                    target = saved.Target; platformInitialized = true; androidMaxSize = saved.AndroidMaxSize; androidWhite = saved.AndroidWhiteBackground;
                    sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(PreferenceKey + ".material")));
                }
                selectedFolder = EditorPrefs.GetString(PreferenceKey + ".folder", selectedFolder);
            }
            if (!platformInitialized) { target = EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android ? ImageGalleryTarget.Quest : ImageGalleryTarget.PC; platformInitialized = true; }
            verification = new ImageGalleryVerification(); Rescan(); UpdateDefaultMenuName();
        }
        private void OnDisable()
        {
            if (Application.isBatchMode) return;
            var saved = Options(); saved.SourceMaterial = null;
            EditorPrefs.SetString(PreferenceKey, JsonUtility.ToJson(saved));
            EditorPrefs.SetString(PreferenceKey + ".folder", selectedFolder ?? "");
            EditorPrefs.SetString(PreferenceKey + ".material", AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(sourceMaterial)));
        }
        internal override void Tick()
        {
            UpdateDefaultMenuName();
            if (verification.Busy || EditorApplication.timeSinceStartup < nextEstimate) return;
            nextEstimate = EditorApplication.timeSinceStartup + 2;
            try
            {
                bool android = target == ImageGalleryTarget.Quest || target == ImageGalleryTarget.Both && performanceAndroid;
                var options = Options();
                string key = selectedFolder + JsonUtility.ToJson(options) + android + ImageGalleryVerification.Fingerprint(avatar);
                if (!string.IsNullOrEmpty(selectedFolder) && File.Exists(selectedFolder + "/manifest.json"))
                    key += File.GetLastWriteTimeUtc(selectedFolder + "/manifest.json").Ticks;
                key += AssetDatabase.GetAssetDependencyHash(ImageGalleryAnimator.TemplatePath);
                var manifest = candidates.Find(c => c.Folder == selectedFolder)?.Manifest;
                if (manifest != null) foreach (var atlas in manifest.atlases) key += AssetDatabase.GetAssetDependencyHash(selectedFolder + "/" + atlas.file);
                key += Completed + ImageGalleryVerification.Fingerprint(installedAvatar != null ? installedAvatar : installedGallery);
                key += sourceMaterial != null ? EditorJsonUtility.ToJson(sourceMaterial) : "";
                if (key != estimateKey)
                {
                    report = null; estimateError = null; estimateKey = key;
                    if (candidates.Any(c => c.Folder == selectedFolder))
                    { ImageGalleryMaterials.Validate(options); report = Completed && installedGallery != null
                        ? ImageGalleryPerformance.Existing(installedAvatar != null ? installedAvatar : installedGallery, android, installedAvatar != null, installedGallery)
                        : ImageGalleryPerformance.Estimate(selectedFolder, options, avatar, android); }
                    Repaint();
                }
                if (verification.Report != null && verification.VerifiedFingerprint != ImageGalleryVerification.Fingerprint(verificationAvatar))
                { verification.Invalidate(); Repaint(); }
            }
            catch (Exception e) { estimateError = e.Message; report = null; Repaint(); }
        }
        private ImageGalleryBuildOptions Options() => new ImageGalleryBuildOptions
        { AddGrid = addGrid, DetachFromChest = detach, MenuName = menuName, AddSideContacts = addControls,
            RemovePhysBone = removePhysBone, ImageLabels = imageLabels, Shader = shader, SourceMaterial = sourceMaterial,
            Target = target, AndroidMaxSize = androidMaxSize, AndroidWhiteBackground = androidWhite };
        private void UpdateDefaultMenuName()
        {
            if (menuNameEdited) return;
            var owner = ImageGallerySDKSession.SignedIn ? VRC.Core.APIUser.CurrentUser.displayName : null;
            if (string.IsNullOrWhiteSpace(owner)) owner = candidates.Find(c => c.Folder == selectedFolder)?.Manifest.owner_display_name;
            menuName = owner?.Trim() ?? "";
        }
        private void Rescan()
        {
            candidates.Clear();
            var files = new HashSet<string>(Directory.GetFiles(ImageGalleryAssets.ToolFolder, "manifest.json", SearchOption.AllDirectories), StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(selectedFolder)) files.Add(selectedFolder + "/manifest.json");
            foreach (var file in files)
                try
                {
                    string folder = ImageGalleryAssets.AssetPath(Path.GetDirectoryName(file));
                    var manifest = ManifestData.Read(folder);
                    candidates.Add(new Candidate { Folder = folder, Manifest = manifest, Preview = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + manifest.atlases[0].file),
                        Date = DateTime.TryParse(manifest.created_utc, out var date) ? date.ToLocalTime().ToString("g") : "" });
                }
                catch (Exception) { }
            candidates.Sort((a,b) => string.CompareOrdinal(b.Manifest.created_utc, a.Manifest.created_utc));
            if (!candidates.Any(c => c.Folder == selectedFolder)) selectedFolder = candidates.FirstOrDefault()?.Folder;
            estimateKey = null;
        }
        internal void SelectFolder(string folder) { selectedFolder = ImageGalleryAssets.AssetPath(folder); Rescan(); UpdateDefaultMenuName(); Completed = false; }
        internal override void Draw()
        {
            string beforeOptions = JsonUtility.ToJson(Options()) + selectedFolder + (avatar != null ? avatar.GetInstanceID() : 0);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUI.BeginChangeCheck();
            using (new EditorGUI.DisabledScope(verification.Busy))
            {
                EditorGUILayout.LabelField(ImageGalleryHelp.C("Atlas set"), EditorStyles.boldLabel);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button(ImageGalleryHelp.C("Rescan"), GUILayout.Width(100))) Rescan();
                    if (GUILayout.Button(ImageGalleryHelp.C("Use another atlas folder…")))
                    {
                        string picked = EditorUtility.OpenFolderPanel(ImageGalleryLocalization.T("Select a generated atlas folder containing manifest.json"), Directory.Exists(selectedFolder) ? selectedFolder : ImageGalleryAssets.AtlasFolder, "");
                        if (!string.IsNullOrEmpty(picked))
                            try { SelectFolder(picked); error = null; } catch (Exception e) { error = e.Message; }
                    }
                }
                if (candidates.Count == 0) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Build an atlas set in Step 1."), MessageType.Info);
                else
                {
                    int current = candidates.FindIndex(c => c.Folder == selectedFolder);
                    int choice = EditorGUILayout.Popup(ImageGalleryHelp.C("Selected atlas set"), Math.Max(0,current), candidates.Select(c => new GUIContent(Path.GetFileName(c.Folder), c.Folder)).ToArray());
                    if (choice != current) { selectedFolder = candidates[choice].Folder; UpdateDefaultMenuName(); }
                    var selected = candidates[choice];
                    using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                    {
                        GUILayout.Label(new GUIContent(selected.Preview, ImageGalleryLocalization.T("Preview of the selected atlas. Step 1 selects its completed export automatically.")), GUILayout.Width(64), GUILayout.Height(64));
                        GUILayout.Label(ImageGalleryLocalization.F("{0} images · {1} atlases · {2} × {2}", selected.Manifest.ImageCount, selected.Manifest.atlases.Count, selected.Manifest.atlas_size) + "\n" + selected.Date, EditorStyles.wordWrappedLabel);
                    }
                }
                avatar = (GameObject)EditorGUILayout.ObjectField(ImageGalleryHelp.C("Avatar (optional)"), avatar, typeof(GameObject), true);
                EditorGUI.BeginChangeCheck();
                menuName = EditorGUILayout.TextField(ImageGalleryHelp.C("Menu name (optional)"), menuName);
                if (EditorGUI.EndChangeCheck()) menuNameEdited = true;
                addControls = ImageGalleryHelp.Toggle("Next / Previous Controls", addControls);
                var materialRect = EditorGUILayout.GetControlRect();
                var materialField = EditorGUI.PrefixLabel(materialRect, ImageGalleryHelp.C("Material / shader"));
                string[] shaderLabels = { "Automatic", "Unlit", "lilToon", "Poiyomi Toon", "Copy Material", ImageGalleryMaterials.MobileShader };
                using (new EditorGUI.DisabledScope(target == ImageGalleryTarget.Quest))
                if (EditorGUI.DropdownButton(materialField, ImageGalleryHelp.C(shaderLabels[(int)shader], ImageGalleryHelp.Tooltip("Material / shader")), FocusType.Keyboard))
                {
                    var menu = new GenericMenu();
                    for (int i = 0; i < shaderLabels.Length; i++)
                    {
                        var value = (ImageGalleryShader)i; var content = ImageGalleryHelp.C(shaderLabels[i]);
                        if (ImageGalleryMaterials.Available(value)) menu.AddItem(content, value == shader, () => { shader = value; Completed = false; estimateKey = null; nextEstimate = 0; verification.Invalidate(); Repaint(); });
                        else menu.AddDisabledItem(content);
                    }
                    menu.DropDown(materialField);
                }
                if (shader == ImageGalleryShader.CopyMaterial)
                    sourceMaterial = (Material)EditorGUILayout.ObjectField(ImageGalleryHelp.C("Source material"), sourceMaterial, typeof(Material), false);
                var currentManifest = candidates.Find(c => c.Folder == selectedFolder)?.Manifest;
                if (currentManifest?.background_mode == "transparent" && target != ImageGalleryTarget.Quest && shader != ImageGalleryShader.MobileToonLit)
                    EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Transparent materials can have sorting issues and overdraw."), MessageType.Warning);
                if (shader == ImageGalleryShader.CopyMaterial)
                    EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Copies appearance settings. The gallery replaces the main texture and UV settings; the source material is unchanged."), MessageType.Info);
                optional = EditorGUILayout.Foldout(optional, ImageGalleryHelp.C("Optional Settings"), true);
                if (optional)
                {
                    addGrid = ImageGalleryHelp.Toggle("Grid View — shows all images together", addGrid);
                    detach = ImageGalleryHelp.Toggle("Do not armature link/bone proxy to chest", detach);
                    removePhysBone = ImageGalleryHelp.Toggle("Remove viewer PhysBone", removePhysBone);
                    imageLabels = (ImageGalleryLabelMode)EditorGUILayout.Popup(ImageGalleryHelp.C("Image menu labels"), (int)imageLabels,
                        new[] { ImageGalleryLocalization.T("Numbers"), ImageGalleryLocalization.T("Filenames") });
                }
                platforms = EditorGUILayout.Foldout(platforms, ImageGalleryHelp.C("Platform support"), true);
                if (platforms)
                {
                    target = (ImageGalleryTarget)EditorGUILayout.Popup(ImageGalleryHelp.C("Build for"), (int)target, new[] { "PC", "Quest", ImageGalleryLocalization.T("Both") });
                    if (target != ImageGalleryTarget.PC)
                    {
                        EditorGUILayout.LabelField(ImageGalleryHelp.C("Quest shader"), new GUIContent(ImageGalleryMaterials.MobileShader));
                        androidMaxSize = EditorGUILayout.IntPopup(ImageGalleryHelp.C("Android atlas maximum"), androidMaxSize, new[] { "512", "1024", "2048", "4096" }.Select(x => new GUIContent(x)).ToArray(), new[] { 512,1024,2048,4096 });
                        androidWhite = ImageGalleryHelp.Toggle("White Android background", androidWhite);
                    }
                }
            }
            EditorGUI.EndChangeCheck();
            if (beforeOptions != JsonUtility.ToJson(Options()) + selectedFolder + (avatar != null ? avatar.GetInstanceID() : 0)) { Completed = false; estimateKey = null; nextEstimate = 0; verification.Invalidate(); }
            DrawPerformance();
            string targetError = null;
            try { ImageGalleryPlacement.Resolve(avatar); ImageGalleryMaterials.Validate(Options()); } catch (Exception e) { targetError = e.Message; }
            bool tooMany = candidates.Find(c => c.Folder == selectedFolder)?.Manifest.ImageCount > 255;
            if (targetError != null) EditorGUILayout.HelpBox(ImageGalleryLocalization.T(targetError), MessageType.Error);
            if (tooMany) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("A gallery supports up to 255 images. Split these images into smaller atlas sets."), MessageType.Error);
            if (error != null) EditorGUILayout.HelpBox(ImageGalleryLocalization.T(error), MessageType.Error);
            using (new EditorGUI.DisabledScope(selectedFolder == null || tooMany || targetError != null || verification.Busy))
                if (GUILayout.Button(ImageGalleryHelp.C("Build ImageGallery", selectedFolder == null || tooMany || targetError != null ? "Select an atlas set and resolve the errors above before building." : null), GUILayout.Height(32))) Build();
            if (Completed) ImageGalleryUI.Status(completion, true, position.width);
            if (platforms && target != ImageGalleryTarget.PC)
            {
                bool canVerify = VerificationTarget() != null && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
                if (!canVerify) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Build and attach the gallery to a scene avatar, then switch Unity to Android to verify."), MessageType.Info);
                using (new EditorGUI.DisabledScope(!canVerify || verification.Busy))
                    if (GUILayout.Button(ImageGalleryHelp.C(verification.Busy ? "Verifying…" : "Verify Android avatar"))) Verify();
                if (verification.Message != null) EditorGUILayout.HelpBox(verification.Message, verification.Report == null ? MessageType.Warning : MessageType.Info);
            }
            EditorGUILayout.EndScrollView();
        }
        private void DrawPerformance()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(ImageGalleryHelp.C("Estimated performance"), EditorStyles.boldLabel);
            if (target == ImageGalleryTarget.Both)
            {
                bool next = EditorGUILayout.Popup(ImageGalleryHelp.C("Result for"), performanceAndroid ? 1 : 0, new[] { "PC", "Android" }) == 1;
                if (next != performanceAndroid) { performanceAndroid = next; estimateKey = null; nextEstimate = 0; }
            }
            bool android = target == ImageGalleryTarget.Quest || target == ImageGalleryTarget.Both && performanceAndroid;
            var shown = android && verification.Report != null ? verification.Report : report;
            if (shown == null)
            { EditorGUILayout.LabelField(ImageGalleryLocalization.T(estimateError ?? "Select an atlas set to estimate performance."), EditorStyles.wordWrappedMiniLabel); return; }
            EditorGUILayout.LabelField(ImageGalleryLocalization.T(shown.Scope), EditorStyles.miniBoldLabel);
            void Row(string label, string value, VRC.SDKBase.Validation.Performance.PerformanceRating rating, string help, bool available = true, string added = null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(new GUIContent(available ? ImageGalleryAtlasEstimate.RatingIcon(rating) : null, help), GUILayout.Width(22), GUILayout.Height(22));
                    string rank = !available ? ImageGalleryLocalization.T("Unavailable") : ImageGalleryLocalization.T(rating == VRC.SDKBase.Validation.Performance.PerformanceRating.VeryPoor ? "Very Poor" : rating.ToString());
                    GUILayout.Label(new GUIContent(ImageGalleryLocalization.T(label) + ": " + rank + (string.IsNullOrEmpty(value) ? "" : " (" + value + ")") +
                        (string.IsNullOrEmpty(added) ? "" : " (" + added + ")"), help), EditorStyles.wordWrappedLabel);
                }
            }
            Row(shown.Partial ? "Overall estimated rating (partial)" : "Overall rating", "", shown.Overall, ImageGalleryLocalization.T("Estimates include hidden components. Only an SDK build can verify the final avatar and download size."));
            performanceScroll = EditorGUILayout.BeginScrollView(performanceScroll, GUILayout.Height(190));
            foreach (var row in shown.Rows) Row(row.Label, row.Value, row.Rating, row.Help, row.Available, row.Added);
            EditorGUILayout.EndScrollView();
            details = EditorGUILayout.Foldout(details, ImageGalleryHelp.C("Cost details"), true);
            if (details) EditorGUILayout.LabelField(shown.Details ?? "", EditorStyles.wordWrappedMiniLabel);
            if (android) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Android upload limits: 10 MB download, 40 MB uncompressed bundle. Texture memory is a separate performance metric."), MessageType.Info);
        }
        private GameObject VerificationTarget()
        {
            try
            {
                var selected = ImageGalleryPlacement.Resolve(avatar != null ? avatar : installedGallery != null ? installedGallery : installedAvatar)?.gameObject;
                return selected != null && !EditorUtility.IsPersistent(selected) && selected.GetComponentsInChildren<ImageGalleryPlatformSettings>(true).Any(c => c.AndroidController != null) ? selected : null;
            }
            catch (InvalidOperationException) { return null; }
        }
        private async void Verify()
        {
            verificationAvatar = VerificationTarget();
            await verification.Run(verificationAvatar);
            if (this != null) Repaint();
        }
        private void Build()
        {
            string folder = null; GameObject root = null; Completed = false; error = null; verification.Invalidate();
            try
            {
                ImageGalleryPlacement.Resolve(avatar);
                string name = Path.GetFileName(selectedFolder);
                folder = ImageGalleryAssets.UniqueFolder(ImageGalleryAssets.BuildFolder + "/" + name);
                root = ImageGalleryGenerator.Build(selectedFolder, folder, Options());
                installedAvatar = ImageGalleryPlacement.Attach(root, avatar); installedGallery = root;
                completion = ImageGalleryLocalization.F(installedAvatar != null
                    ? "Step 2 done. Added to {0}. Prefab: {1}. Position the gallery object if it is out of view."
                    : "Step 2 done. Add {0} to your avatar. Prefab: {1}. Position the gallery object if it is out of view.",
                    installedAvatar != null ? installedAvatar.name : root.name, folder + "/" + name + ".prefab");
                Completed = true; estimateKey = null; nextEstimate = 0;
            }
            catch (Exception e)
            { if (root != null) { DestroyImmediate(root); if (folder != null) AssetDatabase.DeleteAsset(folder); } error = e.Message; Debug.LogException(e); }
            if (Completed && avatar == null && root != null && !Application.isBatchMode)
            {
                EditorGUIUtility.PingObject(root);
                EditorUtility.DisplayDialog(ImageGalleryLocalization.T("ImageGallery created"),
                    ImageGalleryLocalization.F("In the Hierarchy, drag and drop \"{0}\" onto your avatar's root GameObject.\n\nPosition the gallery if it is out of view.", root.name), ImageGalleryLocalization.T("OK"));
            }
        }
    }
}
#endif
