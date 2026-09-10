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
