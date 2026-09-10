#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading;
using UnityEditor;
using UnityEngine;

namespace PhotoSystemTools
{
    public sealed class PSGAtlasWindow : EditorWindow
    {
        [SerializeField] private string inputFolder = "";
        [SerializeField] private string outputFolder = "Assets/jwwwun/PrintsAtlas";
        [SerializeField] private PSGAtlasBuilder.Background background;
        [SerializeField] private PSGAtlasBuilder.SortBy sort;
        [SerializeField] private bool descending;
        [SerializeField] private bool removeWhiteBorder;
        [SerializeField] private int atlasSize = 2048;
        [SerializeField] private PSGAtlasBuilder.Compression compression = PSGAtlasBuilder.Compression.Compressed;
        [SerializeField] private int compressionQuality = 50;
        [SerializeField] private PSGAtlasBuilder.ImageFormat imageFormat;
        [SerializeField] private int imageQuality = 85;
        private static readonly int[] AtlasSizes = { 512, 1024, 2048, 4096, 8192 };
        private static readonly string[] AtlasSizeLabels = { "512 × 512", "1024 × 1024", "2048 × 2048", "4096 × 4096", "8192 × 8192" };
        private bool InvalidJpeg => imageFormat == PSGAtlasBuilder.ImageFormat.JPEG && background == PSGAtlasBuilder.Background.Transparent;
        private CancellationTokenSource operation;
        private PSGText status = "Choose a folder of downloaded PNG or JPEG images.";
        private string completedFolder;
        private MessageType statusType = MessageType.Info;
        private float progress;
        private bool closed;
        private Vector2 scroll;

        [MenuItem("Tools/Photo System/2. Photo Atlas Builder", false, 101)]
        public static void Open() => OpenWithInput(null);

        internal static void OpenWithInput(string folder)
        {
            var window = GetWindow<PSGAtlasWindow>(PSGLocalization.T("Photo Atlases"));
            if (window.operation == null && !string.IsNullOrEmpty(folder)) window.inputFolder = folder;
            window.Show();
        }

        private void OnEnable()
        {
            closed = false;
            PSGLocalization.Watch(this, "Photo Atlases");
            minSize = new Vector2(640, 450);
            if (string.IsNullOrEmpty(inputFolder)) inputFolder = Path.GetFullPath("PhotoDownloads");
            outputFolder = NewOutputFolder(outputFolder);
        }

        private void OnDisable() { closed = true; operation?.Cancel(); }

        private static string NewOutputFolder(string folder)
        {
            string candidate = folder;
            int suffix = 2;
            while (Directory.Exists(candidate) || File.Exists(candidate)) candidate = folder.TrimEnd('/', '\\') + "_" + suffix++;
            return candidate;
        }

