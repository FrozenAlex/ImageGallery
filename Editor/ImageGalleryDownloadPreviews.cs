/*
 * ImageGallery — Manage asynchronous image previews.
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
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

namespace ImageGalleryTools
{
    public sealed partial class ImageGalleryDownloadPanel
    {
        private const int PreviewSize = 64;
        [NonSerialized] private readonly Dictionary<VRChatImage, Texture2D> previews = new Dictionary<VRChatImage, Texture2D>();
        [NonSerialized] private readonly HashSet<VRChatImage> failedPreviews = new HashSet<VRChatImage>();
        [NonSerialized] private CancellationTokenSource previewOperation;

        private void DrawPreview(VRChatImage image)
        {
            var rect = GUILayoutUtility.GetRect(PreviewSize, PreviewSize,
                GUILayout.Width(PreviewSize), GUILayout.Height(PreviewSize));
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.12f));
            if (previews.TryGetValue(image, out var texture) && texture != null)
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, true);
            else
                GUI.Label(rect, ImageGalleryLocalization.T(failedPreviews.Contains(image) ? "No preview" : "Loading..."), EditorStyles.centeredGreyMiniLabel);
            GUI.Label(rect, new GUIContent("", ImageGalleryLocalization.T("Preview of the image to download.")));
        }

        private void ClearPreviews()
        {
            previewOperation?.Cancel();
            previewOperation = null;
            foreach (var texture in previews.Values)
                if (texture != null) DestroyImmediate(texture);
            previews.Clear();
            failedPreviews.Clear();
        }

        private async Task LoadPreviews(ImageGalleryVRChatClient activeClient, VRChatImage[] snapshot, string downloadFolder)
        {
            var source = new CancellationTokenSource();
            previewOperation = source;
            var token = source.Token;
            try
            {
                foreach (var image in snapshot)
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        string localPath = Path.Combine(downloadFolder, ImageGalleryVRChatClient.SafeName(activeClient.UserId),
                            image.Kind, ImageGalleryVRChatClient.SafeName(image.Id) + ".png");
                        bool remote = !File.Exists(localPath);
                        byte[] bytes = remote ? await activeClient.Download(image, token)
                            : await Task.Run(() => File.ReadAllBytes(localPath), token);
                        token.ThrowIfCancellationRequested();
                        if (closed || !SignedIn || APIUserId() != activeClient.UserId) return;
                        previews[image] = CreatePreview(bytes);
                    }
                    catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
                    catch (Exception)
                    {
                        // A missing preview must not prevent selecting or downloading the image.
                        if (!token.IsCancellationRequested) failedPreviews.Add(image);
                    }
                    if (!closed) Repaint();
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                if (previewOperation == source) previewOperation = null;
                source.Dispose();
            }
        }

        private static string APIUserId() => VRC.Core.APIUser.CurrentUser?.id;

        private static Texture2D CreatePreview(byte[] bytes)
        {
            var fullSize = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D preview = null;
            RenderTexture target = null;
            var previous = RenderTexture.active;
            try
            {
                if (!ImageConversion.LoadImage(fullSize, bytes)) throw new InvalidDataException("Invalid preview image.");
                float scale = PreviewSize / (float)Mathf.Max(fullSize.width, fullSize.height);
                int width = Mathf.Max(1, Mathf.RoundToInt(fullSize.width * scale));
                int height = Mathf.Max(1, Mathf.RoundToInt(fullSize.height * scale));
                target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                Graphics.Blit(fullSize, target);
                RenderTexture.active = target;
                preview = new Texture2D(width, height, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    filterMode = FilterMode.Bilinear,
                    wrapMode = TextureWrapMode.Clamp
                };
                preview.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                preview.Apply(false, true);
                return preview;
            }
            catch
            {
                if (preview != null) DestroyImmediate(preview);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                DestroyImmediate(fullSize);
            }
        }
    }
}
#endif
