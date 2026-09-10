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

namespace PhotoSystemTools
{
    public sealed partial class PSGDownloadWindow : EditorWindow
    {
        // Account and authentication are owned by the VRChat SDK. Image URLs stay in memory.
        [NonSerialized] private string observedUserId;
        [NonSerialized] private PSGVRChatClient client;
        [NonSerialized] private CancellationTokenSource operation;
        [NonSerialized] private List<VRChatImage> images = new List<VRChatImage>();
        [SerializeField] private string outputFolder = "";
        [SerializeField] private bool prints = true, gallery;
        private Vector2 scroll;
        private float headerHeight = 200f, footerHeight = 150f;
        private PSGText status = "Sign in to load your VRChat images.";
        private MessageType statusType = MessageType.Info;
        private float progress;
        private bool closed;
        private bool restoringSession;
        private int restoreVersion;
        private bool Busy => operation != null;
        private bool SignedIn => PSGSDKSession.SignedIn;

        [MenuItem("Tools/Photo System/1. VRChat Image Downloader", false, 100)]
        public static void Open() => GetWindow<PSGDownloadWindow>(PSGLocalization.T("VRChat Images"));

        private void OnEnable()
        {
            closed = false;
            restoringSession = false;
            PSGLocalization.Watch(this, "VRChat Images");
            observedUserId = SignedIn ? APIUser.CurrentUser.id : null;
            minSize = new Vector2(660, 600);
            if (string.IsNullOrEmpty(outputFolder))
                outputFolder = Path.GetFullPath(Path.Combine(Application.dataPath, "../PhotoDownloads"));
            RestoreSavedSession();
        }

        private void OnDisable()
        {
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
                bool restored = await PSGSDKSession.RestoreAsync();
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
        private void OnGUI()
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
            PSGLocalization.DrawSelector();
            EditorGUILayout.Space(4, false);
            EditorGUILayout.LabelField(PSGLocalization.T("VRChat Image Downloader"), EditorStyles.boldLabel);
            EditorGUILayout.LabelField(PSGLocalization.T("Download your prints and uploaded gallery photos for the atlas builder."), EditorStyles.wordWrappedLabel);
            EditorGUILayout.Space(8, false);

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            using (new EditorGUI.DisabledScope(Busy))
            {
                EditorGUILayout.LabelField(SignedIn ? PSGLocalization.F("SDK account: {0}", APIUser.CurrentUser.displayName).ToString() : PSGLocalization.T("Sign in through the VRChat SDK"), EditorStyles.boldLabel);
                EditorGUILayout.LabelField(PSGLocalization.T("Restores your saved SDK login automatically. New logins and two-factor authentication use the SDK panel."), EditorStyles.wordWrappedMiniLabel);
                if (!SignedIn)
                    using (new EditorGUI.DisabledScope(restoringSession))
                        if (GUILayout.Button(PSGLocalization.T(restoringSession ? "Restoring saved SDK session..." : "Retry saved SDK session")))
                            RestoreSavedSession();
                if (GUILayout.Button(SignedIn ? PSGLocalization.T("Open SDK account panel") : PSGLocalization.T("Open VRChat SDK to sign in")))
                    EditorApplication.ExecuteMenuItem("VRChat SDK/Show Control Panel");
            }

            using (new EditorGUI.DisabledScope(Busy))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    prints = EditorGUILayout.ToggleLeft(PSGLocalization.T("Prints"), prints, GUILayout.Width(100));
                    gallery = EditorGUILayout.ToggleLeft(PSGLocalization.T("Gallery photos"), gallery);
                    using (new EditorGUI.DisabledScope(!SignedIn || (!prints && !gallery)))
                        if (GUILayout.Button(PSGLocalization.T("Load images"), GUILayout.Width(150))) Run(LoadImages);
                }
                EditorGUILayout.LabelField(PSGLocalization.T("Gallery includes uploaded images; local camera screenshots are not available through the API."), EditorStyles.wordWrappedMiniLabel);
            }

