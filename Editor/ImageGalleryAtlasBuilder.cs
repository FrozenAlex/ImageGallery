/*
 * ImageGallery — Pack images and publish complete atlas sets atomically.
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
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace ImageGalleryTools
{
    internal static class ImageGalleryAtlasBuilder
    {
        internal enum Background { Transparent, Black, White }
        internal enum SortBy { Name, DateModified }
        internal enum ImageFormat { PNG, JPEG }
        internal enum Compression { Uncompressed, Compressed }

        internal static string[] FindImages(string folder, SortBy sort, bool descending, bool includeSubfolders = false)
        {
            var files = EnumerateImageFiles(folder, includeSubfolders).Where(path =>
                new[] { ".png", ".jpg", ".jpeg" }.Contains(Path.GetExtension(path).ToLowerInvariant()));
            IOrderedEnumerable<string> ordered;
            if (sort == SortBy.DateModified)
                ordered = descending ? files.OrderByDescending(File.GetLastWriteTimeUtc) : files.OrderBy(File.GetLastWriteTimeUtc);
            else
                ordered = descending ? files.OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase) : files.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
            return ordered.ThenBy(path => path, StringComparer.Ordinal).ToArray();
        }

        private static IEnumerable<string> EnumerateImageFiles(string folder, bool includeSubfolders)
        {
            var pending = new Stack<string>();
            pending.Push(folder);
            while (pending.Count > 0)
            {
                string current = pending.Pop();
                foreach (var file in Directory.EnumerateFiles(current)) yield return file;
                if (!includeSubfolders) continue;
                foreach (var child in Directory.EnumerateDirectories(current))
                {
                    // Avoid links/junction cycles and repacking generated atlas sets.
                    if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0 ||
                        File.Exists(Path.Combine(child, "manifest.json"))) continue;
                    pending.Push(child);
                }
            }
        }
        // Unity image decoding stays on the editor thread. GPU resizing is preferred;
        // CPU fallback resampling and PNG encoding run on a worker.
        internal static async Task<ManifestData> BuildAsync(string inputFolder, string outputFolder,
            Background background, SortBy sort, bool descending, CancellationToken cancellation,
            Action<int, int, ImageGalleryText> progress = null, int atlasSize = 4096, bool removeWhiteBorder = false, bool useGpu = true,
            ImageFormat imageFormat = ImageFormat.PNG, int imageQuality = 85,
            Compression compression = Compression.Compressed, int compressionQuality = 50, int imagesPerAtlas = 4, bool includeSubfolders = false, string ownerDisplayName = "")
        {
            inputFolder = Path.GetFullPath(inputFolder);
            outputFolder = Path.GetFullPath(outputFolder);
            if (atlasSize < 4 || (atlasSize & (atlasSize - 1)) != 0)
                throw new ArgumentException("Atlas size must be a power of two of at least 4.");
            if (Directory.Exists(outputFolder) || File.Exists(outputFolder))
                throw new IOException("Choose a new output folder so existing atlases are preserved.");
            if (imageFormat == ImageFormat.JPEG && background == Background.Transparent)
                throw new ArgumentException("JPEG needs a black or white background. Use PNG for transparency.");
            imageQuality = Math.Max(1, Math.Min(100, imageQuality));
            compressionQuality = Math.Max(0, Math.Min(100, compressionQuality));
            var sources = FindImages(inputFolder, sort, descending, includeSubfolders);
            if (sources.Length > 255) throw new InvalidDataException("A gallery supports up to 255 images. Split these images into smaller atlas sets.");
            if (sources.Length == 0) throw new InvalidDataException("No PNG or JPEG images found in the input folder.");
            int cellSize = atlasSize / ImageGalleryAtlasLayout.GridSize(imagesPerAtlas);
            if (cellSize < 4) throw new ArgumentException("Atlas cells must be at least 4 pixels wide.");
            var manifest = new ManifestData
            {
                schema_version = ManifestData.CurrentVersion, owner_display_name = ownerDisplayName ?? "",
                created_utc = DateTime.UtcNow.ToString("O"),
                atlas_size = atlasSize, cell_size = cellSize, slots_per_atlas = imagesPerAtlas,
                background_mode = background.ToString().ToLowerInvariant(),
                sort_by = sort == SortBy.Name ? "name" : "date", sort_order = descending ? "desc" : "asc",
                image_format = imageFormat.ToString().ToLowerInvariant(), image_quality = imageQuality,
                texture_compression = compression.ToString().ToLowerInvariant(), compression_quality = compressionQuality,
                remove_white_border = removeWhiteBorder, atlases = new List<AtlasInfo>()
            };
            string stagingRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/ImageGalleryAtlasBuild"));
            string staging = Path.Combine(stagingRoot, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(staging, "atlases"));
            try
            {
                for (int group = 0; group * imagesPerAtlas < sources.Length; group++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    Color32 fill = background == Background.White ? new Color32(255,255,255,255) :
                        background == Background.Black ? new Color32(0,0,0,255) : new Color32(0,0,0,0);
                    using var gpu = useGpu ? ImageGalleryAtlasGpu.TryCreate(atlasSize, fill) : null;
                    var atlas = gpu == null ? new Color32[atlasSize * atlasSize] : null;
                    if (atlas != null && background != Background.Transparent)
                        for (int i = 0; i < atlas.Length; i++) atlas[i] = fill;
                    var info = new AtlasInfo { file = $"atlases/atlas_{group:000}." + (imageFormat == ImageFormat.JPEG ? "jpg" : "png"), slots = new List<SlotInfo>() };
                    for (int slot = 0; slot < imagesPerAtlas; slot++)
                    {
                        int index = group * imagesPerAtlas + slot;
                        info.slots.Add(new SlotInfo { index = slot, source = index < sources.Length ? Path.GetRelativePath(inputFolder, sources[index]).Replace(Path.DirectorySeparatorChar, '/') : null });
                        if (index >= sources.Length) continue;
                        cancellation.ThrowIfCancellationRequested();
                        progress?.Invoke(index, sources.Length, ImageGalleryLocalization.F("Packing {0}", Path.GetFileName(sources[index])));
                        var bytes = await Task.Run(() => File.ReadAllBytes(sources[index]), cancellation);
                        cancellation.ThrowIfCancellationRequested();
                        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                        try
                        {
                            if (!ImageConversion.LoadImage(texture, bytes))
                                throw new InvalidDataException(ImageGalleryLocalization.F("Could not decode image: {0}", Path.GetFileName(sources[index])).ToString());
                            int width = texture.width, height = texture.height;
                            // Only border detection and the CPU fallback need a CPU pixel copy.
                            var pixels = removeWhiteBorder || gpu == null ? texture.GetPixels32() : null;
                            RectInt? crop = null;
                            if (removeWhiteBorder)
                            {
                                crop = await Task.Run(() => ImageGalleryWhiteBorder.TryFindWhiteBorder(pixels, width, height, out var bounds)
                                    ? (RectInt?)bounds : null, cancellation);
                                if (crop.HasValue) manifest.cropped_images++;
                            }
                            cancellation.ThrowIfCancellationRequested();
                            if (gpu != null) await gpu.PackAsync(texture, slot, crop, imagesPerAtlas, cancellation);
                            else
                            {
                                int currentSlot = slot;
                                await Task.Run(() => FitIntoCell(pixels, width, height, atlas, atlasSize,
                                    currentSlot, fill, cancellation, crop, imagesPerAtlas), cancellation);
                            }
                        }
                        finally { UnityEngine.Object.DestroyImmediate(texture); }
                        progress?.Invoke(index + 1, sources.Length, ImageGalleryLocalization.F("Packed {0} / {1}", index + 1, sources.Length));
                    }
                    cancellation.ThrowIfCancellationRequested();
                    if (gpu != null) atlas = await gpu.ReadPixelsAsync(cancellation);
                    progress?.Invoke(Math.Min((group + 1) * imagesPerAtlas, sources.Length), sources.Length,
                        ImageGalleryLocalization.F("Saving atlas {0}...", group + 1));
                    await Task.Run(() =>
                    {
                        cancellation.ThrowIfCancellationRequested();
                        var encoded = imageFormat == ImageFormat.JPEG
                            ? ImageConversion.EncodeArrayToJPG(atlas, GraphicsFormat.R8G8B8A8_UNorm,
                                (uint)atlasSize, (uint)atlasSize, 0, imageQuality)
                            : ImageConversion.EncodeArrayToPNG(atlas, GraphicsFormat.R8G8B8A8_UNorm,
                                (uint)atlasSize, (uint)atlasSize);
                        cancellation.ThrowIfCancellationRequested();
                        File.WriteAllBytes(Path.Combine(staging, info.file), encoded);
                    }, cancellation);
                    manifest.atlases.Add(info);
                    await Task.Yield();
                }
                File.WriteAllText(Path.Combine(staging, "manifest.json"), JsonUtility.ToJson(manifest, true));
                cancellation.ThrowIfCancellationRequested();
                Directory.CreateDirectory(Path.GetDirectoryName(outputFolder));
                // Windows file scanners can briefly hold a just-written PNG open.
                // Retry the atomic publish only while the destination is still absent.
                for (int attempt = 0; ; attempt++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    try { Directory.Move(staging, outputFolder); break; }
                    catch (IOException) when (attempt < 3 && Directory.Exists(staging) &&
                        !Directory.Exists(outputFolder) && !File.Exists(outputFolder))
                    {
                        await Task.Delay(100 * (attempt + 1), cancellation);
                    }
                }
                return manifest;
            }
            finally
            {
                // Only remove this invocation's private staging directory.
                if (Path.GetFullPath(staging).StartsWith(stagingRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    && Directory.Exists(staging)) Directory.Delete(staging, true);
            }
        }

        internal static void FitIntoCell(Color32[] source, int width, int height, Color32[] atlas,
            int atlasSize, int slot, Color32 background, CancellationToken cancellation, RectInt? crop = null, int imagesPerAtlas = 4)
        {
            var bounds = ImageGalleryAtlasLayout.Cell(atlasSize, slot, imagesPerAtlas);
            int cell = bounds.width;
            var region = crop ?? new RectInt(0, 0, width, height);
            double scale = Math.Min(cell / (double)region.width, cell / (double)region.height);
            int targetWidth = Math.Max(1, (int)Math.Round(region.width * scale));
            int targetHeight = Math.Max(1, (int)Math.Round(region.height * scale));
            int ox = bounds.x + (cell - targetWidth) / 2;
            int oy = bounds.y + (cell - targetHeight) / 2;
            for (int y = 0; y < targetHeight; y++)
            {
                cancellation.ThrowIfCancellationRequested();
                double sy = region.y + Math.Max(0, Math.Min(region.height - 1, (y + .5) / scale - .5));
                int y0 = (int)sy, y1 = Math.Min(region.yMax - 1, y0 + 1);
                float fy = (float)(sy - y0);
                for (int x = 0; x < targetWidth; x++)
                {
                    double sx = region.x + Math.Max(0, Math.Min(region.width - 1, (x + .5) / scale - .5));
                    int x0 = (int)sx, x1 = Math.Min(region.xMax - 1, x0 + 1);
                    float fx = (float)(sx - x0);
                    // Interpolate premultiplied colors to avoid dark halos at alpha edges.
                    Color a = Premultiply(source[y0 * width + x0]), b = Premultiply(source[y0 * width + x1]);
                    Color c = Premultiply(source[y1 * width + x0]), d = Premultiply(source[y1 * width + x1]);
                    Color sample = (a * (1f - fx) + b * fx) * (1f - fy) + (c * (1f - fx) + d * fx) * fy;
                    Color bg = Premultiply(background);
                    Color composite = sample + bg * (1f - sample.a);
                    if (composite.a > 0)
                    {
                        composite.r /= composite.a; composite.g /= composite.a; composite.b /= composite.a;
                    }
                    atlas[(oy + y) * atlasSize + ox + x] = composite;
                }
            }
        }

        private static Color Premultiply(Color32 value)
        {
            Color color = value;
            color.r *= color.a; color.g *= color.a; color.b *= color.a;
            return color;
        }
    }
}
#endif