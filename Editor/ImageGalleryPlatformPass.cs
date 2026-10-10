#if UNITY_EDITOR
using System;
using nadena.dev.ndmf;
using nadena.dev.modular_avatar.core;
using UnityEditor;
using UnityEngine;

[assembly: ExportsPlugin(typeof(ImageGalleryTools.ImageGalleryPlatformPlugin))]
namespace ImageGalleryTools
{
    public sealed class ImageGalleryPlatformPlugin : Plugin<ImageGalleryPlatformPlugin>
    {
        public override string QualifiedName => "jwwwun.image-gallery";
        public override string DisplayName => "ImageGallery";
        protected override void Configure()
        {
            InPhase(BuildPhase.Resolving).BeforePlugin("nadena.dev.modular-avatar")
                .Run("Select gallery materials for build platform", context =>
                    Apply(context.AvatarRootObject, EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android));
        }
        // Lenient mode is for estimates: a gallery built for the other platform keeps its current materials.
        internal static int Apply(GameObject avatar, bool android, bool lenient = false)
        {
            int skipped = 0;
            foreach (var config in avatar.GetComponentsInChildren<ImageGalleryPlatformSettings>(true))
            {
                // Relative animator bindings must resolve to one gallery, including manually
                // duplicated prefab instances with identical sibling names.
                ImageGalleryPlacement.EnsureUniqueSiblingName(config.transform);
                var controller = android ? config.AndroidController : config.PCController;
                if (controller == null && lenient) { skipped++; UnityEngine.Object.DestroyImmediate(config); continue; }
                if (controller == null)
                    throw new InvalidOperationException("This gallery was not generated for this platform. Rebuild it with the Quest box set to match.");
                var merge = config.GetComponent<ModularAvatarMergeAnimator>();
                if (merge == null) throw new InvalidOperationException("The gallery is missing its MA Merge Animator.");
                merge.animator = controller;
                foreach (var binding in config.Renderers)
                    if (binding.Renderer != null) binding.Renderer.sharedMaterials = android ? binding.Android : binding.PC;
                UnityEngine.Object.DestroyImmediate(config);
            }
            return skipped;
        }
    }
}
#endif
