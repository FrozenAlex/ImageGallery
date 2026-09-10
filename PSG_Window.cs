// PSG_Window.cs
#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace PhotoSystemTools
{
    public class PhotoSystemWindow : EditorWindow
    {
        private Vector2 scroll;
        private float headerHeight = 100f, footerHeight = 70f;
        private string[] candidates;
        [NonSerialized] private CandidatePreview[] previews;

        private sealed class CandidatePreview
        {
            internal Texture2D atlas;
            internal Rect uv;
        }
        private int selected = -1;
        private bool addGrid = true;

        // Scan root - only this subtree is searched for manifest.json
        private const string ScanRoot = "Assets/jwwwun";
        // Where generated instances + their prefabs land
        private const string OutputRoot = "Assets/jwwwun/Photosystemgenerator/#BuildResult";

        [MenuItem("Tools/Photo System/3. Photo System Builder", false, 102)]
        public static void Open() => GetWindow<PhotoSystemWindow>(PSGLocalization.T("Photo System"));

        internal static void OpenForManifest(string folder)
        {
            var window = GetWindow<PhotoSystemWindow>(PSGLocalization.T("Photo System"));
            window.Rescan();
            window.selected = Array.FindIndex(window.candidates, path => string.Equals(
                Path.GetFullPath(path), Path.GetFullPath(folder), StringComparison.OrdinalIgnoreCase));
            window.Show();
        }

        private void OnEnable() { PSGLocalization.Watch(this, "Photo System"); minSize = new Vector2(640, 420); Rescan(); }

        private void Rescan()
        {
            var norm = new Func<string, string>(p =>
                Path.GetFullPath(p).Replace("\\", "/").TrimEnd('/'));
            string root = Path.GetFullPath(ScanRoot);

            if (!Directory.Exists(root))
                root = Application.dataPath; // fallback if preferred root missing

            candidates = Directory
                .GetFiles(root, "manifest.json", SearchOption.AllDirectories)
                .Select(f => "Assets" + norm(Path.GetDirectoryName(f))
                    .Substring(norm(Application.dataPath).Length))
                .ToArray();
            previews = candidates.Select(LoadCandidatePreview).ToArray();
            selected = -1;
        }

        private static CandidatePreview LoadCandidatePreview(string folder)
        {
            var preview = new CandidatePreview();
            try
            {
                var manifest = JsonUtility.FromJson<ManifestData>(File.ReadAllText(folder + "/manifest.json"));
                if (manifest?.atlases == null) return preview;
                foreach (var atlas in manifest.atlases)
                {
                    var first = atlas.slots?.FirstOrDefault(slot => slot != null &&
                        !string.IsNullOrEmpty(slot.source) && slot.index >= 0 && slot.index < PSGAtlasLayout.Capacity(manifest));
                    if (first == null) continue;
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + atlas.file);
                    if (texture == null) return preview;
                    // Draw only the first occupied photo cell, using the same edge
                    // inset as the viewer. Imported textures are shared, not copied.
                    var uv = PSGAtlasLayout.Uv(first.index, manifest);
                    var inset = new Vector2(1.5f / texture.width, 1.5f / texture.height);
                    preview.atlas = texture;
                    preview.uv = new Rect(uv.position + inset, uv.size - inset * 2f);
                    return preview;
                }
            }
            catch (Exception)
            {
                // A broken preview must not prevent listing the atlas folder.
            }
            return preview;
        }
        private void OnGUI()
        {
            const float padding = 6f;
            float width = Mathf.Max(1f, position.width - padding * 2f);
            var headerRect = new Rect(padding, padding, width, headerHeight);
            var footerRect = new Rect(padding, position.height - padding - footerHeight, width, footerHeight);
            var listRect = new Rect(padding, headerRect.yMax + padding, width,
                Mathf.Max(1f, footerRect.y - headerRect.yMax - padding * 2f));

            using (new GUILayout.AreaScope(headerRect))
            using (var header = new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(false)))
            {
                DrawHeader();
                MeasureHeight(header.rect, ref headerHeight);
            }
            using (new GUILayout.AreaScope(listRect))
                DrawCandidateList(listRect.height);
            using (new GUILayout.AreaScope(footerRect))
            using (var footer = new EditorGUILayout.VerticalScope(GUILayout.ExpandHeight(false)))
            {
                DrawFooter();
                MeasureHeight(footer.rect, ref footerHeight);
            }
        }

        private void MeasureHeight(Rect rect, ref float height)
        {
            if (Event.current.type != EventType.Repaint || rect.height <= 0f) return;
            float measured = Mathf.Ceil(rect.height);
            if (Mathf.Approximately(height, measured)) return;
            height = measured;
            Repaint();
        }

        private void DrawHeader()
        {
            PSGLocalization.DrawSelector();
            EditorGUILayout.HelpBox(
                PSGLocalization.F("Detected folders containing manifest.json under {0}:\nSelect one, choose options, then Build.", ScanRoot).ToString(), MessageType.Info);

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(PSGLocalization.T("Rescan"))) Rescan();
                if (GUILayout.Button(PSGLocalization.T("Create Atlases"))) PSGAtlasWindow.Open();
            }
        }

        private void DrawCandidateList(float height)
        {
            scroll = EditorGUILayout.BeginScrollView(scroll, GUI.skin.box,
                GUILayout.Height(height), GUILayout.ExpandWidth(true));
            if (candidates.Length == 0)
                EditorGUILayout.LabelField(PSGLocalization.T("  (no folders with manifest.json found)"));
            for (int i = 0; i < candidates.Length; i++)
            {
                var row = EditorGUILayout.GetControlRect(false, 80, GUILayout.ExpandWidth(true));
                if (GUI.Toggle(row, selected == i, GUIContent.none, GUI.skin.button)) selected = i;
                var thumbnail = new Rect(row.x + 8, row.y + 8, 64, 64);
                EditorGUI.DrawRect(thumbnail, new Color(.12f, .12f, .12f));
                var preview = previews != null && i < previews.Length ? previews[i] : null;
                if (preview?.atlas != null)
                    GUI.DrawTextureWithTexCoords(thumbnail, preview.atlas, preview.uv, true);
                else
                    GUI.Label(thumbnail, PSGLocalization.T("No preview"), EditorStyles.centeredGreyMiniLabel);
                float labelX = thumbnail.xMax + 12;
                float labelWidth = Mathf.Max(1, row.xMax - labelX - 8);
                GUI.Label(new Rect(labelX, row.y + 18, labelWidth, 22),
                    new GUIContent(Path.GetFileName(candidates[i]), candidates[i]), EditorStyles.boldLabel);
                GUI.Label(new Rect(labelX, row.y + 42, labelWidth, 20),
                    new GUIContent(candidates[i], candidates[i]), EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
        }

        private void DrawFooter()
        {
            using (new EditorGUI.DisabledScope(selected < 0))
            {
                EditorGUILayout.Space();
                addGrid = EditorGUILayout.ToggleLeft(new GUIContent(
                    PSGLocalization.T("Add Grid View (extra mesh + materials per atlas)")), addGrid);

                EditorGUILayout.Space();
                if (GUILayout.Button(PSGLocalization.T("Build"), GUILayout.Height(32))) Build();
            }
        }

        private void Build()
        {
            try
            {
                var (name, folder) = AllocateInstance();
                Debug.Log($"[PhotoSystem] '{name}' from {candidates[selected]} -> {folder}");
                var root = PhotoSystemGenerator.BuildPhotoSystem(
                    candidates[selected], name, folder, addGrid);

                // Save a prefab of the generated system inside its own folder
                string prefabDir = Path.Combine(
                    Path.GetFullPath(Application.dataPath + "/.."), folder);
                string prefabPath = $"{folder}/{name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[PhotoSystem] Prefab saved: {prefabPath}", root);

                EditorUtility.DisplayDialog(PSGLocalization.T("Photo System"),
                    PSGLocalization.F("Generated '{0}'.\nPrefab: {1}\nDrop it under your avatar root.", name, prefabPath).ToString(), PSGLocalization.T("OK"));
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog(PSGLocalization.T("Photo System - Error"), PSGLocalization.T(e.Message), PSGLocalization.T("OK"));
            }
        }

        private static (string name, string folder) AllocateInstance()
        {
            Directory.CreateDirectory(Path.Combine(
                Path.GetFullPath(Application.dataPath + "/.."), OutputRoot));

            string name = "PhotoSystem";
            string folder = $"{OutputRoot}/{name}";
            int n = 2;
            while (Directory.Exists(Path.Combine(
                Path.GetFullPath(Application.dataPath + "/.."), folder)))
            {
                name = "PhotoSystem" + n;
                folder = $"{OutputRoot}/{name}";
                n++;
            }
            return (name, folder);
        }
    }
}
#endif
