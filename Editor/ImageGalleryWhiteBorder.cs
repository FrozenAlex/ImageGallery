/*
 * ImageGallery — Detect and remove print borders while preserving originals.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;



using UnityEngine;

namespace ImageGalleryTools
{
    internal static class ImageGalleryWhiteBorder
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

    }
}
#endif
