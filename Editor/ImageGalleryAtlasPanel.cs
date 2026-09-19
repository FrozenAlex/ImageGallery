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
        [SerializeField] private ImageGalleryAtlasBuilder.SortBy sort;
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
        private bool countingImages, hasImageCount;
        private string countError;
        private double nextFolderScan;

        internal void SetInput(string folder)
        {
            if (operation != null) return;
            inputFolder = folder;
            countedFolder = null;
            Completed = false;
        }

        private void OnEnable()
        {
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

        private void OnDisable() { closed = true; countVersion++; operation?.Cancel(); }

        internal override void Tick() { UpdateDefaultName(); RefreshImageCount(); }
        private void UpdateDefaultName()
        {
            string owner = ImageGallerySDKSession.SignedIn ? VRC.Core.APIUser.CurrentUser.displayName : "";
            string name = ImageGalleryAssets.SafeName(string.IsNullOrEmpty(owner) ? "Image Atlases" : owner + "'s Image Atlases");
            if (operation == null && (string.IsNullOrEmpty(outputFolder) || outputFolder == defaultName))
                outputFolder = ImageGalleryAssets.UniqueFolder(ImageGalleryAssets.AtlasFolder + "/" + name);
            defaultName = ImageGalleryAssets.UniqueFolder(ImageGalleryAssets.AtlasFolder + "/" + name);
        }

        private async void RefreshImageCount()
        {
            if (closed || operation != null) return;
            bool changed = !string.Equals(countedFolder, inputFolder, StringComparison.Ordinal) || countedSubfolders != includeSubfolders;
            if (!changed && (countingImages || EditorApplication.timeSinceStartup < nextFolderScan)) return;
            string folder = inputFolder;
            countedFolder = folder;
            bool recursive = includeSubfolders;
            countedSubfolders = recursive;
            int version = ++countVersion;
            countingImages = true;
            if (changed) { imageCount = 0; countError = null; hasImageCount = false; }
            try
            {
                int count = await Task.Run(() => Directory.Exists(folder)
                    ? ImageGalleryAtlasBuilder.FindImages(folder, ImageGalleryAtlasBuilder.SortBy.Name, false, recursive).Length : -1);
                if (closed || version != countVersion) return;
                imageCount = Math.Max(0, count);
                countError = count < 0 ? "Choose an existing image folder to see estimates." : null;
            }
            catch (Exception)
            {
                if (closed || version != countVersion) return;
                imageCount = 0;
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
            EditorGUILayout.LabelField(ImageGalleryLocalization.T("Estimated prefab performance"), EditorStyles.boldLabel);
            if (!hasImageCount) { EditorGUILayout.LabelField(ImageGalleryLocalization.T("Counting images...")); return; }
            if (countError != null) { EditorGUILayout.LabelField(ImageGalleryLocalization.T(countError), EditorStyles.wordWrappedLabel); return; }
            var estimate = new ImageGalleryAtlasEstimate(imageCount, atlasSize, imagesPerAtlas, compression, background);
            EditorGUILayout.LabelField(ImageGalleryLocalization.F("{0} images · {1} atlases ({2}/{3} atlas unused)",
                imageCount, estimate.AtlasCount, estimate.UnusedSlots, imagesPerAtlas).ToString());
            var rating = estimate.Rating();
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(ImageGalleryAtlasEstimate.RatingIcon(rating), GUILayout.Width(22), GUILayout.Height(22));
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
            int used = imageCount == 0 ? 0 : (imageCount - 1) % imagesPerAtlas + 1;
            for (int i = 0; i < imagesPerAtlas; i++)
            {
                var cell = ImageGalleryAtlasLayout.Cell(atlasSize, i, imagesPerAtlas);
                var rect = new Rect(square.x + cell.x * size / atlasSize,
                    square.y + (atlasSize - cell.yMax) * size / atlasSize,
                    cell.width * size / atlasSize - 2, cell.height * size / atlasSize - 2);
                EditorGUI.DrawRect(rect, i < used ? new Color(.24f, .50f, .64f) : new Color(.24f, .24f, .24f));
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
                DrawFolder(ImageGalleryLocalization.T("Image folder"), ref inputFolder, false);
                DrawFolder(ImageGalleryLocalization.T("New atlas folder"), ref outputFolder, true);
                imagesPerAtlas = EditorGUILayout.IntPopup(ImageGalleryLocalization.T("Images per atlas"), imagesPerAtlas, ImageGalleryAtlasLayout.Labels, ImageGalleryAtlasLayout.Capacities);
                atlasSize = EditorGUILayout.IntPopup(ImageGalleryLocalization.T("Atlas size"), atlasSize, AtlasSizeLabels, AtlasSizes);
                advanced = EditorGUILayout.Foldout(advanced, ImageGalleryLocalization.T("Advanced Settings"), true);
                if (advanced)
                {
                    includeSubfolders = EditorGUILayout.ToggleLeft(ImageGalleryLocalization.T("Include subfolders"), includeSubfolders);
                    background = (ImageGalleryAtlasBuilder.Background)EditorGUILayout.Popup(ImageGalleryLocalization.T("Background"), (int)background,
                        new[] { ImageGalleryLocalization.T("Transparent"), ImageGalleryLocalization.T("Black"), ImageGalleryLocalization.T("White") });
                    sort = (ImageGalleryAtlasBuilder.SortBy)EditorGUILayout.Popup(ImageGalleryLocalization.T("Sort by"), (int)sort,
                        new[] { ImageGalleryLocalization.T("Name"), ImageGalleryLocalization.T("Date modified") });
                    descending = EditorGUILayout.Toggle(ImageGalleryLocalization.T("Descending order"), descending);
                    removeWhiteBorder = EditorGUILayout.ToggleLeft(ImageGalleryLocalization.T("Remove white print border"), removeWhiteBorder);
                    compression = (ImageGalleryAtlasBuilder.Compression)EditorGUILayout.Popup(ImageGalleryLocalization.T("Unity texture compression"), (int)compression,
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
                if (GUILayout.Button(ImageGalleryLocalization.T("Cancel"))) operation.Cancel();
            }
            else
                using (new EditorGUI.DisabledScope(!hasImageCount || countError != null || imageCount == 0))
                    if (GUILayout.Button(ImageGalleryLocalization.T("Build Atlases"), GUILayout.Height(32))) Build();
            if (statusType == MessageType.Error || statusType == MessageType.Warning) EditorGUILayout.HelpBox(status, statusType);
            if (Completed) ImageGalleryUI.Status(ImageGalleryLocalization.T("Step 1 done. Go to Step 2."), true);
        }

        private static void DrawFolder(string label, ref string path, bool output)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                path = EditorGUILayout.TextField(label, path);
                if (!GUILayout.Button(ImageGalleryLocalization.T("Browse"), GUILayout.Width(65))) return;
                string picked = EditorUtility.OpenFolderPanel(label, Directory.Exists(path) ? path : Application.dataPath, "");
                if (string.IsNullOrEmpty(picked)) return;
                if (output)
                {
                    picked = NewOutputFolder(Path.Combine(picked, "Image Atlases"));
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
                string requested = Path.GetFullPath(outputFolder);
                string parent = Path.GetDirectoryName(requested);
                string output = Path.GetFullPath(ImageGalleryAssets.UniqueFolder(Path.Combine(parent, ImageGalleryAssets.SafeName(Path.GetFileName(requested)))));
                string allowed = Path.GetFullPath("Assets/jwwwun") + Path.DirectorySeparatorChar;
                if (!output.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Choose a new output folder inside Assets/jwwwun.");
                var manifest = await ImageGalleryAtlasBuilder.BuildAsync(inputFolder, output, background, sort, descending,
                    source.Token, (done, total, message) => { progress = done / (float)total; status = message; if (!closed) Repaint(); }, atlasSize: atlasSize, removeWhiteBorder: removeWhiteBorder,
                    imageFormat: ImageGalleryAtlasBuilder.ImageFormat.PNG, compression: compression, compressionQuality: compressionQuality, imagesPerAtlas: imagesPerAtlas, includeSubfolders: includeSubfolders,
                    ownerDisplayName: ImageGallerySDKSession.SignedIn ? VRC.Core.APIUser.CurrentUser.displayName : "");
                AssetDatabase.Refresh();
                string assetFolder = "Assets" + output.Substring(Path.GetFullPath(Application.dataPath).Length).Replace('\\', '/');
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