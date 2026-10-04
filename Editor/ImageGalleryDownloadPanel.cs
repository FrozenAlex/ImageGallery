/*
 * ImageGallery — Import selected images using the VRChat SDK session.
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
using System.Net.Http;
using System.Net;
using VRC.Core;
using VRC.SDKBase.Editor.Api;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ImageGalleryTools
{
    public sealed partial class ImageGalleryDownloadPanel : ImageGalleryPanel
    {
        // Account and authentication are owned by the VRChat SDK. Image URLs stay in memory.
        [NonSerialized] private string observedUserId;
        [NonSerialized] private ImageGalleryVRChatClient client;
        [NonSerialized] private CancellationTokenSource operation;
        [NonSerialized] private List<VRChatImage> images = new List<VRChatImage>();
        [SerializeField] private string outputFolder = "";
        [SerializeField] private bool prints = true, gallery;
        private Vector2 scroll;
        private float headerHeight = 200f, footerHeight = 150f;
        private ImageGalleryText status = "Sign in to load your VRChat images.";
        private MessageType statusType = MessageType.Info;
        private float progress;
        private bool closed;
        private bool restoringSession;
        private int restoreVersion;
        private bool Busy => operation != null;
        private bool SignedIn => ImageGallerySDKSession.SignedIn;

        private void OnEnable()
        {
            if (!Application.isBatchMode) outputFolder = EditorPrefs.GetString("ImageGallery.DownloadFolder." + Hash128.Compute(Application.dataPath), outputFolder);
            outputFolder = ImageGalleryAssets.UpdatedOutputFolder(outputFolder, "Step 0. VRCImageDownloads", ImageGalleryAssets.DownloadFolder);
            closed = false;
            restoringSession = false;
            observedUserId = SignedIn ? APIUser.CurrentUser.id : null;
            if (string.IsNullOrEmpty(outputFolder))
                outputFolder = Path.GetFullPath(ImageGalleryAssets.DownloadFolder);
            RestoreSavedSession();
        }

        private void OnDisable()
        {
            if (!Application.isBatchMode) EditorPrefs.SetString("ImageGallery.DownloadFolder." + Hash128.Compute(Application.dataPath), outputFolder ?? "");
            closed = true;
            restoreVersion++;
            operation?.Cancel();
            ClearPreviews();
            client = null;
            images.Clear();
        }

        private async void RestoreSavedSession()
        {
            if (closed || restoringSession || Busy) return;
            if (SignedIn)
            {
                status = "SDK connected. Choose a source and load images.";
                return;
            }
            int version = ++restoreVersion;
            restoringSession = true;
            statusType = MessageType.Info;
            status = "Restoring saved SDK session...";
            try
            {
                bool restored = await ImageGallerySDKSession.RestoreAsync();
                if (closed || version != restoreVersion) return;
                status = restored
                    ? "SDK connected. Choose a source and load images."
                    : "Could not restore the saved SDK session. Sign in through the SDK, then return here.";
            }
            finally
            {
                if (!closed && version == restoreVersion)
                {
                    restoringSession = false;
                    Repaint();
                }
            }
        }
        internal override void Draw()
        {
            const float padding = 6f;
            int selected = images.Count(i => i.Selected);
            float width = Mathf.Max(1f, position.width - padding * 2f);
            // Measure the natural heights of the controls, including wrapped text.
            // Reserve those regions and give the list every remaining pixel.
            var headerRect = new Rect(padding, padding, width, headerHeight);
            var footerRect = new Rect(padding, position.height - padding - footerHeight, width, footerHeight);
            var listRect = new Rect(padding, headerRect.yMax + padding, width,
                Mathf.Max(1f, footerRect.y - headerRect.yMax - padding * 2f));

            using (new GUILayout.AreaScope(headerRect))
            using (var header = new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(false)))
            {
                DrawHeader(selected);
                MeasureHeight(header.rect, ref headerHeight);
            }
            using (new GUILayout.AreaScope(listRect))
                DrawImageList(listRect.height);
            using (new GUILayout.AreaScope(footerRect))
            using (var footer = new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(false)))
            {
                DrawFooter(selected);
                MeasureHeight(footer.rect, ref footerHeight);
            }
        }

        private void MeasureHeight(Rect rect, ref float height)
        {
            if (Event.current.type != EventType.Repaint || rect.height <= 0f) return;
            float measured = Mathf.Ceil(rect.height);
            if (Mathf.Approximately(height, measured)) return;
            height = measured;
            Repaint();
        }

        private void DrawHeader(int selected)
        {
            EditorGUILayout.HelpBox(ImageGalleryLocalization.T("Optional: import images from VRChat, or go straight to Step 1 with your own image folder."), MessageType.Info);
            EditorGUILayout.Space(8, false);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            using (new EditorGUI.DisabledScope(Busy))
            {
                ImageGalleryUI.Status(SignedIn ? ImageGalleryLocalization.F("SDK account: {0}", APIUser.CurrentUser.displayName).ToString() : ImageGalleryLocalization.T("Sign in through the VRChat SDK"), SignedIn);
                EditorGUILayout.LabelField(ImageGalleryLocalization.T("This reuses your login in VRChat SDK > Show Control Panel > Authentication."), EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button(SignedIn ? ImageGalleryHelp.C("Open SDK account panel") : ImageGalleryHelp.C("Open VRChat SDK to sign in")))
                    EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            }

            using (new EditorGUI.DisabledScope(Busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    prints = EditorGUILayout.ToggleLeft(ImageGalleryHelp.C("Prints"), prints, GUILayout.Width(100));
                    gallery = EditorGUILayout.ToggleLeft(ImageGalleryHelp.C("Gallery photos"), gallery);
                    using (new EditorGUI.DisabledScope(!SignedIn || (!prints && !gallery)))
                    {
                        var loadStyle = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold, wordWrap = true };
                        if (GUILayout.Button(ImageGalleryHelp.C("Load images"), loadStyle,
                            GUILayout.Width(180), GUILayout.MinHeight(30))) Run(LoadImages);
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(Busy))
            {
                EditorGUILayout.LabelField(ImageGalleryLocalization.F("{0} images • {1} selected", images.Count, selected).ToString(), EditorStyles.boldLabel);
                if (GUILayout.Button(ImageGalleryHelp.C("All"), GUILayout.Width(45))) images.ForEach(i => i.Selected = true);
                if (GUILayout.Button(ImageGalleryHelp.C("None"), GUILayout.Width(115))) images.ForEach(i => i.Selected = false);
            }
        }

        private void DrawImageList(float height)
        {
            scroll = EditorGUILayout.BeginScrollView(scroll, GUI.skin.box, GUILayout.Height(height), GUILayout.ExpandWidth(true));
            using (new EditorGUI.DisabledScope(Busy))
            {
                if (images.Count == 0) EditorGUILayout.LabelField(ImageGalleryLocalization.T("Load images to choose what to download."), EditorStyles.centeredGreyMiniLabel);
                foreach (var image in images)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        image.Selected = EditorGUILayout.Toggle(new GUIContent("", ImageGalleryLocalization.T("Select this image for download.")), image.Selected, GUILayout.Width(20), GUILayout.Height(PreviewSize));
                        DrawPreview(image);
                        EditorGUILayout.LabelField(new GUIContent(string.IsNullOrWhiteSpace(image.Title) ? image.Id : image.Title, image.Id), GUILayout.Height(PreviewSize));
                        EditorGUILayout.LabelField(image.Kind == "prints" ? ImageGalleryLocalization.T("Print") : ImageGalleryLocalization.T("Gallery"), GUILayout.Width(80), GUILayout.Height(PreviewSize));
                        EditorGUILayout.LabelField(image.Date.Length >= 10 ? image.Date.Substring(0, 10) : image.Date, GUILayout.Width(82), GUILayout.Height(PreviewSize));
                    }
                }
            }
            EditorGUILayout.EndScrollView();

        }

        private void DrawFooter(int selected)
        {
            using (new EditorGUI.DisabledScope(Busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    outputFolder = EditorGUILayout.TextField(ImageGalleryHelp.C("Download folder"), outputFolder);
                    if (GUILayout.Button(ImageGalleryHelp.C("Browse", "Local destination for downloaded images. Completed downloads become the Step 1 input folder."), GUILayout.Width(70)))
                    {
                        string folder = EditorUtility.OpenFolderPanel(ImageGalleryLocalization.T("Download VRChat images"), outputFolder, "");
                        if (!string.IsNullOrEmpty(folder)) outputFolder = folder;
                    }
                }
                using (new EditorGUI.DisabledScope(!SignedIn || selected == 0 || string.IsNullOrWhiteSpace(outputFolder)))
                    if (GUILayout.Button(new GUIContent(ImageGalleryLocalization.F("Download selected ({0})", selected).ToString(), ImageGalleryHelp.Tooltip("Download selected")), GUILayout.Height(30))) Run(DownloadSelected);
            }
            if (Busy)
            {
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), progress, status);
                if (GUILayout.Button(ImageGalleryHelp.C("Cancel"))) { operation.Cancel(); status = "Cancelling..."; }
            }
            if (statusType == MessageType.Error || statusType == MessageType.Warning)
                EditorGUILayout.HelpBox(status, statusType);
            if (Completed) ImageGalleryUI.Status(ImageGalleryLocalization.T("Step 0 done. Go to Step 1."), true);
        }

        private string AtlasInputFolder()
        {
            string user = client?.UserId ?? (SignedIn ? APIUser.CurrentUser.id : null);
            if (string.IsNullOrEmpty(user)) return outputFolder;
            string account = Path.Combine(outputFolder, ImageGalleryVRChatClient.SafeName(user));
            if (prints && gallery) return account;
            return Path.Combine(account, prints ? "prints" : "photos");
        }
        internal override void Tick()
        {
            string userId = SignedIn ? APIUser.CurrentUser.id : null;
            if (userId != observedUserId)
            {
                operation?.Cancel();
                Completed = false;
                ClearPreviews();
                images.Clear();
                client = null;
                observedUserId = userId;
                status = userId == null ? "Sign in through the VRChat SDK." : "SDK connected. Choose a source and load images.";
                statusType = MessageType.Info;
            }
            Repaint();
        }

        private void ApiFailure(HttpStatusCode code)
        {
            statusType = MessageType.Error;
            if (code == HttpStatusCode.Unauthorized)
                status = "SDK session expired. Sign in again through the SDK account panel.";
            else if ((int)code == 429)
                status = "VRChat is rate limiting requests. Wait a few minutes, then retry.";
            else if (code == HttpStatusCode.Forbidden)
                status = "VRChat denied access to these images (403). Check your SDK account.";
            else status = ImageGalleryLocalization.F("VRChat request failed (HTTP {0}). Please try again later.", (int)code);
        }

        private async void Run(Func<CancellationToken, Task> work)
        {
            if (Busy) return;
            var source = new CancellationTokenSource();
            operation = source;
            Completed = false;
            statusType = MessageType.Info;
            progress = 0;
            try { await work(source.Token); }
            catch (OperationCanceledException)
            {
                statusType = MessageType.Warning;
                status = source.IsCancellationRequested ? "Cancelled. Completed downloads are kept." : "Request timed out. Please try again.";
            }
            catch (ApiErrorException e) { ApiFailure(e.StatusCode); }
            catch (RequestFailedException e) { ApiFailure(e.StatusCode); }
            catch (HttpRequestException) { status = "Connection failed. Check your internet connection and retry."; statusType = MessageType.Error; }
            catch (Exception e) { status = e.Message; statusType = MessageType.Error; }
            finally
            {
                operation = null;
                source.Dispose();
                if (!closed) Repaint();
            }
        }

        private async Task LoadImages(CancellationToken token)
        {
            ClearPreviews();
            images.Clear();
            var activeClient = new ImageGalleryVRChatClient();
            client = activeClient;
            var loaded = await activeClient.ListImages(prints, gallery, s => { status = s; if (!closed) Repaint(); }, token);
            token.ThrowIfCancellationRequested();
            if (closed || !SignedIn || APIUser.CurrentUser.id != activeClient.UserId) return;
            images = loaded;
            _ = LoadPreviews(activeClient, images.ToArray(), string.IsNullOrWhiteSpace(outputFolder)
                ? Path.GetFullPath(ImageGalleryAssets.DownloadFolder) : outputFolder);
            status = images.Count == 0 ? new ImageGalleryText("No downloadable images found for the selected sources.") : ImageGalleryLocalization.F("Loaded {0} images. Select images to download.", images.Count);
        }

        private async Task DownloadSelected(CancellationToken token)
        {
            var selection = images.Where(i => i.Selected).ToArray();
            var activeClient = client;
            if (activeClient == null) throw new InvalidOperationException("Load images for the current SDK account first.");
            string accountFolder = Path.Combine(Path.GetFullPath(outputFolder), ImageGalleryVRChatClient.SafeName(activeClient.UserId));
            int saved = 0, skipped = 0;
            for (int i = 0; i < selection.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                var image = selection[i];
                string folder = Path.Combine(accountFolder, image.Kind);
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, ImageGalleryVRChatClient.SafeName(image.Id) + ".png");
                status = ImageGalleryLocalization.F("Downloading {0} / {1}...", i + 1, selection.Length);
                Repaint();
                if (File.Exists(path) && new FileInfo(path).Length > 0) skipped++;
                else
                {
                    var bytes = await activeClient.Download(image, token);
                    token.ThrowIfCancellationRequested();
                    // Decode and normalize to PNG so the atlas builder gets real image files.
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    try
                    {
                        if (!ImageConversion.LoadImage(texture, bytes))
                            throw new InvalidDataException("Downloaded file could not be decoded as an image.");
                        string temporary = path + ".partial";
                        try
                        {
                            File.WriteAllBytes(temporary, texture.EncodeToPNG());
                            if (File.Exists(path)) File.Delete(path); // Replace an empty, incomplete file only.
                            File.Move(temporary, path);
                        }
                        finally { if (File.Exists(temporary)) File.Delete(temporary); }
                        saved++;
                    }
                    finally { DestroyImmediate(texture); }
                }
                progress = (i + 1f) / selection.Length;
            }
            AssetDatabase.Refresh();
            token.ThrowIfCancellationRequested();
            if (!closed) { Completed = true; Owner?.DownloadsCompleted(AtlasInputFolder()); }
        }
    }
}
#endif
