// PSG_Data.cs
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace PhotoSystemTools
{
    [Serializable]
    public class SlotInfo { public int index; public string source; }

    [Serializable]
    public class AtlasInfo { public string file; public List<SlotInfo> slots; }

    [Serializable]
    public class ManifestData
    {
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
    internal static class PSGAtlasLayout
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
            manifest == null || manifest.slots_per_atlas == 0 ? 4 : manifest.slots_per_atlas;

        internal static RectInt Cell(int atlasSize, int slot, int capacity = 4)
        {
            int grid = GridSize(capacity);
            if (slot < 0 || slot >= capacity) throw new ArgumentOutOfRangeException(nameof(slot));
            int size = atlasSize / grid;
            if (size < 1) throw new ArgumentOutOfRangeException(nameof(atlasSize));
            // Leave any indivisible remainder at the right/bottom edges.
            return new RectInt((slot % grid) * size, atlasSize - (slot / grid + 1) * size, size, size);
        }

        internal static Rect Uv(int slot, ManifestData manifest = null)
        {
            int size = manifest != null && manifest.atlas_size > 0 ? manifest.atlas_size : 4096;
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
