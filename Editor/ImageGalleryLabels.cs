#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
namespace ImageGalleryTools
{
    internal static class ImageGalleryLabels
    {
        internal static string[] Create(string[] names, ImageGalleryLabelMode mode)
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var result = new string[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string stem = mode == ImageGalleryLabelMode.Numbers ? (i + 1).ToString(CultureInfo.InvariantCulture) :
                    new string(Path.GetFileNameWithoutExtension(new string((names[i] ?? "").Where(c => !char.IsControl(c)).ToArray()).Replace('\\', '/')).Normalize(NormalizationForm.FormC)
                        .Where(c => !char.IsControl(c) && c != '<' && c != '>').ToArray()).Trim();
                if (string.IsNullOrEmpty(stem)) stem = (i + 1).ToString(CultureInfo.InvariantCulture);
                string label = Trim(stem, 32);
                for (int duplicate = 2; !used.Add(label); duplicate++)
                { string suffix = " (" + duplicate + ")"; label = Trim(stem, 32 - suffix.Length) + suffix; }
                result[i] = label;
            }
            return result;
        }
        private static string Trim(string value, int count)
        {
            var elements = StringInfo.ParseCombiningCharacters(value);
            return elements.Length <= count ? value : value.Substring(0, elements[count - 1]) + "…";
        }
    }
}
#endif
