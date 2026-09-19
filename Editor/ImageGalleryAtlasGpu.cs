/*
 * ImageGallery — Resize and pack images on the GPU.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Threading;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace ImageGalleryTools
{
    internal sealed class ImageGalleryAtlasGpu : IDisposable
    {
        private readonly ComputeShader shader;
        private readonly RenderTexture atlas;
        private readonly int kernel;
        private readonly Color32 background;

        internal static ImageGalleryAtlasGpu TryCreate(int size, Color32 background)
        {
            if (!SystemInfo.supportsComputeShaders || size > SystemInfo.maxTextureSize ||
                !SystemInfo.IsFormatSupported(GraphicsFormat.R8G8B8A8_UNorm, FormatUsage.LoadStore)) return null;
            var shader = ImageGalleryAssets.Load<ComputeShader>("dd781332d8f5782488836fb8ef215e42", "ImageGalleryAtlasResize.compute");
            if (shader == null || !shader.HasKernel("ResizeIntoAtlas")) return null;
            return new ImageGalleryAtlasGpu(shader, size, background);
        }

        private ImageGalleryAtlasGpu(ComputeShader sourceShader, int size, Color32 background)
        {
            this.background = background;
            shader = UnityEngine.Object.Instantiate(sourceShader);
            shader.hideFlags = HideFlags.HideAndDontSave;
            kernel = shader.FindKernel("ResizeIntoAtlas");
            // Keep encoded image channel values unchanged in both Linear and Gamma projects.
            atlas = new RenderTexture(new RenderTextureDescriptor(size, size)
            {
                graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm, depthBufferBits = 0,
                msaaSamples = 1, enableRandomWrite = true, useMipMap = false
            }) { hideFlags = HideFlags.HideAndDontSave };
            if (!atlas.Create())
            {
                Dispose();
                throw new InvalidOperationException("Could not allocate the GPU atlas texture.");
            }
            var previous = RenderTexture.active;
            bool previousSrgb = GL.sRGBWrite;
            try
            {
                RenderTexture.active = atlas;
                GL.sRGBWrite = false;
                GL.Clear(false, true, background);
            }
            finally { RenderTexture.active = previous; GL.sRGBWrite = previousSrgb; }
        }

        internal void Pack(Texture2D source, int slot, RectInt? crop = null, int imagesPerAtlas = 4)
        {
            var region = crop ?? new RectInt(0, 0, source.width, source.height);
            var bounds = ImageGalleryAtlasLayout.Cell(atlas.width, slot, imagesPerAtlas);
            int cell = bounds.width;
            double scale = Math.Min(cell / (double)region.width, cell / (double)region.height);
            int width = Math.Max(1, (int)Math.Round(region.width * scale));
            int height = Math.Max(1, (int)Math.Round(region.height * scale));
            int x = bounds.x + (cell - width) / 2;
            int y = bounds.y + (cell - height) / 2;
            shader.SetTexture(kernel, "_Source", source);
            shader.SetTexture(kernel, "_Atlas", atlas);
            shader.SetInts("_RegionOrigin", region.x, region.y);
            shader.SetInts("_RegionSize", region.width, region.height);
            shader.SetInts("_TargetOrigin", x, y);
            shader.SetInts("_TargetSize", width, height);
            shader.SetFloat("_Scale", (float)scale);
            shader.SetVector("_Background", (Color)background);
            shader.Dispatch(kernel, (width + 7) / 8, (height + 7) / 8, 1);
        }

        internal async Task PackAsync(Texture2D source, int slot, RectInt? crop,
            int imagesPerAtlas, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            Pack(source, slot, crop, imagesPerAtlas);
            // Dispatch queues GPU work. Keep the source alive until that work finishes;
            // otherwise Unity can reuse its texture storage for a later photo.
            // A one-pixel readback fences the dispatch without copying the whole atlas.
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                AsyncGPUReadback.Request(atlas, 0, 0, 1, 0, 1, 0, 1, TextureFormat.RGBA32,
                    request => completion.TrySetResult(!request.hasError));
                if (await completion.Task)
                {
                    cancellation.ThrowIfCancellationRequested();
                    return;
                }
            }
            var previous = RenderTexture.active;
            var pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
            try
            {
                RenderTexture.active = atlas;
                pixel.ReadPixels(new Rect(0, 0, 1, 1), 0, 0, false);
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(pixel); }
            cancellation.ThrowIfCancellationRequested();
        }
        internal async Task<Color32[]> ReadPixelsAsync(CancellationToken cancellation)
        {
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                var completion = new TaskCompletionSource<Color32[]>(TaskCreationOptions.RunContinuationsAsynchronously);
                AsyncGPUReadback.Request(atlas, 0, TextureFormat.RGBA32, request =>
                {
                    try { completion.TrySetResult(request.hasError ? null : request.GetData<Color32>().ToArray()); }
                    catch (Exception e) { completion.TrySetException(e); }
                });
                // Finish the request before releasing its texture, even when cancelled.
                var pixels = await completion.Task;
                cancellation.ThrowIfCancellationRequested();
                if (pixels != null) return pixels;
            }
            cancellation.ThrowIfCancellationRequested();
            var previous = RenderTexture.active;
            var readable = new Texture2D(atlas.width, atlas.height, TextureFormat.RGBA32, false, true);
            try
            {
                RenderTexture.active = atlas;
                readable.ReadPixels(new Rect(0, 0, atlas.width, atlas.height), 0, 0, false);
                return readable.GetPixels32();
            }
            finally { RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(readable); }
        }

        public void Dispose()
        {
            if (atlas != null) { atlas.Release(); UnityEngine.Object.DestroyImmediate(atlas); }
            if (shader != null) UnityEngine.Object.DestroyImmediate(shader);
        }
    }
}
#endif