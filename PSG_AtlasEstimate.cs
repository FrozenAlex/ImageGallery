#if UNITY_EDITOR
using System;
using System.Globalization;

namespace PhotoSystemTools
{
    internal readonly struct PSGAtlasEstimate
    {
        internal readonly long AtlasCount, UnusedSlots, MemoryPerAtlas, MemoryTotal;
        internal readonly long DownloadMin, DownloadMax;

        internal PSGAtlasEstimate(int imageCount, int atlasSize, int capacity,
            PSGAtlasBuilder.Compression compression,
            int crunchQuality, PSGAtlasBuilder.Background background = PSGAtlasBuilder.Background.Transparent)
        {
            if (imageCount < 0) throw new ArgumentOutOfRangeException(nameof(imageCount));
            int grid = PSGAtlasLayout.GridSize(capacity);
            if (atlasSize < grid || (atlasSize & (atlasSize - 1)) != 0)
                throw new ArgumentOutOfRangeException(nameof(atlasSize));
            AtlasCount = (imageCount + (long)capacity - 1) / capacity;
            UnusedSlots = AtlasCount * capacity - imageCount;
            long pixels = (long)atlasSize * atlasSize;
            bool rgba = background == PSGAtlasBuilder.Background.Transparent;
            // PC defaults: opaque backgrounds import as RGB; transparent PNG budgets RGBA.
            // An entirely opaque PNG may use less memory after Unity detects its alpha.
            // Crunch changes stored size, not the underlying DXT texture's VRAM.
            long blocks = ((atlasSize + 3L) / 4) * ((atlasSize + 3L) / 4);
            MemoryPerAtlas = compression == PSGAtlasBuilder.Compression.Uncompressed
                ? pixels * (rgba ? 4 : 3) : blocks * (rgba ? 16 : 8);
            MemoryTotal = AtlasCount * MemoryPerAtlas;

            // Planning heuristics for the atlas contribution to a compressed avatar bundle.
            // Empty slots compress well but still consume full GPU memory. Photo detail,
            // letterboxing and build compression cannot be predicted without building.
            double occupied = AtlasCount == 0 ? 0 : imageCount / (double)(AtlasCount * capacity);
            double contentBytes = MemoryTotal * occupied;
            long overhead = AtlasCount * 4096L;
            double minRatio, maxRatio;
            if (compression == PSGAtlasBuilder.Compression.Crunch)
            {
                double quality = Math.Max(0, Math.Min(100, crunchQuality)) / 100.0;
                minRatio = .10 + .20 * quality;
                maxRatio = .50 + .45 * quality;
            }
            else if (compression == PSGAtlasBuilder.Compression.Compressed)
            {
                minRatio = .30;
                maxRatio = 1.0;
            }
            else
            {
                minRatio = .10;
                maxRatio = .80;
            }
            DownloadMin = (long)Math.Ceiling(contentBytes * minRatio) + overhead;
            DownloadMax = (long)Math.Ceiling(contentBytes * maxRatio) + overhead;
        }

        internal static string Bytes(long bytes)
        {
            if (bytes < 1024) return bytes.ToString(CultureInfo.CurrentCulture) + " B";
            double value = bytes;
            string[] units = { "B", "KiB", "MiB", "GiB", "TiB" };
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
            return value.ToString("0.#", CultureInfo.CurrentCulture) + " " + units[unit];
        }
    }
}
#endif