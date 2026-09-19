/*
 * ImageGallery — Versioned atlas metadata and square-grid layout.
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
using UnityEngine;

namespace ImageGalleryTools
{
    [Serializable]
    public class SlotInfo { public int index; public string source; }

    [Serializable]
    public class AtlasInfo { public string file; public List<SlotInfo> slots; }

    [Serializable]
    public class ManifestData
    {
        public const int CurrentVersion = 1;
        public int schema_version;
        public string owner_display_name;
        public string created_utc;
        public int ImageCount => atlases?.Sum(a => a.slots?.Count(s => s != null && !string.IsNullOrEmpty(s.source)) ?? 0) ?? 0;

        public static ManifestData Read(string folder)
        {
            var data = JsonUtility.FromJson<ManifestData>(File.ReadAllText(Path.Combine(folder, "manifest.json")));
            if (data == null || data.schema_version != CurrentVersion)
                throw new InvalidDataException("Unsupported atlas format. Rebuild the atlases in Step 1.");
            if (data.atlases == null || data.atlases.Count == 0) throw new InvalidDataException("Manifest contains no atlases.");
            ImageGalleryAtlasLayout.GridSize(data.slots_per_atlas);
            if (data.atlas_size < 4 || (data.atlas_size & (data.atlas_size - 1)) != 0 ||
                data.cell_size != data.atlas_size / ImageGalleryAtlasLayout.GridSize(data.slots_per_atlas))
                throw new InvalidDataException("Invalid atlas dimensions. Rebuild the atlases in Step 1.");
            if (data.texture_compression != "compressed" && data.texture_compression != "uncompressed")
                throw new InvalidDataException("Unsupported atlas format. Rebuild the atlases in Step 1.");
            string prefix = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            foreach (var atlas in data.atlases)
            {
                if (atlas == null || string.IsNullOrWhiteSpace(atlas.file) || atlas.slots == null ||
                    Path.IsPathRooted(atlas.file) || !Path.GetFullPath(Path.Combine(folder, atlas.file)).StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ||
                    atlas.slots.Any(s => s == null || s.index < 0 || s.index >= data.slots_per_atlas) ||
                    atlas.slots.Select(s => s.index).Distinct().Count() != atlas.slots.Count)
                    throw new InvalidDataException("Invalid atlas slots. Rebuild the atlases in Step 1.");
            }
            return data;
        }

        public int atlas_size;
        public int cell_size;
        public int slots_per_atlas;
        public string background_mode;
        public string sort_by;
        public string sort_order;
        public string image_format;
        public int image_quality;
        public string texture_compression;
        public int compression_quality;
        public bool remove_white_border;
        public int cropped_images;
        public List<AtlasInfo> atlases;
    }

    // Square cells preserve the viewer's aspect ratio for every atlas capacity.
    internal static class ImageGalleryAtlasLayout
    {
        internal static readonly int[] Capacities = { 1, 4, 9, 16, 36, 64 };
        internal static readonly string[] Labels = { "1 (1 × 1)", "4 (2 × 2)", "9 (3 × 3)", "16 (4 × 4)", "36 (6 × 6)", "64 (8 × 8)" };

        internal static int GridSize(int capacity)
        {
            if (Array.IndexOf(Capacities, capacity) < 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "Unsupported images-per-atlas count.");
            return (int)Math.Sqrt(capacity);
        }

        internal static int Capacity(ManifestData manifest) =>
            manifest.slots_per_atlas;

        internal static RectInt Cell(int atlasSize, int slot, int capacity = 4)
        {
            int grid = GridSize(capacity);
            if (slot < 0 || slot >= capacity) throw new ArgumentOutOfRangeException(nameof(slot));
            int size = atlasSize / grid;
            if (size < 1) throw new ArgumentOutOfRangeException(nameof(atlasSize));
            // Leave any indivisible remainder at the right/bottom edges.
            return new RectInt((slot % grid) * size, atlasSize - (slot / grid + 1) * size, size, size);
        }

        internal static Rect Uv(int slot, ManifestData manifest)
        {
            int size = manifest.atlas_size;
            var cell = Cell(size, slot, Capacity(manifest));
            return new Rect(cell.x / (float)size, cell.y / (float)size,
                cell.width / (float)size, cell.height / (float)size);
        }
    }

    public class PhotoEntry
    {
        public int photoIndex;
        public int atlasIndex;
        public int slotIndex;
        public string sourceName;
        public Texture2D atlasTexture;
        public Vector2 uvOffset;
        public Vector2 uvScale;
    }
}
#endif