        private void OnGUI()
        {
            PSGLocalization.DrawSelector();
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(PSGLocalization.T("Photo Atlas Builder"), EditorStyles.boldLabel);
            EditorGUILayout.LabelField(PSGLocalization.T("Packs four images per atlas, preserving proportions."), EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space();
            using (new EditorGUI.DisabledScope(operation != null))
            {
                DrawFolder(PSGLocalization.T("Image folder"), ref inputFolder, false);
                EditorGUILayout.LabelField(PSGLocalization.T("PNG and JPEG • Choose the account's prints or photos folder."), EditorStyles.wordWrappedMiniLabel);
                DrawFolder(PSGLocalization.T("New atlas folder"), ref outputFolder, true);
                EditorGUILayout.LabelField(PSGLocalization.T("Use a new folder under Assets/jwwwun. Existing atlases are preserved."), EditorStyles.wordWrappedMiniLabel);
                EditorGUILayout.Space();
                atlasSize = EditorGUILayout.IntPopup(PSGLocalization.T("Atlas size"), atlasSize, AtlasSizeLabels, AtlasSizes);
                EditorGUILayout.LabelField(PSGLocalization.F("Each photo fits within {0} × {0} pixels. Smaller atlases use less memory and disk space.", atlasSize / 2).ToString(), EditorStyles.wordWrappedMiniLabel);
                compression = (PSGAtlasBuilder.Compression)EditorGUILayout.Popup(PSGLocalization.T("Unity texture compression"), (int)compression,
                    new[] { PSGLocalization.T("Uncompressed"), PSGLocalization.T("Compressed"), PSGLocalization.T("Crunch (smaller download)") });
                if (compression == PSGAtlasBuilder.Compression.Crunch)
                    compressionQuality = EditorGUILayout.IntSlider(PSGLocalization.T("Crunch quality"), compressionQuality, 0, 100);
                EditorGUILayout.LabelField(PSGLocalization.T("Texture compression reduces avatar texture memory. Crunch also reduces download size but takes longer to import; it does not shrink the source image file."), EditorStyles.wordWrappedMiniLabel);
                imageFormat = (PSGAtlasBuilder.ImageFormat)EditorGUILayout.Popup(PSGLocalization.T("Image file format"), (int)imageFormat,
                    new[] { PSGLocalization.T("PNG (lossless, transparency)"), PSGLocalization.T("JPEG (smaller, opaque)") });
                if (imageFormat == PSGAtlasBuilder.ImageFormat.JPEG)
                    imageQuality = EditorGUILayout.IntSlider(PSGLocalization.T("JPEG quality"), imageQuality, 1, 100);
                EditorGUILayout.Space();
                background = (PSGAtlasBuilder.Background)EditorGUILayout.Popup(PSGLocalization.T("Background"), (int)background, new[] { PSGLocalization.T("Transparent"), PSGLocalization.T("Black"), PSGLocalization.T("White") });
                if (InvalidJpeg)
                    EditorGUILayout.HelpBox(PSGLocalization.T("JPEG needs a black or white background. Use PNG for transparency."), MessageType.Warning);
                sort = (PSGAtlasBuilder.SortBy)EditorGUILayout.Popup(PSGLocalization.T("Sort by"), (int)sort, new[] { PSGLocalization.T("Name"), PSGLocalization.T("Date modified") });
                descending = EditorGUILayout.Toggle(PSGLocalization.T("Descending order"), descending);
                EditorGUILayout.Space();
                removeWhiteBorder = EditorGUILayout.ToggleLeft(PSGLocalization.T("Remove white print border"), removeWhiteBorder);
                if (removeWhiteBorder)
                    EditorGUILayout.HelpBox(PSGLocalization.T("Remove print borders before packing. Originals are preserved."), MessageType.Info);
            }
            EditorGUILayout.EndScrollView();
            if (operation != null)
            {
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), progress, status);
                if (GUILayout.Button(PSGLocalization.T("Cancel"))) operation.Cancel();
            }
            else
                using (new EditorGUI.DisabledScope(InvalidJpeg))
                    if (GUILayout.Button(PSGLocalization.T("Build Atlases"), GUILayout.Height(32))) Build();
            EditorGUILayout.HelpBox(status, statusType);
            using (new EditorGUI.DisabledScope(operation != null))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(PSGLocalization.T("VRChat Image Downloader"))) PSGDownloadWindow.Open();
                using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(completedFolder)))
                    if (GUILayout.Button(PSGLocalization.T("Build Photo System"))) PhotoSystemWindow.OpenForManifest(completedFolder);
            }
            EditorGUILayout.Space();
        }

        private static void DrawFolder(string label, ref string path, bool output)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                path = EditorGUILayout.TextField(label, path);
                if (!GUILayout.Button(PSGLocalization.T("Browse"), GUILayout.Width(65))) return;
                string picked = EditorUtility.OpenFolderPanel(label, Directory.Exists(path) ? path : Application.dataPath, "");
                if (string.IsNullOrEmpty(picked)) return;
                if (output)
                {
                    picked = NewOutputFolder(Path.Combine(picked, "PhotoAtlases"));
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
            statusType = MessageType.Info;
            try
            {
                string output = Path.GetFullPath(outputFolder);
                string allowed = Path.GetFullPath("Assets/jwwwun") + Path.DirectorySeparatorChar;
                if (!output.StartsWith(allowed, StringComparison.OrdinalIgnoreCase))
                    throw new ArgumentException("Choose a new output folder inside Assets/jwwwun.");
                var manifest = await PSGAtlasBuilder.BuildAsync(inputFolder, output, background, sort, descending,
                    source.Token, (done, total, message) => { progress = done / (float)total; status = message; if (!closed) Repaint(); }, atlasSize: atlasSize, removeWhiteBorder: removeWhiteBorder,
                    imageFormat: imageFormat, imageQuality: imageQuality, compression: compression, compressionQuality: compressionQuality);
                AssetDatabase.Refresh();
                string assetFolder = "Assets" + output.Substring(Path.GetFullPath(Application.dataPath).Length).Replace('\\', '/');
                foreach (var atlas in manifest.atlases)
                {
                    string path = assetFolder + "/" + atlas.file;
                    PhotoSystemGenerator.ConfigureTextureImport(path, manifest);
                }
                completedFolder = assetFolder;
                status = PSGLocalization.F("Built {0} atlas(es) in {1}. Ready for Photo System Builder.", manifest.atlases.Count, assetFolder);
                outputFolder = NewOutputFolder(outputFolder);
            }
            catch (OperationCanceledException) { status = "Cancelled. No incomplete atlas set was published."; }
            catch (Exception ex) { status = ex.Message; statusType = MessageType.Error; Debug.LogException(ex); }
            finally { operation = null; source.Dispose(); if (!closed) Repaint(); }
        }
    }
}
#endif