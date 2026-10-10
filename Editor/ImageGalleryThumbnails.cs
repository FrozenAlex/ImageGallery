/*
 * ImageGallery — Create small preview textures from image files.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System.IO;
using UnityEngine;

namespace ImageGalleryTools
{
    internal static class ImageGalleryThumbnails
    {
        // Decodes on the main thread, then keeps only a downscaled copy so large photos don't stay in memory.
        internal static Texture2D Create(byte[] bytes, int size)
        {
            var fullSize = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Texture2D preview = null;
            RenderTexture target = null;
            var previous = RenderTexture.active;
            try
            {
                if (!ImageConversion.LoadImage(fullSize, bytes)) throw new InvalidDataException("Invalid preview image.");
                float scale = Mathf.Min(1, size / (float)Mathf.Max(fullSize.width, fullSize.height));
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
                if (preview != null) Object.DestroyImmediate(preview);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                if (target != null) RenderTexture.ReleaseTemporary(target);
                Object.DestroyImmediate(fullSize);
            }
        }
    }
}
#endif
