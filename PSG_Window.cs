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
        private string[] candidates;
        private int selected = -1;
        private bool addGrid = true;
        [SerializeField] private bool removeWhiteBorder;

        // Scan root - only this subtree is searched for manifest.json
        private const string ScanRoot = "Assets/jwwwun";
        // Where generated instances + their prefabs land
        private const string OutputRoot = "Assets/jwwwun/Photosystemgenerator/#BuildResult";

        [MenuItem("Tools/Photo System Builder")]
        public static void Open() => GetWindow<PhotoSystemWindow>("Photo System");

        private void OnEnable() => Rescan();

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
            selected = -1;
        }

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                $"Detected folders containing manifest.json under {ScanRoot}:\n" +
                "Select one, choose options, then Build.", MessageType.Info);

            if (GUILayout.Button("Rescan")) Rescan();

            scroll = EditorGUILayout.BeginScrollView(scroll);
            if (candidates.Length == 0)
                EditorGUILayout.LabelField("  (no folders with manifest.json found)");
            for (int i = 0; i < candidates.Length; i++)
            {
                bool sel = GUILayout.Toggle(selected == i, "    " + candidates[i], GUI.skin.button);
                if (sel && selected != i) selected = i;
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(selected < 0))
            {
                EditorGUILayout.Space();
                addGrid = EditorGUILayout.Toggle(new GUIContent(
                    "Add Grid View (extra mesh + materials per atlas)"), addGrid);
                removeWhiteBorder = EditorGUILayout.Toggle(new GUIContent(
                    "Remove white print border",
                    "Remove the standard print frame, or detect white frames on other sizes. Applies to viewer, grid and thumbnails; originals are preserved."), removeWhiteBorder);
                if (removeWhiteBorder)
                    EditorGUILayout.HelpBox("Removes the standard print frame while preserving white areas inside the photo. Other sizes use automatic frame detection. Originals stay unchanged.", MessageType.Info);

                EditorGUILayout.Space();
                if (GUILayout.Button("Build", GUILayout.Height(32))) Build();
            }
        }

        private void Build()
        {
            try
            {
                var (name, folder) = AllocateInstance();
                Debug.Log($"[PhotoSystem] '{name}' from {candidates[selected]} -> {folder}");
                var root = PhotoSystemGenerator.BuildPhotoSystem(
                    candidates[selected], name, folder, addGrid, removeWhiteBorder);

                // Save a prefab of the generated system inside its own folder
                string prefabDir = Path.Combine(
                    Path.GetFullPath(Application.dataPath + "/.."), folder);
                string prefabPath = $"{folder}/{name}.prefab";
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                Debug.Log($"[PhotoSystem] Prefab saved: {prefabPath}", root);

                EditorUtility.DisplayDialog("Photo System",
                    $"Generated '{name}'.\nPrefab: {prefabPath}\nDrop it under your avatar root.", "OK");
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.DisplayDialog("Photo System - Error", e.Message, "OK");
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
