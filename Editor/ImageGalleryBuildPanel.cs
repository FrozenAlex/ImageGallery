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
        [SerializeField] private bool optional, addGrid, detach, addControls = true, removePhysBone, noHand, hideTips, platformInitialized, androidWhite;
        [SerializeField] private ImageGalleryTarget target;
        [SerializeField] private ImageGalleryShader shader;
        [SerializeField] private Material sourceMaterial;
        [SerializeField] private ImageGalleryLabelMode imageLabels = ImageGalleryLabelMode.Filenames;
        [SerializeField] private int androidMaxSize = 1024;
        private const float TileWidth = 140, TileImage = 112, TileText = 56;
        private const string Reposition = " If the position looks wrong after testing in Gesture Manager, move \"DefaultPosition\" (chest position) and \"RightHandPosition\" in {2}/MainViewerRoot.";
        internal const string AddedMessage = "Step 2 done. Added to {0}. Prefab: {1}." + Reposition, AddMessage = "Step 2 done. Add {0} to your avatar. Prefab: {1}." + Reposition;
        internal const string CreatedMessage = "In the Hierarchy, drag and drop \"{0}\" onto your avatar's root GameObject.\n\nIf the position looks wrong after testing in Gesture Manager, move \"DefaultPosition\" (chest position) and \"RightHandPosition\" in {0}/MainViewerRoot.";
        private static readonly string[] ShaderLabels = { "Automatic", "Unlit", "lilToon", "Poiyomi Toon", "Copy My Material (experiment)", ImageGalleryMaterials.MobileShader };
        private Vector2 scroll;
        private string error, estimateError, estimateKey;
        private ImageGalleryText completion;
        private bool details;
        [SerializeField] private bool performance;
        private double nextEstimate;
        private ImageGalleryPerformance report;
        private ImageGalleryVerification verification = new ImageGalleryVerification();
        private GameObject installedAvatar, installedGallery, verificationAvatar;
        private static string PreferenceKey => "ImageGallery.Build." + Hash128.Compute(Application.dataPath);
        private bool Quest => target == ImageGalleryTarget.Quest;
        private void OnEnable()
        {
            if (!Application.isBatchMode && EditorPrefs.HasKey(PreferenceKey))
            {
                var saved = JsonUtility.FromJson<ImageGalleryBuildOptions>(EditorPrefs.GetString(PreferenceKey));
                if (saved != null)
                {
                    addGrid = saved.AddGrid; detach = saved.DetachFromChest; addControls = saved.AddSideContacts;
                    removePhysBone = saved.RemovePhysBone; noHand = saved.NoHandConstraint; hideTips = saved.HideTips; shader = saved.Shader;
                    imageLabels = saved.OptionsVersion < ImageGalleryBuildOptions.CurrentVersion ? ImageGalleryLabelMode.Filenames : saved.ImageLabels;
                    // Both is no longer offered; a saved Both preference becomes PC.
                    target = saved.Target == ImageGalleryTarget.Quest ? ImageGalleryTarget.Quest : ImageGalleryTarget.PC;
                    platformInitialized = true; androidMaxSize = saved.AndroidMaxSize; androidWhite = saved.AndroidWhiteBackground;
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
                var options = Options();
                string key = selectedFolder + JsonUtility.ToJson(options) + ImageGalleryVerification.Fingerprint(avatar);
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
                        ? ImageGalleryPerformance.Existing(installedAvatar != null ? installedAvatar : installedGallery, Quest, installedAvatar != null, installedGallery)
                        : ImageGalleryPerformance.Estimate(selectedFolder, options, avatar, Quest); }
                    Repaint();
                }
                if (verification.Report != null && verification.VerifiedFingerprint != ImageGalleryVerification.Fingerprint(verificationAvatar))
                { verification.Invalidate(); Repaint(); }
            }
            catch (Exception e) { estimateError = e.Message; report = null; Repaint(); }
        }
        private ImageGalleryBuildOptions Options() => new ImageGalleryBuildOptions
        { AddGrid = addGrid, DetachFromChest = detach, MenuName = menuName, AddSideContacts = addControls,
            RemovePhysBone = removePhysBone, NoHandConstraint = noHand, HideTips = hideTips, ImageLabels = imageLabels, Shader = shader, SourceMaterial = sourceMaterial,
            Target = target, AndroidMaxSize = androidMaxSize, AndroidWhiteBackground = androidWhite, OptionsVersion = ImageGalleryBuildOptions.CurrentVersion };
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
            // Compare normalized asset paths: GetFiles returns backslashes while the remembered selection uses forward slashes,
            // so raw paths listed the selected set twice.
            var folders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in Directory.GetFiles(ImageGalleryAssets.ToolFolder, "manifest.json", SearchOption.AllDirectories))
                try { folders.Add(ImageGalleryAssets.AssetPath(Path.GetDirectoryName(file))); } catch (ArgumentException) { }
            if (!string.IsNullOrEmpty(selectedFolder))
                try
                {
                    // Reuse the scanned spelling so the selected tile still matches when only letter case differs.
                    var normalized = ImageGalleryAssets.AssetPath(selectedFolder);
                    folders.Add(normalized);
                    folders.TryGetValue(normalized, out selectedFolder);
                }
                catch (ArgumentException) { }
            foreach (var folder in folders)
                try
                {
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
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(ImageGalleryHelp.C("Atlas set"), EditorStyles.boldLabel, GUILayout.ExpandWidth(true));
                    if (GUILayout.Button(ImageGalleryHelp.C("Rescan"), GUILayout.Width(100))) Rescan();
                    if (GUILayout.Button(ImageGalleryHelp.C("Use another atlas folder…"), GUILayout.ExpandWidth(false)))
                    {
                        string picked = EditorUtility.OpenFolderPanel(ImageGalleryLocalization.T("Select a generated atlas folder containing manifest.json"), Directory.Exists(selectedFolder) ? selectedFolder : ImageGalleryAssets.AtlasFolder, "");
                        if (!string.IsNullOrEmpty(picked))
                            try { SelectFolder(picked); error = null; } catch (Exception e) { error = e.Message; }
                    }
                }
                if (candidates.Count == 0) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Build an atlas set in Step 1."), MessageType.Info);
                else DrawAtlasSets();
                avatar = (GameObject)EditorGUILayout.ObjectField(ImageGalleryHelp.C("Avatar (optional)"), avatar, typeof(GameObject), true);
                addControls = ImageGalleryHelp.Toggle("Add next/previous control buttons", addControls);
                optional = EditorGUILayout.Foldout(optional, ImageGalleryHelp.C("More Optional Settings"), true);
                if (optional) WideLabels(DrawOptionalFields);
            }
            EditorGUI.EndChangeCheck();
            DrawPerformance();
            // Quest changes the performance thresholds, so it sits right below the estimate.
            using (new EditorGUI.DisabledScope(verification.Busy)) WideLabels(DrawQuest);
            EditorGUILayout.EndScrollView();
            if (beforeOptions != JsonUtility.ToJson(Options()) + selectedFolder + (avatar != null ? avatar.GetInstanceID() : 0)) { Completed = false; estimateKey = null; nextEstimate = 0; verification.Invalidate(); }
            // Errors and the Build button stay below the scroll view, so they are reachable without scrolling.
            string targetError = null;
            try { ImageGalleryPlacement.Resolve(avatar); ImageGalleryMaterials.Validate(Options()); } catch (Exception e) { targetError = e.Message; }
            bool tooMany = candidates.Find(c => c.Folder == selectedFolder)?.Manifest.ImageCount > 255;
            if (targetError != null) EditorGUILayout.HelpBox(ImageGalleryLocalization.T(targetError), MessageType.Error);
            if (tooMany) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("A gallery supports up to 255 images. Split these images into smaller atlas sets."), MessageType.Error);
            if (error != null) EditorGUILayout.HelpBox(ImageGalleryLocalization.T(error), MessageType.Error);
            using (new EditorGUI.DisabledScope(selectedFolder == null || tooMany || targetError != null || verification.Busy))
                if (GUILayout.Button(ImageGalleryHelp.C("Build ImageGallery", selectedFolder == null || tooMany || targetError != null ? "Select an atlas set and resolve the errors above before building." : null), GUILayout.Height(32))) Build();
            if (Completed) ImageGalleryUI.Status(completion, true, position.width);
            if (Quest)
            {
                bool canVerify = VerificationTarget() != null && EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android;
                if (!canVerify) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Build and attach the gallery to a scene avatar, then switch Unity to Android to verify."), MessageType.Info);
                using (new EditorGUI.DisabledScope(!canVerify || verification.Busy))
                    if (GUILayout.Button(ImageGalleryHelp.C(verification.Busy ? "Verifying…" : "Verify Android avatar"))) Verify();
                if (verification.Message != null) EditorGUILayout.HelpBox(verification.Message, verification.Report == null ? MessageType.Warning : MessageType.Info);
            }
        }
        // Clickable tiles use the empty width better than a popup and show each set's layout at a glance.
        private void DrawAtlasSets()
        {
            int columns = Mathf.Max(1, Mathf.FloorToInt((position.width - 24) / (TileWidth + 4)));
            for (int start = 0; start < candidates.Count; start += columns)
                using (new EditorGUILayout.HorizontalScope())
                {
                    for (int i = start; i < Math.Min(candidates.Count, start + columns); i++) DrawAtlasTile(candidates[i]);
                    GUILayout.FlexibleSpace();
                }
        }
        private void DrawAtlasTile(Candidate candidate)
        {
            var rect = GUILayoutUtility.GetRect(TileWidth, TileImage + TileText + 8, GUILayout.Width(TileWidth));
            bool selected = candidate.Folder == selectedFolder;
            int slots = candidate.Manifest.slots_per_atlas, grid = ImageGalleryAtlasLayout.Capacities.Contains(slots) ? ImageGalleryAtlasLayout.GridSize(slots) : 0;
            string info = Path.GetFileName(candidate.Folder) + "\n" +
                ImageGalleryLocalization.F(grid > 0 ? "{0} images · {1} × {1} per atlas" : "{0} images", candidate.Manifest.ImageCount, grid) + "\n" +
                ImageGalleryLocalization.F("{0} atlases · {1} px", candidate.Manifest.atlases.Count, candidate.Manifest.atlas_size) + "\n" + candidate.Date;
            if (Event.current.type == EventType.Repaint)
            {
                EditorStyles.helpBox.Draw(rect, false, false, false, false);
                if (selected)
                {
                    var color = new Color(.24f, .49f, .91f);
                    EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 2), color); EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 2, rect.width, 2), color);
                    EditorGUI.DrawRect(new Rect(rect.x, rect.y, 2, rect.height), color); EditorGUI.DrawRect(new Rect(rect.xMax - 2, rect.y, 2, rect.height), color);
                }
                var image = new Rect(rect.x + (TileWidth - TileImage) / 2, rect.y + 4, TileImage, TileImage);
                EditorGUI.DrawRect(image, new Color(.10f, .10f, .10f));
                if (candidate.Preview != null) GUI.DrawTexture(image, candidate.Preview, ScaleMode.ScaleToFit);
                GUI.Label(new Rect(rect.x + 4, image.yMax + 2, rect.width - 8, TileText), info, EditorStyles.centeredGreyMiniLabel);
            }
            if (GUI.Button(rect, new GUIContent("", candidate.Folder + "\n" + ImageGalleryHelp.Tooltip("Atlas set")), GUIStyle.none) && !selected)
            { selectedFolder = candidate.Folder; UpdateDefaultMenuName(); GUI.changed = true; }
        }
        private void WideLabels(Action draw)
        {
            float labelWidth = EditorGUIUtility.labelWidth;
            // Indented labels such as "Material / shader of viewer" are cut off at the default width.
            EditorGUIUtility.labelWidth = Mathf.Clamp(position.width * .4f, labelWidth, 260);
            try { draw(); }
            finally { EditorGUIUtility.labelWidth = labelWidth; }
        }
        private void DrawOptionalFields()
        {
            using (new EditorGUI.IndentLevelScope())
            {
                imageLabels = (ImageGalleryLabelMode)EditorGUILayout.Popup(ImageGalleryHelp.C("Image menu labels"), (int)imageLabels,
                    new[] { ImageGalleryLocalization.T("Numbers"), ImageGalleryLocalization.T("Filenames") });
                EditorGUI.BeginChangeCheck();
                menuName = EditorGUILayout.TextField(ImageGalleryHelp.C("Menu name (optional)"), menuName);
                if (EditorGUI.EndChangeCheck()) menuNameEdited = true;
                DrawMaterial();
                addGrid = ImageGalleryHelp.Toggle("Grid View", addGrid);
                detach = ImageGalleryHelp.Toggle("Do not armature link/bone proxy to chest", detach);
                noHand = ImageGalleryHelp.Toggle("Do not add hand constraint", noHand);
                removePhysBone = ImageGalleryHelp.Toggle("Remove PhysBone", removePhysBone);
                hideTips = ImageGalleryHelp.Toggle("I understand how world drop and syncing works", hideTips);
            }
        }
        private void DrawQuest()
        {
            target = ImageGalleryHelp.Toggle("Quest", Quest) ? ImageGalleryTarget.Quest : ImageGalleryTarget.PC;
            if (!Quest) return;
            using (new EditorGUI.IndentLevelScope())
            {
                EditorGUILayout.HelpBox(ImageGalleryLocalization.T(ImageGalleryHelp.Quest), MessageType.Warning);
                androidMaxSize = EditorGUILayout.IntPopup(ImageGalleryHelp.C("Android atlas maximum"), androidMaxSize, new[] { "512", "1024", "2048", "4096" }.Select(x => new GUIContent(x)).ToArray(), new[] { 512,1024,2048,4096 });
                androidWhite = ImageGalleryHelp.Toggle("Turn black filler background white", androidWhite);
            }
        }
        private void DrawMaterial()
        {
            var materialField = EditorGUI.PrefixLabel(EditorGUILayout.GetControlRect(), ImageGalleryHelp.C("Material / shader of viewer"));
            using (new EditorGUI.DisabledScope(Quest))
            if (EditorGUI.DropdownButton(materialField, ImageGalleryHelp.C(ShaderLabels[(int)shader], ImageGalleryHelp.Tooltip(shader == ImageGalleryShader.CopyMaterial ? ShaderLabels[(int)shader] : "Material / shader of viewer")), FocusType.Keyboard))
            {
                var menu = new GenericMenu();
                for (int i = 0; i < ShaderLabels.Length; i++)
                {
                    var value = (ImageGalleryShader)i; var content = ImageGalleryHelp.C(ShaderLabels[i]);
                    if (ImageGalleryMaterials.Available(value)) menu.AddItem(content, value == shader, () => { shader = value; Completed = false; estimateKey = null; nextEstimate = 0; verification.Invalidate(); Repaint(); });
                    else menu.AddDisabledItem(content);
                }
                menu.DropDown(materialField);
            }
            if (shader != ImageGalleryShader.CopyMaterial || Quest) return;
            sourceMaterial = (Material)EditorGUILayout.ObjectField(ImageGalleryHelp.C("Source material"), sourceMaterial, typeof(Material), false);
            EditorGUILayout.HelpBox(ImageGalleryLocalization.T(ImageGalleryHelp.CopyMaterialNote), MessageType.Info);
        }
        private static string Rank(VRC.SDKBase.Validation.Performance.PerformanceRating rating) =>
            ImageGalleryLocalization.T(rating == VRC.SDKBase.Validation.Performance.PerformanceRating.VeryPoor ? "Very Poor" : rating.ToString());
        private void DrawPerformance()
        {
            EditorGUILayout.Space();
            var shown = Quest && verification.Report != null ? verification.Report : report;
            // Collapsed by default so the Build button stays in view; the header keeps the overall rank visible.
            var header = ImageGalleryHelp.C("Estimated performance");
            if (shown != null) { header.text += ": " + Rank(shown.Overall); header.image = ImageGalleryAtlasEstimate.RatingIcon(shown.Overall); }
            var iconSize = EditorGUIUtility.GetIconSize();
            EditorGUIUtility.SetIconSize(new Vector2(16, 16));
            try { performance = EditorGUILayout.Foldout(performance, header, true); }
            finally { EditorGUIUtility.SetIconSize(iconSize); }
            if (!performance) return;
            if (shown == null)
            { EditorGUILayout.LabelField(ImageGalleryLocalization.T(estimateError ?? "Select an atlas set to estimate performance."), EditorStyles.wordWrappedMiniLabel); return; }
            EditorGUILayout.LabelField(ImageGalleryLocalization.T(shown.Scope), EditorStyles.miniBoldLabel);
            // Gallery-only totals already are the gallery's contribution, so (+x) is only shown for a whole avatar.
            bool showAdded = shown.Scope == "Whole-avatar estimate";
            void Row(string label, string value, VRC.SDKBase.Validation.Performance.PerformanceRating rating, string help, bool available = true, string added = null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(new GUIContent(available ? ImageGalleryAtlasEstimate.RatingIcon(rating) : null, help), GUILayout.Width(22), GUILayout.Height(22));
                    string rank = !available ? ImageGalleryLocalization.T("Unavailable") : Rank(rating);
                    GUILayout.Label(new GUIContent(ImageGalleryLocalization.T(label) + ": " + rank + (string.IsNullOrEmpty(value) ? "" : " (" + value + ")") +
                        (!showAdded || string.IsNullOrEmpty(added) ? "" : " (" + added + ")"), help), EditorStyles.wordWrappedLabel);
                }
            }
            Row(shown.Partial ? "Overall estimated rating (partial)" : "Overall rating", "", shown.Overall, ImageGalleryHelp.Tooltip("Estimated performance"));
            foreach (var row in shown.Rows.Where(r => r.Contributes)) Row(row.Label, row.Value, row.Rating, row.Help, row.Available, row.Added);
            details = EditorGUILayout.Foldout(details, ImageGalleryHelp.C("Cost details"), true);
            if (details) EditorGUILayout.LabelField(shown.Details ?? "", EditorStyles.wordWrappedMiniLabel);
            if (Quest) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Android upload limits: 10 MB download, 40 MB uncompressed bundle. Texture memory is a separate performance metric."), MessageType.Info);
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
                completion = ImageGalleryLocalization.F(installedAvatar != null ? AddedMessage : AddMessage,
                    installedAvatar != null ? installedAvatar.name : root.name, folder + "/" + name + ".prefab", root.name);
                Completed = true; estimateKey = null; nextEstimate = 0;
            }
            catch (Exception e)
            { if (root != null) { DestroyImmediate(root); if (folder != null) AssetDatabase.DeleteAsset(folder); } error = e.Message; Debug.LogException(e); }
            if (Completed && avatar == null && root != null && !Application.isBatchMode)
            {
                EditorGUIUtility.PingObject(root);
                EditorUtility.DisplayDialog(ImageGalleryLocalization.T("ImageGallery created"),
                    ImageGalleryLocalization.F(CreatedMessage, root.name), ImageGalleryLocalization.T("OK"));
            }
        }
    }
}
#endif
