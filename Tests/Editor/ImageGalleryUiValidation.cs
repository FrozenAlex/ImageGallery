/*
 * ImageGallery — Inspect rendered tab layouts in an isolated Unity validation project.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * This explicit batch test never runs automatically in the interactive editor.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using nadena.dev.ndmf.localization;
namespace ImageGalleryTools
{
    public static class ImageGalleryUiValidation
    {
        static BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        static readonly List<string> report = new List<string>();
        static readonly List<string> errors = new List<string>();
        static void Log(string text, string trace, LogType type)
        {
            if ((type == LogType.Error || type == LogType.Exception) &&
                (text.Contains("GUI") || trace.Contains("ImageGalleryWindow.OnGUI") || trace.Contains("ImageGalleryAtlasPanel.Draw")))
                errors.Add(text + "\n" + trace);
        }
        public static async void Run()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker")) return;
            int result = 0;
            ImageGalleryWindow window = null;
            string language = LanguagePrefs.Language;
            Application.logMessageReceived += Log;
            var observed = new HashSet<string>();
            ImageGalleryHelp.ObserveToggle = (label, row, field, tooltip) =>
            {
                if (Math.Abs(row.x - field.x) > .1f || field.width > 20 || string.IsNullOrEmpty(tooltip))
                    errors.Add("Checkbox alignment/tooltip: " + label);
                observed.Add(label);
            };
            try
            {
                window = ScriptableObject.CreateInstance<ImageGalleryWindow>();
                window.Show();
                var stepField = typeof(ImageGalleryWindow).GetField("step", flags);
                var buildPanel = (ImageGalleryBuildPanel)typeof(ImageGalleryWindow).GetField("build", flags).GetValue(window);
                typeof(ImageGalleryBuildPanel).GetField("nextEstimate", flags).SetValue(buildPanel, double.PositiveInfinity);
                buildPanel.Completed = true;
                typeof(ImageGalleryBuildPanel).GetField("optional", flags).SetValue(buildPanel, true);
                typeof(ImageGalleryBuildPanel).GetField("performance", flags).SetValue(buildPanel, true);
                typeof(ImageGalleryBuildPanel).GetField("target", flags).SetValue(buildPanel, ImageGalleryTarget.Quest);
                var atlasPanel = (ImageGalleryAtlasPanel)typeof(ImageGalleryWindow).GetField("atlas", flags).GetValue(window);
                typeof(ImageGalleryAtlasPanel).GetField("advanced", flags).SetValue(atlasPanel, true);
                var completion = ImageGalleryLocalization.F(ImageGalleryBuildPanel.AddedMessage,
                    "Chocolat", ImageGalleryAssets.BuildFolder + "/FroozenAlex's Image Atlases 2 2/FroozenAlex's Image Atlases 2.prefab", "FroozenAlex's Image Atlases 2");
                typeof(ImageGalleryBuildPanel).GetField("completion", flags).SetValue(buildPanel, completion);
                foreach (string locale in new[] { "en-US", "ja-JP", "ru-RU", "ko-KR", "zh-Hans", "zh-Hant" })
                foreach (Vector2 size in new[] { new Vector2(700,620), new Vector2(876,804) })
                for (int step = 0; step < 3; step++)
                {
                    observed.Clear();
                    LanguagePrefs.Language = locale;
                    var estimate = new ImageGalleryPerformance { Scope = "Whole-avatar estimate", Partial = true };
                    estimate.Rows.Add(new ImageGalleryPerformance.Row { Label = "Polygons", Value = "12529", Added = "+240", Available = true,
                        Rating = VRC.SDKBase.Validation.Performance.PerformanceRating.Good, Help = "Gallery contribution" });
                    typeof(ImageGalleryBuildPanel).GetField("report", flags).SetValue(buildPanel, estimate);
                    bool outsideAssets = size.x == 700;
                    typeof(ImageGalleryAtlasPanel).GetField("outputFolder", flags).SetValue(atlasPanel,
                        outsideAssets ? "../OutsideAtlasFolder" : "Assets/ValidAtlasFolder");
                    window.position = new Rect(40, 40, size.x, size.y);
                    stepField.SetValue(window, step);
                    window.SendEvent(new Event { type = EventType.Layout });
                    window.SendEvent(new Event { type = EventType.Repaint });
                    window.Repaint();
                    await Task.Delay(50);
                    // Inspect actual IMGUI area layout caches, not just the assigned panel bounds.
                    var containers = window.rootVisualElement.panel.visualTree.Query<IMGUIContainer>().ToList();
                    float largestArea = 0;
                    int controls = 0, areaCount = 0, completionLabels = 0, atlasWarnings = 0, contributions = 0;
                    foreach (var container in containers)
                    {
                        var cache = typeof(IMGUIContainer).GetField("m_Cache", flags).GetValue(container);
                        if (cache == null) continue;
                        var areas = cache.GetType().GetField("windows", flags).GetValue(cache);
                        var entries = (IList)areas.GetType().GetField("entries", flags).GetValue(areas);
                        areaCount += entries.Count;
                        foreach (var entry in entries)
                        {
                            if (step == 1) atlasWarnings += CountText(entry, ImageGalleryLocalization.T("Generated atlas output must be inside this Unity project's Assets folder."));
                            if (step == 2) contributions += CountText(entry, ImageGalleryLocalization.T("Polygons") + ": " + ImageGalleryLocalization.T("Good") + " (12529) (+240)");
                            var rect = (Rect)entry.GetType().GetField("rect", flags).GetValue(entry);
                            if (rect.y >= 60 && rect.width >= 600 && rect.height >= 450)
                            {
                                largestArea = Math.Max(largestArea, rect.width * rect.height);
                                if (step == 2) completionLabels += CheckWrappedCompletion(entry, completion.ToString(), rect.height);
                            }
                            if (rect.height > 100) controls += Count(entry);
                        }
                    }
                    if (largestArea == 0 || controls < 3)
                        throw new Exception("No visible content area/controls: " + locale + " " + size + " tab " + step + "; areas=" + areaCount + " controls=" + controls);
                    if (step == 2 && completionLabels == 0)
                        throw new Exception("No wrapped completion label: " + locale + " " + size);
                    if (step == 2 && contributions == 0) throw new Exception("No performance contribution row: " + locale + " " + size);
                    if (step == 1 && (atlasWarnings > 0) != outsideAssets)
                        throw new Exception("Atlas destination warning visibility: " + locale + " " + size + " outside=" + outsideAssets + " warnings=" + atlasWarnings);
                    string[] expected = step == 1 ? new[] { "Include subfolders", "Descending order", "Remove white print border" }
                        : step == 2 ? new[] { "Add next/previous control buttons", "Grid View", "Do not armature link/bone proxy to chest", "Do not add hand constraint", "Remove PhysBone",
                            "Quest", "Turn black filler background white", "I understand how world drop and syncing works" } : Array.Empty<string>();
                    if (expected.Any(label => !observed.Contains(label))) throw new Exception("Checkboxes not rendered: " + locale + " step " + step);
                    report.Add(locale + " " + size + " tab " + step + ": visible body, " + controls + " layout entries");
                    // Exercise real mouse input in both directions, including clicking the active tab.
                    for (int target = 0; target < 3; target++)
                    {
                        stepField.SetValue(window, step);
                        window.SendEvent(new Event { type = EventType.Layout });
                        window.SendEvent(new Event { type = EventType.Repaint });
                        var center = new Vector2((target + 0.5f) * size.x / 3f,
                            EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing + 28f);
                        window.SendEvent(new Event { type = EventType.MouseDown, button = 0, mousePosition = center });
                        window.SendEvent(new Event { type = EventType.MouseUp, button = 0, mousePosition = center });
                        window.SendEvent(new Event { type = EventType.Layout });
                        window.SendEvent(new Event { type = EventType.Repaint });
                        if ((int)stepField.GetValue(window) != target)
                            throw new Exception("Tab click failed: " + locale + " " + size + " " + step + " -> " + target);
                    }
                    File.WriteAllLines("ImageGallery-ui-results.txt", report);
                }
                if (errors.Count > 0) throw new Exception(string.Join("\n", errors));
                report.Add("PASS: 36 rendered tab/language/size combinations, 12 performance contributions, 12 wrapped completion messages, 12 conditional atlas warnings and 108 tab clicks, no IMGUI errors.");
            }
            catch (Exception e) { report.Add("FAIL: " + e); Debug.LogException(e); result = 1; }
            finally
            {
                File.WriteAllLines("ImageGallery-ui-results.txt", report);
                Debug.Log(report[report.Count - 1]);
                LanguagePrefs.Language = language;
                Application.logMessageReceived -= Log;
                ImageGalleryHelp.ObserveToggle = null;
                if (window != null) window.Close();
                EditorApplication.Exit(result);
            }
        }
        static int CheckWrappedCompletion(object entry, string text, float bodyHeight)
        {
            var content = entry.GetType().GetField("m_Content", flags)?.GetValue(entry) as GUIContent;
            if (content != null && content.text == text)
            {
                var rect = (Rect)entry.GetType().GetField("rect", flags).GetValue(entry);
                float requiredHeight = EditorStyles.wordWrappedLabel.CalcHeight(content, rect.width);
                // Step 2 is scrollable: content can lie below the viewport, but must keep its full wrapped height.
                if (rect.height + 1 < requiredHeight)
                    throw new Exception("Completion message clipped: " + rect + "; required height=" + requiredHeight + "; body=" + bodyHeight);
                return 1;
            }
            var children = entry.GetType().GetField("entries", flags)?.GetValue(entry) as IList;
            int count = 0;
            if (children != null)
                foreach (var child in children) count += CheckWrappedCompletion(child, text, bodyHeight);
            return count;
        }
        static int CountText(object entry, string text)
        {
            var content = entry.GetType().GetField("m_Content", flags)?.GetValue(entry) as GUIContent;
            int count = content != null && content.text == text ? 1 : 0;
            var children = entry.GetType().GetField("entries", flags)?.GetValue(entry) as IList;
            if (children != null)
                foreach (var child in children) count += CountText(child, text);
            return count;
        }
        static int Count(object entry)
        {
            var field = entry.GetType().GetField("entries", flags);
            if (field == null) return 1;
            int count = 0;
            foreach (var child in (IList)field.GetValue(entry)) count += Count(child);
            return count;
        }
    }
}
#endif
