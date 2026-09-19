/*
 * ImageGallery — Estimate atlas texture memory using VRChat SDK ratings.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Globalization;
using UnityEngine;
using VRC.SDKBase.Validation.Performance;
using VRC.SDKBase.Validation.Performance.Stats;
namespace ImageGalleryTools
{
    internal readonly struct ImageGalleryAtlasEstimate
    {
        internal readonly long AtlasCount, UnusedSlots, MemoryTotal;
        internal ImageGalleryAtlasEstimate(int imageCount, int atlasSize, int capacity,
            ImageGalleryAtlasBuilder.Compression compression, ImageGalleryAtlasBuilder.Background background)
        {
            if (imageCount < 0) throw new ArgumentOutOfRangeException(nameof(imageCount));
            int grid = ImageGalleryAtlasLayout.GridSize(capacity);
            if (atlasSize < grid || (atlasSize & (atlasSize - 1)) != 0) throw new ArgumentOutOfRangeException(nameof(atlasSize));
            AtlasCount = (imageCount + (long)capacity - 1) / capacity;
            UnusedSlots = AtlasCount * capacity - imageCount;
            bool alpha = background == ImageGalleryAtlasBuilder.Background.Transparent;
            long bytes = compression == ImageGalleryAtlasBuilder.Compression.Uncompressed
                ? (long)atlasSize * atlasSize * (alpha ? 4 : 3)
                : ((atlasSize + 3L) / 4) * ((atlasSize + 3L) / 4) * (alpha ? 16 : 8);
            MemoryTotal = AtlasCount * bytes;
        }
        internal PerformanceRating Rating()
        {
            var stats = new AvatarPerformanceStats(false) { textureMegabytes = MemoryTotal / (1024f * 1024f) };
            stats.CalculateAllPerformanceRatings(false);
            return stats.GetPerformanceRatingForCategory(AvatarPerformanceCategory.TextureMegabytes);
        }
        internal static Texture2D RatingIcon(PerformanceRating rating)
        {
            string name = rating == PerformanceRating.Excellent ? "Great" :
                rating == PerformanceRating.Good ? "Good" : rating == PerformanceRating.Medium ? "Medium" :
                rating == PerformanceRating.Poor ? "Poor" : "Horrible";
            return Resources.Load<Texture2D>("PerformanceIcons/Perf_" + name + "_32");
        }
        internal static string Bytes(long bytes)
        {
            double value = bytes;
            string[] units = { "B", "KiB", "MiB", "GiB", "TiB" };
            int unit = 0;
            while (value >= 1024 && unit < units.Length - 1) { value /= 1024; unit++; }
            return value.ToString("0.#", CultureInfo.CurrentCulture) + " " + units[unit];
        }
    }
}
#endif
