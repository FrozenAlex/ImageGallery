/*
 * ImageGallery — Configure, preview, and build image atlases.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ImageGalleryTools
{
    public sealed class ImageGalleryAtlasPanel : ImageGalleryPanel
    {
        [SerializeField] private string inputFolder = "";
        [SerializeField] private string outputFolder = "";
        [SerializeField] private bool advanced;
        private string defaultName;
        [SerializeField] private ImageGalleryAtlasBuilder.Background background;
        [SerializeField] private ImageGalleryAtlasBuilder.SortBy sort = ImageGalleryAtlasBuilder.SortBy.DateModified;
        [SerializeField] private bool descending;
        [SerializeField] private bool removeWhiteBorder;
        [SerializeField] private bool includeSubfolders = true;
        [SerializeField] private int atlasSize = 2048;
        [SerializeField] private int imagesPerAtlas = 4;
        [SerializeField] private ImageGalleryAtlasBuilder.Compression compression = ImageGalleryAtlasBuilder.Compression.Compressed;
        [SerializeField] private int compressionQuality = 50;
        private static readonly int[] AtlasSizes = { 512, 1024, 2048, 4096, 8192 };
        private static readonly string[] AtlasSizeLabels = { "512 × 512", "1024 × 1024", "2048 × 2048", "4096 × 4096", "8192 × 8192" };
        private CancellationTokenSource operation;
        private ImageGalleryText status = "Choose a folder of downloaded PNG or JPEG images.";
        private string completedFolder;
        private MessageType statusType = MessageType.Info;
        private float progress;
        private bool closed;
        private Vector2 scroll;
        private string countedFolder;
        private bool countedSubfolders;
        private int imageCount, countVersion;
        private long imageBytes;
        private bool countingImages, hasImageCount;
        private string countError;
        private double nextFolderScan;
        private ImageGalleryAtlasBuilder.SortBy countedSort;
        private bool countedDescending;
        // Saved preferences older than this kept Include subfolders off, so migrate them on load.
        [SerializeField] private int prefsVersion;
        private const int PrefsVersion = 2, ThumbnailSize = 96;
        internal const string SlotHelp = "All images share the viewer's single material slot; selecting an image swaps what is shown in it. In Step 2, the next/previous arrows add 2 slots and Grid View adds 1 per atlas.";
        private string[] foundImages = Array.Empty<string>();
        [NonSerialized] private readonly System.Collections.Generic.Dictionary<string, Texture2D> thumbnails = new System.Collections.Generic.Dictionary<string, Texture2D>();
        private bool loadingThumbnails;

        internal void SetInput(string folder)
        {
            if (operation != null) return;
            inputFolder = folder;
            countedFolder = null;
            Completed = false;
        }

        private static string PreferenceKey => "ImageGallery.Atlas." + Hash128.Compute(Application.dataPath);
        private void OnEnable()
        {
            if (!Application.isBatchMode && EditorPrefs.HasKey(PreferenceKey)) JsonUtility.FromJsonOverwrite(EditorPrefs.GetString(PreferenceKey), this);
            if (prefsVersion < PrefsVersion) { includeSubfolders = true; prefsVersion = PrefsVersion; }
            outputFolder = ImageGalleryAssets.UpdatedOutputFolder(outputFolder, "Step 1. Generated Atlas", ImageGalleryAssets.AtlasFolder);
            Completed = false;
            closed = false;
            countedFolder = null;
            hasImageCount = false;
            countingImages = false;
            countVersion++;
            nextFolderScan = 0;
            if (string.IsNullOrEmpty(inputFolder)) inputFolder = Path.GetFullPath(ImageGalleryAssets.DownloadFolder);
            UpdateDefaultName();
            outputFolder = NewOutputFolder(outputFolder);
        }

        private void OnDisable()
        {
            if (!Application.isBatchMode) EditorPrefs.SetString(PreferenceKey, JsonUtility.ToJson(this));
            closed = true; countVersion++; operation?.Cancel();
            foreach (var texture in thumbnails.Values) if (texture != null) DestroyImmediate(texture);
            thumbnails.Clear();
        }

        internal override void Tick()
        {
            UpdateDefaultName(); RefreshImageCount();
            var wanted = PreviewImages();
            if (!loadingThumbnails && (wanted.Any(p => !thumbnails.ContainsKey(p)) || thumbnails.Count > wanted.Length)) LoadThumbnails();
        }

        // The preview shows the last atlas, so its gray cells match the unused space.
        private string[] PreviewImages()
        {
            if (!hasImageCount || countError != null || foundImages.Length == 0) return Array.Empty<string>();
            return foundImages.Skip((foundImages.Length - 1) / imagesPerAtlas * imagesPerAtlas).Take(imagesPerAtlas).ToArray();
        }

        private async void LoadThumbnails()
        {
            loadingThumbnails = true;
            try
            {
                while (!closed)
                {
                    var wanted = PreviewImages();
                    foreach (var stale in thumbnails.Keys.Except(wanted).ToList())
                    { if (thumbnails[stale] != null) DestroyImmediate(thumbnails[stale]); thumbnails.Remove(stale); }
                    string next = wanted.FirstOrDefault(p => !thumbnails.ContainsKey(p));
                    if (next == null) return;
                    Texture2D texture = null;
                    try
                    {
                        var bytes = await Task.Run(() => File.ReadAllBytes(next));
                        if (closed) return;
                        texture = ImageGalleryThumbnails.Create(bytes, ThumbnailSize);
                    }
                    catch (Exception) { } // An unreadable image only leaves its cell colored.
                    thumbnails[next] = texture;
                    Repaint();
                }
            }
            finally { loadingThumbnails = false; }
        }
        private void UpdateDefaultName()
        {
            string owner = ImageGallerySDKSession.SignedIn ? VRC.Core.APIUser.CurrentUser.displayName : "";
            string name = ImageGalleryAssets.SafeName(string.IsNullOrEmpty(owner) ? "Image Atlases" : owner);
            if (operation == null && (string.IsNullOrEmpty(outputFolder) || outputFolder == defaultName))
                outputFolder = ImageGalleryAssets.UniqueFolder(ImageGalleryAssets.AtlasFolder + "/" + name);
            defaultName = ImageGalleryAssets.UniqueFolder(ImageGalleryAssets.AtlasFolder + "/" + name);
        }

        private async void RefreshImageCount()
        {
            if (closed || operation != null) return;
            bool changed = !string.Equals(countedFolder, inputFolder, StringComparison.Ordinal) || countedSubfolders != includeSubfolders ||
                countedSort != sort || countedDescending != descending;
            if (!changed && (countingImages || EditorApplication.timeSinceStartup < nextFolderScan)) return;
            string folder = inputFolder;
            countedFolder = folder;
            bool recursive = includeSubfolders, reverse = descending;
            var order = sort;
            countedSubfolders = recursive; countedSort = order; countedDescending = reverse;
            int version = ++countVersion;
            countingImages = true;
            if (changed) { imageCount = 0; imageBytes = 0; countError = null; hasImageCount = false; foundImages = Array.Empty<string>(); }
            try
            {
                // Use the build order, so the preview shows the images that will actually land in the last atlas.
                var scan = await Task.Run(() =>
                {
                    var found = Directory.Exists(folder) ? ImageGalleryAtlasBuilder.FindImages(folder, order, reverse, recursive) : null;
                    // A file removed mid-scan counts as empty rather than failing the whole count.
                    long bytes = found?.Sum(f => { try { return new FileInfo(f).Length; } catch (IOException) { return 0L; } }) ?? 0;
                    return (found, bytes);
                });
                if (closed || version != countVersion) return;
                var files = scan.found;
                foundImages = files ?? Array.Empty<string>();
                imageCount = foundImages.Length; imageBytes = scan.bytes;
                countError = files == null ? "Choose an existing image folder to see estimates." : null;
            }
            catch (Exception)
            {
                if (closed || version != countVersion) return;
                imageCount = 0; imageBytes = 0; foundImages = Array.Empty<string>();
                countError = "Could not read the image folder for estimation.";
            }
            finally
            {
                if (!closed && version == countVersion)
                {
                    countingImages = false;
                    hasImageCount = true;
                    nextFolderScan = EditorApplication.timeSinceStartup + 2;
                    Repaint();
                }
            }
        }

        private void DrawEstimate()
        {
            EditorGUILayout.LabelField(ImageGalleryHelp.C("PC performance estimate"), EditorStyles.boldLabel);
            if (!hasImageCount) { EditorGUILayout.LabelField(ImageGalleryLocalization.T("Counting images...")); return; }
            if (countError != null) { EditorGUILayout.LabelField(ImageGalleryLocalization.T(countError), EditorStyles.wordWrappedLabel); return; }
            var estimate = new ImageGalleryAtlasEstimate(imageCount, atlasSize, imagesPerAtlas, compression, background);
            EditorGUILayout.LabelField(ImageGalleryLocalization.F(estimate.UnusedSlots > 0
                ? "{0} images · {1} atlases ({2}/{3} atlas unused)" : "{0} images · {1} atlases",
                imageCount, estimate.AtlasCount, estimate.UnusedSlots, imagesPerAtlas).ToString());
            // The viewer has one slot; selecting an image swaps the material in it, so the count doesn't grow with images or atlases.
            EditorGUILayout.LabelField(new GUIContent(ImageGalleryLocalization.F("Material slots: {0}", 1).ToString(), ImageGalleryLocalization.T(SlotHelp)));
            var rating = estimate.Rating();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(new GUIContent(ImageGalleryAtlasEstimate.RatingIcon(rating), ImageGalleryLocalization.T("Atlas textures only; desktop texture imports.")), GUILayout.Width(22), GUILayout.Height(22));
                EditorGUILayout.LabelField(new GUIContent(
                    ImageGalleryLocalization.F("Texture memory: ~{0} · {1}", ImageGalleryAtlasEstimate.Bytes(estimate.MemoryTotal),
                        ImageGalleryLocalization.T(rating.ToString())).ToString(),
                    ImageGalleryLocalization.T("Atlas textures only; desktop texture imports.")), GUILayout.Height(22));
            }
        }
        private static string NewOutputFolder(string folder) => ImageGalleryAssets.UniqueFolder(folder);

        private void DrawPreview()
        {
            int grid = ImageGalleryAtlasLayout.GridSize(imagesPerAtlas);
            float size = Mathf.Min(180, Mathf.Max(96, position.width - 40));
            var row = GUILayoutUtility.GetRect(size, size);
            var square = new Rect(row.center.x - size / 2, row.y, size, size);
            EditorGUI.DrawRect(square, new Color(.10f, .10f, .10f));
            GUI.Label(square, new GUIContent("", ImageGalleryLocalization.T("Preview of the last atlas. Cells show its images; gray cells are unused.")));
            int used = imageCount == 0 ? 0 : (imageCount - 1) % imagesPerAtlas + 1;
            var images = PreviewImages();
            for (int i = 0; i < imagesPerAtlas; i++)
            {
                var cell = ImageGalleryAtlasLayout.Cell(atlasSize, i, imagesPerAtlas);
                var rect = new Rect(square.x + cell.x * size / atlasSize,
                    square.y + (atlasSize - cell.yMax) * size / atlasSize,
                    cell.width * size / atlasSize - 2, cell.height * size / atlasSize - 2);
                EditorGUI.DrawRect(rect, i < used ? new Color(.24f, .50f, .64f) : new Color(.24f, .24f, .24f));
                if (i < images.Length && thumbnails.TryGetValue(images[i], out var thumbnail) && thumbnail != null && Event.current.type == EventType.Repaint)
                    GUI.DrawTexture(rect, thumbnail, ScaleMode.ScaleToFit, true);
            }
            EditorGUILayout.LabelField(ImageGalleryLocalization.F("{0} × {0} atlas · {1} × {1} per image",
                atlasSize, atlasSize / grid).ToString(), EditorStyles.centeredGreyMiniLabel);
        }

        internal override void Draw()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            using (new EditorGUI.DisabledScope(operation != null))
            {
                EditorGUI.BeginChangeCheck();
                DrawFolder("Image folder", ref inputFolder, false);
                if (hasImageCount) EditorGUILayout.LabelField(ImageGalleryLocalization.F("Images found: {0} · {1}", imageCount, ImageGalleryAtlasEstimate.Bytes(imageBytes)));
                if (hasImageCount && imageCount > 255) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("A gallery supports up to 255 images. Split these images into smaller atlas sets."), MessageType.Warning);
                DrawFolder("New atlas folder", ref outputFolder, true);
                if (ImageGalleryAssets.IsOutsideAssets(outputFolder)) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Generated atlas output must be inside this Unity project's Assets folder."), MessageType.Warning);
                imagesPerAtlas = EditorGUILayout.IntPopup(ImageGalleryHelp.C("Images per atlas"), imagesPerAtlas, ImageGalleryAtlasLayout.Labels.Select(x => new GUIContent(x)).ToArray(), ImageGalleryAtlasLayout.Capacities);
                atlasSize = EditorGUILayout.IntPopup(ImageGalleryHelp.C("Atlas size"), atlasSize, AtlasSizeLabels.Select(x => new GUIContent(x)).ToArray(), AtlasSizes);
                advanced = EditorGUILayout.Foldout(advanced, ImageGalleryHelp.C("Advanced Settings"), true);
                if (advanced)
                {
                    includeSubfolders = ImageGalleryHelp.Toggle("Include subfolders", includeSubfolders);
                    background = (ImageGalleryAtlasBuilder.Background)EditorGUILayout.Popup(ImageGalleryHelp.C("Background"), (int)background,
                        new[] { ImageGalleryLocalization.T("Transparent"), ImageGalleryLocalization.T("Black"), ImageGalleryLocalization.T("White") });
                    sort = (ImageGalleryAtlasBuilder.SortBy)EditorGUILayout.Popup(ImageGalleryHelp.C("Sort by"), (int)sort,
                        new[] { ImageGalleryLocalization.T("Name"), ImageGalleryLocalization.T("Date modified") });
                    descending = ImageGalleryHelp.Toggle("Descending order", descending);
                    removeWhiteBorder = ImageGalleryHelp.Toggle("Remove white print border", removeWhiteBorder);
                    compression = (ImageGalleryAtlasBuilder.Compression)EditorGUILayout.Popup(ImageGalleryHelp.C("Unity texture compression"), (int)compression,
                        new[] { ImageGalleryLocalization.T("Uncompressed"), ImageGalleryLocalization.T("Compressed") });
                }
                if (EditorGUI.EndChangeCheck()) Completed = false;
            }
            EditorGUILayout.Space();
            DrawPreview();
            DrawEstimate();
            EditorGUILayout.EndScrollView();
            if (operation != null)
            {
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), progress, status);
                if (GUILayout.Button(ImageGalleryHelp.C("Cancel"))) operation.Cancel();
            }
            else
                using (new EditorGUI.DisabledScope(!hasImageCount || countError != null || imageCount == 0 || imageCount > 255))
                    if (GUILayout.Button(ImageGalleryHelp.C("Build Atlases", !hasImageCount || countError != null || imageCount == 0 || imageCount > 255 ? "Wait for scanning, then choose a folder with 1–255 images." : null), GUILayout.Height(32))) Build();
            if (statusType == MessageType.Error || statusType == MessageType.Warning) EditorGUILayout.HelpBox(status, statusType);
            if (Completed) ImageGalleryUI.Status(ImageGalleryLocalization.T("Step 1 done. Go to Step 2."), true);
        }

        private static void DrawFolder(string label, ref string path, bool output)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                path = EditorGUILayout.TextField(ImageGalleryHelp.C(label), path);
                if (!GUILayout.Button(ImageGalleryHelp.C("Browse", output ? "Creates a new folder inside Assets. Existing atlas exports are preserved." : ImageGalleryHelp.ImageFolder), GUILayout.Width(65))) return;
                string start = Directory.Exists(path) ? path : Directory.Exists(Path.GetDirectoryName(path)) ? Path.GetDirectoryName(path) : Application.dataPath;
                string picked = EditorUtility.OpenFolderPanel(ImageGalleryLocalization.T(output ? "Select a folder inside Assets for a new atlas export" : "Select the folder containing your images"), start, "");
                if (string.IsNullOrEmpty(picked)) return;
                if (output)
                {
                    string suggested = Path.GetFileName((path ?? "").TrimEnd('/', '\\'));
                    picked = NewOutputFolder(Path.Combine(picked, string.IsNullOrWhiteSpace(suggested) ? "Image Atlases" : suggested));
                    string projectRoot = Path.GetFullPath(Application.dataPath + "/..").Replace('\\', '/') + "/";
                    path = picked.Replace('\\', '/');
                    if (path.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase)) path = path.Substring(projectRoot.Length);
                }
                else path = picked;
            }
        }

        private async void Build()
        {
            if (operation != null) return;
            var source = new CancellationTokenSource();
            operation = source;
            completedFolder = null;
            Completed = false;
            statusType = MessageType.Info;
            try
            {
                if (ImageGalleryAtlasBuilder.FindImages(inputFolder, sort, descending, includeSubfolders).Length > 255) throw new InvalidOperationException("A gallery supports up to 255 images. Split these images into smaller atlas sets.");
                string requested = Path.GetFullPath(outputFolder);
                string parent = Path.GetDirectoryName(requested);
                string output = Path.GetFullPath(ImageGalleryAssets.UniqueFolder(Path.Combine(parent, ImageGalleryAssets.SafeName(Path.GetFileName(requested)))));
                string assetFolder = ImageGalleryAssets.AssetPath(output);
                var manifest = await ImageGalleryAtlasBuilder.BuildAsync(inputFolder, output, background, sort, descending,
                    source.Token, (done, total, message) => { progress = done / (float)total; status = message; if (!closed) Repaint(); }, atlasSize: atlasSize, removeWhiteBorder: removeWhiteBorder,
                    imageFormat: ImageGalleryAtlasBuilder.ImageFormat.PNG, compression: compression, compressionQuality: compressionQuality, imagesPerAtlas: imagesPerAtlas, includeSubfolders: includeSubfolders,
                    ownerDisplayName: ImageGallerySDKSession.SignedIn ? VRC.Core.APIUser.CurrentUser.displayName : "");
                AssetDatabase.Refresh();
                foreach (var atlas in manifest.atlases)
                {
                    string path = assetFolder + "/" + atlas.file;
                    ImageGalleryGenerator.ConfigureTextureImport(path, manifest);
                }
                completedFolder = assetFolder;
                if (!closed) { Completed = true; Owner?.AtlasesCompleted(assetFolder); }
                outputFolder = NewOutputFolder(outputFolder);
            }
            catch (OperationCanceledException) { statusType = MessageType.Warning; status = "Cancelled. No incomplete atlas set was published."; }
            catch (Exception ex) { status = ex.Message; statusType = MessageType.Error; Debug.LogException(ex); }
            finally { operation = null; source.Dispose(); if (!closed) Repaint(); }
        }
    }
}
#endif
