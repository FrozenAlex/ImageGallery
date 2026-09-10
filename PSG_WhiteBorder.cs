#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        // Require opaque, nearly neutral white. Transparent padding is handled separately.
        private static bool IsPrintWhite(Color32 p) => p.a >= 245 &&
            Math.Min(p.r, Math.Min(p.g, p.b)) >= 245 &&
            Math.Max(p.r, Math.Max(p.g, p.b)) - Math.Min(p.r, Math.Min(p.g, p.b)) <= 10;

        internal static bool TryFindWhiteBorder(Color32[] pixels, int width, int height, out RectInt crop)
        {
            crop = new RectInt(0, 0, width, height);
            // Strip only invisible atlas padding to locate the actual print rectangle.
            int left = width, bottom = height, right = 0, top = 0;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    if (pixels[y * width + x].a > 8)
                    {
                        left = Math.Min(left, x); right = Math.Max(right, x + 1);
                        bottom = Math.Min(bottom, y); top = Math.Max(top, y + 1);
                    }
            if (right - left < 16 || top - bottom < 16) return false;
            // VRCX CropPrint uses the standard print canvas rather than inspecting
            // photo colors. Preserve white artwork/letterboxing inside that frame.
            // Source: vrcx-team/VRCX, Dotnet/AppApi/Common/ImageSaving.cs (MIT).
            // See ThirdPartyNotices/VRCX-LICENSE.txt for the retained license.
            if (right - left == 2048 && top - bottom == 1440)
            {
                // VRCX uses a top-left origin; Unity pixel arrays start bottom-left.
                crop = new RectInt(left + 64, top - 69 - 1080, 1920, 1080);
                return true;
            }
            int oldLeft = left, oldRight = right, oldBottom = bottom, oldTop = top;

            float RowWhite(int y, int x0, int x1)
            {
                int white = 0;
                for (int x = x0; x < x1; x++) if (IsPrintWhite(pixels[y * width + x])) white++;
                return white / (float)(x1 - x0);
            }
            float ColumnWhite(int x, int y0, int y1)
            {
                int white = 0;
                for (int y = y0; y < y1; y++) if (IsPrintWhite(pixels[y * width + x])) white++;
                return white / (float)(y1 - y0);
            }

            // A little compression noise is allowed, but never hunt through picture content.
            while (bottom < top && RowWhite(bottom, oldLeft, oldRight) >= .995f) bottom++;
            while (top > bottom && RowWhite(top - 1, oldLeft, oldRight) >= .995f) top--;
            if (top - bottom < 8) return false;
            while (left < right && ColumnWhite(left, bottom, top) >= .995f) left++;
            while (right > left && ColumnWhite(right - 1, bottom, top) >= .995f) right--;
            if (right - left < 8) return false;

            // All four sides must have a frame; reject large blank backgrounds and
            // isolated white edges. Allow a thicker caption margin on a print.
            int originalWidth = oldRight - oldLeft, originalHeight = oldTop - oldBottom;
            int minBorder = Math.Max(2, Math.Min(originalWidth, originalHeight) / 500);
            if (left - oldLeft < minBorder || oldRight - right < minBorder ||
                bottom - oldBottom < minBorder || oldTop - top < minBorder ||
                left - oldLeft > originalWidth * .45f || oldRight - right > originalWidth * .45f ||
                bottom - oldBottom > originalHeight * .45f || oldTop - top > originalHeight * .45f)
                return false;

            // White-background artwork has an irregular content outline. Require a
            // substantial straight image boundary on every side before cropping.
            float lowerEdge = 1f, upperEdge = 1f, leftEdge = 1f, rightEdge = 1f;
            for (int i = 0; i < 3; i++)
            {
                lowerEdge = Math.Min(lowerEdge, RowWhite(bottom + i, left, right));
                upperEdge = Math.Min(upperEdge, RowWhite(top - 1 - i, left, right));
                leftEdge = Math.Min(leftEdge, ColumnWhite(left + i, bottom, top));
                rightEdge = Math.Min(rightEdge, ColumnWhite(right - 1 - i, bottom, top));
            }
            if (lowerEdge > .6f || upperEdge > .6f || leftEdge > .6f || rightEdge > .6f) return false;
            crop = new RectInt(left, bottom, right - left, top - bottom);
            return true;
        }

        private static Color32[] ExtractCell(Color32[] atlas, int atlasWidth, int x, int y, int width, int height)
        {
            var cell = new Color32[width * height];
            for (int row = 0; row < height; row++)
                Array.Copy(atlas, (y + row) * atlasWidth + x, cell, row * width, width);
            return cell;
        }

        private static void RepackCroppedCell(Color32[] atlas, int atlasWidth, int x, int y,
            int cellWidth, int cellHeight, Color32[] source, RectInt crop, Color32 background)
        {
            float scale = Math.Min(cellWidth / (float)crop.width, cellHeight / (float)crop.height);
            int width = Math.Max(1, Mathf.RoundToInt(crop.width * scale));
            int height = Math.Max(1, Mathf.RoundToInt(crop.height * scale));
            int offsetX = (cellWidth - width) / 2, offsetY = (cellHeight - height) / 2;
            for (int row = 0; row < cellHeight; row++)
                for (int col = 0; col < cellWidth; col++)
                    atlas[(y + row) * atlasWidth + x + col] = background;
            for (int row = 0; row < height; row++)
                for (int col = 0; col < width; col++)
                {
                    float sx = Mathf.Clamp((col + .5f) / scale - .5f, 0, crop.width - 1) + crop.x;
                    float sy = Mathf.Clamp((row + .5f) / scale - .5f, 0, crop.height - 1) + crop.y;
                    int x0 = (int)sx, y0 = (int)sy;
                    int x1 = Math.Min(x0 + 1, crop.xMax - 1), y1 = Math.Min(y0 + 1, crop.yMax - 1);
                    var lower = Color32.Lerp(source[y0 * cellWidth + x0], source[y0 * cellWidth + x1], sx - x0);
                    var upper = Color32.Lerp(source[y1 * cellWidth + x0], source[y1 * cellWidth + x1], sx - x0);
                    atlas[(y + offsetY + row) * atlasWidth + x + offsetX + col] = Color32.Lerp(lower, upper, sy - y0);
                }
        }

        private static Color32[] ReadAtlasPixels(Texture2D texture, out int width, out int height)
        {
            // Read the source file, avoiding importer compression/downscaling at frame edges.
            var decoded = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(decoded, File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))))
                    throw new InvalidDataException("Could not decode atlas: " + texture.name);
                width = decoded.width;
                height = decoded.height;
                return decoded.GetPixels32();
            }
            finally { UnityEngine.Object.DestroyImmediate(decoded); }
        }
        internal static List<Texture2D> PrepareBorderlessAtlases(List<Texture2D> atlases,
            ManifestData manifest, string generatedRoot)
        {
            var result = new List<Texture2D>(atlases);
            int croppedCount = 0, imageCount = 0;
            Color32 background = manifest.background_mode == "white" ? new Color32(255, 255, 255, 255) :
                manifest.background_mode == "black" ? new Color32(0, 0, 0, 255) : new Color32(0, 0, 0, 0);
            for (int a = 0; a < atlases.Count; a++)
            {
                var texture = atlases[a];
                var pixels = ReadAtlasPixels(texture, out int atlasWidth, out int atlasHeight);
                int cellWidth = atlasWidth / 2, cellHeight = atlasHeight / 2;
                bool changed = false;
                foreach (var slot in manifest.atlases[a].slots)
                {
                    if (string.IsNullOrEmpty(slot.source)) continue;
                    imageCount++;
                    int x = (slot.index % 2) * cellWidth;
                    int y = (1 - slot.index / 2) * cellHeight;
                    var cell = ExtractCell(pixels, atlasWidth, x, y, cellWidth, cellHeight);
                    if (!TryFindWhiteBorder(cell, cellWidth, cellHeight, out var crop)) continue;
                    RepackCroppedCell(pixels, atlasWidth, x, y, cellWidth, cellHeight, cell, crop, background);
                    changed = true;
                    croppedCount++;
                    Debug.Log($"[PhotoSystem] Removed white frame: {slot.source} (content {crop.width} x {crop.height})");
                }
                if (!changed) continue;
                string folder = generatedRoot + "/Atlases";
                Directory.CreateDirectory(folder);
                string path = folder + $"/atlas_{a:000}_borderless.png";
                var output = new Texture2D(atlasWidth, atlasHeight, TextureFormat.RGBA32, false);
                try
                {
                    output.SetPixels32(pixels);
                    output.Apply();
                    File.WriteAllBytes(path, output.EncodeToPNG());
                }
                finally { UnityEngine.Object.DestroyImmediate(output); }
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.maxTextureSize = Mathf.NextPowerOfTwo(Math.Max(atlasWidth, atlasHeight));
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                ConfigureTextureImport(path);
                result[a] = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            Debug.Log($"[PhotoSystem] White-border removal: {croppedCount}/{imageCount} images cropped. Original atlases preserved.");
            return result;
        }
    }
}
#endif