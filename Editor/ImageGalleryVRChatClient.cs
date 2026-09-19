/*
 * ImageGallery — Read VRChat prints and photos through the SDK login.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using VRC.Core;
using VRC.SDKBase.Editor.Api;

namespace ImageGalleryTools
{
    // Reuse the SDK's own saved-session restoration without constructing its panel.
    internal static class ImageGallerySDKSession
    {
        private static Task<bool> pending;
        internal static bool SignedIn => APIUser.IsLoggedIn && APIUser.CurrentUser != null;

        internal static async Task<bool> RestoreAsync()
        {
            if (SignedIn) return true;
            var request = pending ?? StartRestore();
            // Leave a slow SDK request shared until its callback finishes, so retries
            // cannot create overlapping authentication requests.
            await Task.WhenAny(request, Task.Delay(TimeSpan.FromSeconds(20)));
            return SignedIn;
        }

        private static Task<bool> StartRestore()
        {
            var completion = new TaskCompletionSource<bool>();
            var request = completion.Task;
            pending = request;
            void Finish()
            {
                if (ReferenceEquals(pending, request)) pending = null;
                completion.TrySetResult(SignedIn);
            }
            try
            {
                VRCSdkControlPanel.RefreshApiUrlSetting();
                API.SetOnlineMode(true);
                if (!ApiCredentials.Load())
                {
                    Finish();
                    return request;
                }
                APIUser.InitialFetchCurrentUser(_ => Finish(), _ => Finish());
            }
            catch (Exception)
            {
                // Do not expose credential/session data from SDK exceptions.
                Finish();
            }
            return request;
        }
    }
    internal sealed class VRChatImage
    {
        public string Id, Title, Date, Url, Kind;
        public bool Selected = true;
    }

    // All requests go through the installed SDK, which owns login, cookies and headers.
    internal sealed class ImageGalleryVRChatClient
    {
        public string UserId { get; }

        public ImageGalleryVRChatClient()
        {
            UserId = APIUser.CurrentUser?.id;
            EnsureAccount();
        }

        private void EnsureAccount()
        {
            if (string.IsNullOrEmpty(UserId) || !APIUser.IsLoggedIn || APIUser.CurrentUser?.id != UserId)
                throw new InvalidOperationException("SDK account changed or signed out. Sign in through the SDK and load images again.");
        }

        public async Task<List<VRChatImage>> ListImages(bool prints, bool gallery,
            Action<ImageGalleryText> status, CancellationToken token)
        {
            EnsureAccount();
            var results = new List<VRChatImage>();
            if (prints)
                results.AddRange(await ListKind("prints/user/" + Uri.EscapeDataString(UserId), "prints", status, token));
            if (gallery)
                results.AddRange(await ListKind("files", "photos", status, token));
            return results;
        }

        private async Task<List<VRChatImage>> ListKind(string path, string kind,
            Action<ImageGalleryText> status, CancellationToken token)
        {
            var results = new List<VRChatImage>();
            var seen = new HashSet<string>();
            for (int offset = 0; offset < 20000;)
            {
                token.ThrowIfCancellationRequested();
                status(ImageGalleryLocalization.F("Loading {0}: {1} images found...", new ImageGalleryText(kind == "prints" ? "Prints" : "Gallery photos"), results.Count));
                EnsureAccount();
                var query = new Dictionary<string, string> { ["n"] = "100", ["offset"] = offset.ToString() };
                if (kind == "photos") query["tag"] = "gallery";
                var page = await VRCApi.Get<JArray>(path, query, forceRefresh: true, cancellationToken: token);
                token.ThrowIfCancellationRequested();
                EnsureAccount();
                if (page == null) throw new InvalidOperationException("Unexpected image list response.");
                if (page.Count == 0) return results;
                int added = 0;
                foreach (var item in page.OfType<JObject>())
                {
                    string id = (string)item["id"];
                    if (string.IsNullOrEmpty(id) || !seen.Add(id)) continue;
                    added++;
                    var image = ParseImage(item, kind);
                    if (image != null) results.Add(image);
                }
                // Some versions of the prints endpoint ignore pagination entirely.
                if (added == 0) return results;
                offset += page.Count;
            }
            throw new InvalidOperationException("Image list exceeded 20,000 records. Narrow the source and retry.");
        }

        internal static VRChatImage ParseImage(JObject item, string kind)
        {
            string url = (string)item["files"]?["image"];
            string date = (string)(item["timestamp"] ?? item["createdAt"]);
            if (kind == "photos")
            {
                var version = (item["versions"] as JArray)?.OfType<JObject>()
                    .Where(v => (bool?)v["deleted"] != true
                        && ((string)v["status"] ?? "complete") == "complete"
                        && ((string)v["file"]?["status"] ?? "complete") == "complete"
                        && !string.IsNullOrEmpty((string)v["file"]?["url"]))
                    .OrderByDescending(v => (int?)v["version"] ?? 0).FirstOrDefault();
                url = (string)version?["file"]?["url"];
                date = (string)version?["created_at"];
            }
            if (string.IsNullOrEmpty(url)) return null;
            return new VRChatImage
            {
                Id = (string)item["id"], Kind = kind, Url = url, Date = date ?? "",
                Title = (string)(item["note"] ?? item["name"] ?? item["worldName"] ?? item["id"])
            };
        }

        public async Task<byte[]> Download(VRChatImage image, CancellationToken token)
        {
            EnsureAccount();
            if (!Uri.TryCreate(image.Url, UriKind.Absolute, out var uri) || uri.Scheme != "https")
                throw new InvalidOperationException("Image has an invalid download URL.");
            var bytes = await VRCApi.Get<byte[]>(image.Url, forceRefresh: true, cancellationToken: token);
            token.ThrowIfCancellationRequested();
            EnsureAccount();
            return bytes;
        }

        internal static string SafeName(string value)
        {
            return new string((value ?? "image").Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_').Take(100).ToArray());
        }

    }
}
#endif
