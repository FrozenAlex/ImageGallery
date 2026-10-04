#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using VRC.SDK3A.Editor;
using VRC;
using VRC.Core;
using VRC.Utility;
using VRC.SDKBase;
using VRC.SDKBase.Editor.BuildPipeline;
using VRC.SDKBase.Editor.Validation;
using VRC.SDKBase.Validation;

namespace ImageGalleryTools
{
    internal sealed class ImageGalleryVerification
    {
        internal bool Busy;
        internal string Message, VerifiedFingerprint;
        internal ImageGalleryPerformance Report;
        internal static bool CaptureRequested;
        internal static ImageGalleryPerformance Captured;
        internal async Task Run(GameObject avatar)
        {
            Busy = true; Report = null; Message = null; Captured = null;
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    throw new InvalidOperationException("Switch Unity to Android before verification.");
                var descriptor = ImageGalleryPlacement.Resolve(avatar);
                if (descriptor == null || EditorUtility.IsPersistent(descriptor)) throw new InvalidOperationException("Select a scene avatar before verification.");
                if (!VRCSdkControlPanel.TryGetBuilder<IVRCSdkAvatarBuilderApi>(out var builder))
                    throw new InvalidOperationException("Open the VRChat SDK Builder panel before verification.");
                string before = Fingerprint(descriptor.gameObject);
                CaptureRequested = true;
                string bundle = await builder.Build(descriptor.gameObject);
                CaptureRequested = false;
                if (string.IsNullOrEmpty(bundle) || !File.Exists(bundle)) throw new IOException("The SDK did not return an avatar bundle.");
                bool compressedExceeded = ValidationEditorHelpers.CheckIfAssetBundleFileTooLarge(ContentType.Avatar, bundle, out int compressed, true);
                bool uncompressedExceeded = ValidationEditorHelpers.CheckIfUncompressedAssetBundleFileTooLarge(ContentType.Avatar, out int uncompressed, true);
                if (Captured == null || uncompressed <= 0) throw new InvalidOperationException("The SDK did not provide complete build measurements. Verification is unavailable.");
                string after = Fingerprint(descriptor.gameObject);
                if (before != after) throw new InvalidOperationException("The avatar changed during verification. Run verification again.");
                var downloadLimit = ValidationHelpers.GetAssetBundleSizeLimit(ContentType.Avatar, true);
                var expandedLimit = ValidationHelpers.GetAssetBundleSizeLimit(ContentType.Avatar, true, false);
                Message = ImageGalleryLocalization.F("Download: {0} / {1} · Uncompressed: {2} / {3}",
                    ImageGalleryAtlasEstimate.Bytes(compressed), ImageGalleryAtlasEstimate.Bytes(downloadLimit),
                    ImageGalleryAtlasEstimate.Bytes(uncompressed), ImageGalleryAtlasEstimate.Bytes(expandedLimit));
                if (compressedExceeded || uncompressedExceeded) Message += "\n" + ImageGalleryLocalization.T("Android upload size limits exceeded.");
                else Message += "\n" + ImageGalleryLocalization.T("Android upload size limits passed.");
                Report = Captured; VerifiedFingerprint = after;
            }
            catch (Exception e) { Message = ImageGalleryLocalization.T(e.Message); Debug.LogException(e); }
            finally { CaptureRequested = false; Captured = null; Busy = false; }
        }
        internal void Invalidate() { Report = null; VerifiedFingerprint = null; Message = null; }
        internal static string Fingerprint(GameObject avatar)
        {
            if (avatar == null) return "";
            // Also fingerprints standalone generated galleries for estimate invalidation.
            GameObject root;
            try { root = ImageGalleryPlacement.Resolve(avatar)?.gameObject ?? avatar; }
            catch (InvalidOperationException) { root = avatar; }
            var text = new StringBuilder();
            foreach (var transform in root.GetComponentsInChildren<Transform>(true)) text.Append(EditorJsonUtility.ToJson(transform.gameObject));
            foreach (var component in root.GetComponentsInChildren<Component>(true))
                if (component != null) text.Append(EditorJsonUtility.ToJson(component));
            foreach (var path in EditorUtility.CollectDependencies(new UnityEngine.Object[] { root })
                .Select(AssetDatabase.GetAssetPath).Where(p => !string.IsNullOrEmpty(p)).Distinct().OrderBy(p => p))
                text.Append(path).Append(AssetDatabase.GetAssetDependencyHash(path));
            return Hash128.Compute(text.ToString()).ToString();
        }
    }
    public sealed class ImageGalleryVerificationCapture : IVRCSDKPreprocessAvatarCallback
    {
        public int callbackOrder => int.MaxValue;
        public bool OnPreprocessAvatar(GameObject avatarGameObject)
        {
            if (ImageGalleryVerification.CaptureRequested)
                ImageGalleryVerification.Captured = ImageGalleryPerformance.FromStats(
                    ImageGalleryPerformance.Calculate(avatarGameObject, true), true, false, "Verified build");
            return true;
        }
    }
}
#endif
