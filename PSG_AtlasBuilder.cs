#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace PhotoSystemTools
{
    internal static class PSGAtlasBuilder
    {
        internal enum Background { Transparent, Black, White }
        internal enum SortBy { Name, DateModified }

        internal static string[] FindImages(string folder, SortBy sort, bool descending)
        {
            var files = Directory.GetFiles(folder).Where(path =>
                new[] { ".png", ".jpg", ".jpeg" }.Contains(Path.GetExtension(path).ToLowerInvariant()));
            IOrderedEnumerable<string> ordered;
            if (sort == SortBy.DateModified)
                ordered = descending ? files.OrderByDescending(File.GetLastWriteTimeUtc) : files.OrderBy(File.GetLastWriteTimeUtc);
            else
                ordered = descending ? files.OrderByDescending(Path.GetFileName, StringComparer.OrdinalIgnoreCase) : files.OrderBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase);
            return ordered.ThenBy(path => path, StringComparer.Ordinal).ToArray();
        }

        // Unity decoding/encoding stays on the editor thread. Pixel resampling runs
        // on a worker, allowing the window and Cancel button to remain responsive.
        internal static async Task<ManifestData> BuildAsync(string inputFolder, string outputFolder,
            Background background, SortBy sort, bool descending, CancellationToken cancellation,
            Action<int, int, PSGText> progress = null, int atlasSize = 4096, bool removeWhiteBorder = false)
        {
            inputFolder = Path.GetFullPath(inputFolder);
            outputFolder = Path.GetFullPath(outputFolder);
            if (atlasSize < 4 || (atlasSize & (atlasSize - 1)) != 0)
                throw new ArgumentException("Atlas size must be a power of two of at least 4.");
            if (Directory.Exists(outputFolder) || File.Exists(outputFolder))
                throw new IOException("Choose a new output folder so existing atlases are preserved.");
            var sources = FindImages(inputFolder, sort, descending);
            if (sources.Length == 0) throw new InvalidDataException("No PNG or JPEG images found in the input folder.");
            int cellSize = atlasSize / 2;
            var manifest = new ManifestData
            {
                atlas_size = atlasSize, cell_size = cellSize, slots_per_atlas = 4,
                background_mode = background.ToString().ToLowerInvariant(),
                sort_by = sort == SortBy.Name ? "name" : "date", sort_order = descending ? "desc" : "asc",
                remove_white_border = removeWhiteBorder, atlases = new List<AtlasInfo>()
            };
            string stagingRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/PSGAtlasBuild"));
            string staging = Path.Combine(stagingRoot, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(staging, "atlases"));
            try
            {
                for (int group = 0; group * 4 < sources.Length; group++)
                {
                    cancellation.ThrowIfCancellationRequested();
                    Color32 fill = background == Background.White ? new Color32(255,255,255,255) :
                        background == Background.Black ? new Color32(0,0,0,255) : new Color32(0,0,0,0);
                    var atlas = new Color32[atlasSize * atlasSize];
                    if (background != Background.Transparent)
                        for (int i = 0; i < atlas.Length; i++) atlas[i] = fill;
                    var info = new AtlasInfo { file = $"atlases/atlas_{group:000}.png", slots = new List<SlotInfo>() };
                    for (int slot = 0; slot < 4; slot++)
                    {
                        int index = group * 4 + slot;
                        info.slots.Add(new SlotInfo { index = slot, source = index < sources.Length ? Path.GetFileName(sources[index]) : null });
                        if (index >= sources.Length) continue;
                        cancellation.ThrowIfCancellationRequested();
                        progress?.Invoke(index, sources.Length, PSGLocalization.F("Packing {0}", Path.GetFileName(sources[index])));
                        Color32[] pixels;
                        int width, height;
                        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                        try
                        {
                            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(sources[index])))
                                throw new InvalidDataException(PSGLocalization.F("Could not decode image: {0}", Path.GetFileName(sources[index])).ToString());
                            width = texture.width; height = texture.height;
                            pixels = texture.GetPixels32();
                        }
                        finally { UnityEngine.Object.DestroyImmediate(texture); }
                        int currentSlot = slot;
                        await Task.Run(() =>
                        {
                            cancellation.ThrowIfCancellationRequested();
                            RectInt? crop = null;
                            if (removeWhiteBorder && PSGWhiteBorder.TryFindWhiteBorder(pixels, width, height, out var bounds))
                            {
                                crop = bounds;
                                manifest.cropped_images++;
                            }
                            FitIntoCell(pixels, width, height, atlas, atlasSize, currentSlot, fill, cancellation, crop);
                        }, cancellation);
                        progress?.Invoke(index + 1, sources.Length, PSGLocalization.F("Packed {0} / {1}", index + 1, sources.Length));
                    }
                    cancellation.ThrowIfCancellationRequested();
                    var packed = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, false);
                    try
                    {
                        packed.SetPixels32(atlas);
                        packed.Apply();
                        File.WriteAllBytes(Path.Combine(staging, info.file), packed.EncodeToPNG());
                    }
                    finally { UnityEngine.Object.DestroyImmediate(packed); }
                    manifest.atlases.Add(info);
                    await Task.Yield();
                }
                File.WriteAllText(Path.Combine(staging, "manifest.json"), JsonUtility.ToJson(manifest, true));
                cancellation.ThrowIfCancellationRequested();
                Directory.CreateDirectory(Path.GetDirectoryName(outputFolder));
                Directory.Move(staging, outputFolder);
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
            int atlasSize, int slot, Color32 background, CancellationToken cancellation, RectInt? crop = null)
        {
            int cell = atlasSize / 2;
            var region = crop ?? new RectInt(0, 0, width, height);
            double scale = Math.Min(cell / (double)region.width, cell / (double)region.height);
            int targetWidth = Math.Max(1, (int)Math.Round(region.width * scale));
            int targetHeight = Math.Max(1, (int)Math.Round(region.height * scale));
            int ox = (slot % 2) * cell + (cell - targetWidth) / 2;
            int oy = (1 - slot / 2) * cell + (cell - targetHeight) / 2;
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