            using (new EditorGUILayout.HorizontalScope())
            using (new EditorGUI.DisabledScope(Busy))
            {
                EditorGUILayout.LabelField(PSGLocalization.F("{0} images • {1} selected", images.Count, selected).ToString(), EditorStyles.boldLabel);
                if (GUILayout.Button(PSGLocalization.T("All"), GUILayout.Width(45))) images.ForEach(i => i.Selected = true);
                if (GUILayout.Button(PSGLocalization.T("None"), GUILayout.Width(115))) images.ForEach(i => i.Selected = false);
            }
        }

        private void DrawImageList(float height)
        {
            scroll = EditorGUILayout.BeginScrollView(scroll, GUI.skin.box, GUILayout.Height(height), GUILayout.ExpandWidth(true));
            using (new EditorGUI.DisabledScope(Busy))
            {
                if (images.Count == 0) EditorGUILayout.LabelField(PSGLocalization.T("Load images to choose what to download."), EditorStyles.centeredGreyMiniLabel);
                foreach (var image in images)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        image.Selected = EditorGUILayout.Toggle(image.Selected, GUILayout.Width(20), GUILayout.Height(PreviewSize));
                        DrawPreview(image);
                        EditorGUILayout.LabelField(new GUIContent(string.IsNullOrWhiteSpace(image.Title) ? image.Id : image.Title, image.Id), GUILayout.Height(PreviewSize));
                        EditorGUILayout.LabelField(image.Kind == "prints" ? PSGLocalization.T("Print") : PSGLocalization.T("Gallery"), GUILayout.Width(80), GUILayout.Height(PreviewSize));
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
                    outputFolder = EditorGUILayout.TextField(PSGLocalization.T("Download folder"), outputFolder);
                    if (GUILayout.Button(PSGLocalization.T("Browse"), GUILayout.Width(70)))
                    {
                        string folder = EditorUtility.OpenFolderPanel(PSGLocalization.T("Download VRChat images"), outputFolder, "");
                        if (!string.IsNullOrEmpty(folder)) outputFolder = folder;
                    }
                }
                EditorGUILayout.LabelField(PSGLocalization.T("Saved by account into prints / photos folders. Existing PNGs are skipped."), EditorStyles.wordWrappedMiniLabel);
                using (new EditorGUI.DisabledScope(!SignedIn || selected == 0 || string.IsNullOrWhiteSpace(outputFolder)))
                    if (GUILayout.Button(PSGLocalization.F("Download selected ({0})", selected).ToString(), GUILayout.Height(30))) Run(DownloadSelected);
            }
            if (Busy)
            {
                EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(), progress, status);
                if (GUILayout.Button(PSGLocalization.T("Cancel"))) { operation.Cancel(); status = "Cancelling..."; }
            }
            EditorGUILayout.HelpBox(status, statusType);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!Directory.Exists(outputFolder)))
                    if (GUILayout.Button(PSGLocalization.T("Open download folder"))) EditorUtility.RevealInFinder(outputFolder);
                if (GUILayout.Button(PSGLocalization.T("Open Atlas Builder")))
                    PSGAtlasWindow.OpenWithInput(AtlasInputFolder());
            }
        }

        private string AtlasInputFolder()
        {
            string user = client?.UserId ?? (SignedIn ? APIUser.CurrentUser.id : null);
            if (string.IsNullOrEmpty(user)) return outputFolder;
            string account = Path.Combine(outputFolder, PSGVRChatClient.SafeName(user));
            if (prints && gallery) return account;
            return Path.Combine(account, prints ? "prints" : "photos");
        }
        private void OnInspectorUpdate()
        {
            string userId = SignedIn ? APIUser.CurrentUser.id : null;
            if (userId != observedUserId)
            {
                operation?.Cancel();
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
            else status = PSGLocalization.F("VRChat request failed (HTTP {0}). Please try again later.", (int)code);
        }

        private async void Run(Func<CancellationToken, Task> work)
        {
            if (Busy) return;
            var source = new CancellationTokenSource();
            operation = source;
            statusType = MessageType.Info;
            progress = 0;
            try { await work(source.Token); }
            catch (OperationCanceledException)
            {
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
            var activeClient = new PSGVRChatClient();
            client = activeClient;
            images = await activeClient.ListImages(prints, gallery, s => { status = s; if (!closed) Repaint(); }, token);
            token.ThrowIfCancellationRequested();
            _ = LoadPreviews(activeClient, images.ToArray(), string.IsNullOrWhiteSpace(outputFolder)
                ? Path.GetFullPath(Path.Combine(Application.dataPath, "../PhotoDownloads")) : outputFolder);
            status = images.Count == 0 ? new PSGText("No downloadable images found for the selected sources.") : PSGLocalization.F("Loaded {0} images. Select images to download.", images.Count);
        }

        private async Task DownloadSelected(CancellationToken token)
        {
            var selection = images.Where(i => i.Selected).ToArray();
            var activeClient = client;
            if (activeClient == null) throw new InvalidOperationException("Load images for the current SDK account first.");
            string accountFolder = Path.Combine(Path.GetFullPath(outputFolder), PSGVRChatClient.SafeName(activeClient.UserId));
            int saved = 0, skipped = 0;
            for (int i = 0; i < selection.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                var image = selection[i];
                string folder = Path.Combine(accountFolder, image.Kind);
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, PSGVRChatClient.SafeName(image.Id) + ".png");
                status = PSGLocalization.F("Downloading {0} / {1}...", i + 1, selection.Length);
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
            status = PSGLocalization.F("Done: {0} downloaded, {1} already saved. Use the account's prints or photos folder as the atlas input.", saved, skipped);
        }
    }
}
#endif
