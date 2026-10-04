using System;
using UnityEngine;

namespace ImageGalleryTools
{
    public enum ImageGalleryTarget { PC, Quest, Both }
    public enum ImageGalleryShader { Automatic, Unlit, LilToon, PoiyomiToon, CopyMaterial, MobileToonLit }
    public enum ImageGalleryLabelMode { Numbers, Filenames }

    // Authoring data only. The NDMF pass consumes and removes this before upload.
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    public sealed class ImageGalleryPlatformSettings : MonoBehaviour, VRC.SDKBase.IEditorOnly
    {
        public ImageGalleryTarget Target;
        public RuntimeAnimatorController PCController;
        public RuntimeAnimatorController AndroidController;
        public RendererMaterials[] Renderers = Array.Empty<RendererMaterials>();
        [Serializable]
        public sealed class RendererMaterials
        {
            public Renderer Renderer;
            public Material[] PC;
            public Material[] Android;
        }
    }
}
