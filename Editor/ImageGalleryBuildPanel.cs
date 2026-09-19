/*
 * ImageGallery — Choose an atlas set and attach the generated gallery.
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
using UnityEditor;
using UnityEngine;

namespace ImageGalleryTools
{
    public sealed class ImageGalleryBuildPanel : ImageGalleryPanel
    {
        private sealed class Candidate
        {
            internal string Folder, Date;
            internal ManifestData Manifest;
            internal Texture2D Preview;
        }
        [NonSerialized] private List<Candidate> candidates = new List<Candidate>();
        [SerializeField] private string selectedFolder, menuName = "";
        [SerializeField] private bool menuNameEdited;
        [SerializeField] private GameObject avatar;
        [SerializeField] private bool optional, addGrid, detach;
        private Vector2 scroll;
        private string error;
        private ImageGalleryText completion;
        private void OnEnable() { Rescan(); UpdateDefaultMenuName(); }
        internal override void Tick() => UpdateDefaultMenuName();
        private void UpdateDefaultMenuName()
        {
            if (menuNameEdited) return;
            var owner = ImageGallerySDKSession.SignedIn ? VRC.Core.APIUser.CurrentUser.displayName : null;
            if (string.IsNullOrWhiteSpace(owner))
                owner = candidates.Find(c => c.Folder == selectedFolder)?.Manifest.owner_display_name;
            menuName = owner?.Trim() ?? "";
        }
        private void Rescan()
        {
            candidates.Clear();
            var files = new HashSet<string>(Directory.GetFiles(ImageGalleryAssets.ToolFolder,
                "manifest.json", SearchOption.AllDirectories), StringComparer.OrdinalIgnoreCase);
            // Explicit selections and step handoffs may point at a custom export folder.
            if (!string.IsNullOrEmpty(selectedFolder)) files.Add(selectedFolder + "/manifest.json");
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                try
                {
                    string folder = ImageGalleryAssets.AssetPath(Path.GetDirectoryName(file));
                    if (!seen.Add(folder)) continue;
                    var manifest = ManifestData.Read(folder);
                    candidates.Add(new Candidate
                    {
                        Folder = folder, Manifest = manifest,
                        Preview = AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/" + manifest.atlases[0].file),
                        Date = DateTime.TryParse(manifest.created_utc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var date)
                            ? date.ToLocalTime().ToString("g") : ""
                    });
                }
                catch (Exception) { /* Only current, valid ImageGallery exports belong in this list. */ }
            }
            candidates.Sort((a, b) => string.CompareOrdinal(b.Manifest.created_utc, a.Manifest.created_utc));
        }
        internal void SelectFolder(string folder)
        {
            selectedFolder = ImageGalleryAssets.AssetPath(folder);
            Rescan();
            UpdateDefaultMenuName();
            Completed = false;
        }
        internal override void Draw()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(ImageGalleryLocalization.T("Rescan"), GUILayout.Width(100))) Rescan();
                if (GUILayout.Button(ImageGalleryLocalization.T("Choose atlas folder")))
                {
                    string picked = EditorUtility.OpenFolderPanel(ImageGalleryLocalization.T("Choose atlas folder"), ImageGalleryAssets.AtlasFolder, "");
                    if (!string.IsNullOrEmpty(picked))
                        try { string path = ImageGalleryAssets.AssetPath(picked); ManifestData.Read(path); SelectFolder(path); error = null; }
                        catch (Exception e) { error = e.Message; }
                }
            }
            scroll = EditorGUILayout.BeginScrollView(scroll, GUILayout.ExpandHeight(true));
            if (candidates.Count == 0) EditorGUILayout.LabelField(ImageGalleryLocalization.T("Build an atlas set in Step 1."), EditorStyles.wordWrappedLabel);
            foreach (var item in candidates)
            {
                var row = EditorGUILayout.GetControlRect(false, 96);
                if (GUI.Toggle(row, item.Folder == selectedFolder, GUIContent.none, GUI.skin.button) && item.Folder != selectedFolder)
                { selectedFolder = item.Folder; UpdateDefaultMenuName(); Completed = false; error = null; }
                var thumbnail = new Rect(row.x + 8, row.y + 8, 80, 80);
                EditorGUI.DrawRect(thumbnail, new Color(.12f, .12f, .12f));
                if (item.Preview != null) GUI.DrawTexture(thumbnail, item.Preview, ScaleMode.ScaleToFit, true);
                float x = thumbnail.xMax + 10, w = row.xMax - x - 8;
                GUI.Label(new Rect(x, row.y + 8, w, 20), new GUIContent(Path.GetFileName(item.Folder), item.Folder), EditorStyles.boldLabel);
                GUI.Label(new Rect(x, row.y + 32, w, 20), ImageGalleryLocalization.F("{0} images · {1} atlases · {2} × {2}",
                    item.Manifest.ImageCount, item.Manifest.atlases.Count, item.Manifest.atlas_size).ToString());
                GUI.Label(new Rect(x, row.y + 58, w, 20), item.Date, EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();
            avatar = (GameObject)EditorGUILayout.ObjectField(new GUIContent(ImageGalleryLocalization.T("Avatar (optional)"),
                ImageGalleryLocalization.T("Drag your avatar GameObject or prefab here.")), avatar, typeof(GameObject), true);
            EditorGUI.BeginChangeCheck();
            var menuNameRect = EditorGUILayout.GetControlRect();
            var menuNameField = EditorGUI.PrefixLabel(menuNameRect,
                new GUIContent(ImageGalleryLocalization.T("Menu name (optional)")));
            menuName = EditorGUI.TextField(menuNameField, menuName);
            if (string.IsNullOrWhiteSpace(menuName) && Event.current.type == EventType.Repaint)
            {
                var placeholder = new Rect(menuNameField.x + 3, menuNameField.y,
                    Mathf.Max(0, menuNameField.width - 6), menuNameField.height);
                var placeholderStyle = new GUIStyle(EditorStyles.label);
                placeholderStyle.normal.textColor = EditorStyles.centeredGreyMiniLabel.normal.textColor;
                GUI.Label(placeholder, "Gallery", placeholderStyle);
            }
            if (EditorGUI.EndChangeCheck()) menuNameEdited = true;
            string targetError = null;
            try { ImageGalleryPlacement.Resolve(avatar); } catch (Exception e) { targetError = e.Message; }
            optional = EditorGUILayout.Foldout(optional, ImageGalleryLocalization.T("Optional Settings"), true);
            if (optional)
            {
                addGrid = EditorGUILayout.ToggleLeft(ImageGalleryLocalization.T("Add grid view (for fun; not recommended for performance)"), addGrid);
                if (addGrid) EditorGUILayout.LabelField(ImageGalleryLocalization.T("Adds 1 mesh and 1 active material slot per atlas."), EditorStyles.wordWrappedMiniLabel);
                detach = EditorGUILayout.ToggleLeft(new GUIContent(ImageGalleryLocalization.T("Do not armature link/bone proxy to chest"),
                    ImageGalleryLocalization.T("Removes the chest bone proxy from MainViewerRoot/DefaultPosition. The viewer keeps its authored constraints, but you must position and attach its anchor yourself.")), detach);
            }
            if (targetError != null) EditorGUILayout.HelpBox(ImageGalleryLocalization.T(targetError), MessageType.Error);
            var selected = candidates.Find(c => c.Folder == selectedFolder);
            bool tooMany = selected != null && selected.Manifest.ImageCount > 255;
            if (tooMany) EditorGUILayout.HelpBox(ImageGalleryLocalization.T("A gallery supports up to 255 images. Split these images into smaller atlas sets."), MessageType.Error);
            using (new EditorGUI.DisabledScope(selected == null || tooMany || targetError != null))
                if (GUILayout.Button(ImageGalleryLocalization.T("Build ImageGallery"), GUILayout.Height(32))) Build();
            if (error != null) EditorGUILayout.HelpBox(ImageGalleryLocalization.T(error), MessageType.Error);
            if (Completed) ImageGalleryUI.Status(completion, true);
        }
        private void Build()
        {
            string folder = null;
            GameObject root = null;
            Completed = false;
            error = null;
            try
            {
                ImageGalleryPlacement.Resolve(avatar);
                string name = Path.GetFileName(selectedFolder);
                folder = ImageGalleryAssets.UniqueFolder(ImageGalleryAssets.BuildFolder + "/" + name);
                root = ImageGalleryGenerator.Build(selectedFolder, folder, new ImageGalleryBuildOptions
                { AddGrid = addGrid, DetachFromChest = detach, MenuName = menuName });
                var attached = ImageGalleryPlacement.Attach(root, avatar);
                completion = ImageGalleryLocalization.F(attached != null
                    ? "Step 2 done. Added to {0}. Prefab: {1}. Position the gallery object if it is out of view."
                    : "Step 2 done. Add {0} to your avatar. Prefab: {1}. Position the gallery object if it is out of view.",
                    attached != null ? attached.name : root.name, folder + "/" + name + ".prefab");
                Completed = true;
            }
            catch (Exception e)
            {
                if (root != null) { DestroyImmediate(root); if (folder != null) AssetDatabase.DeleteAsset(folder); }
                error = e.Message;
                Debug.LogException(e);
            }
            if (Completed && avatar == null && root != null && !Application.isBatchMode)
            {
                EditorGUIUtility.PingObject(root);
                EditorUtility.DisplayDialog(ImageGalleryLocalization.T("ImageGallery created"),
                    ImageGalleryLocalization.F("In the Hierarchy, drag and drop \"{0}\" onto your avatar's root GameObject.\n\nPosition the gallery if it is out of view.", root.name).ToString(),
                    ImageGalleryLocalization.T("OK"));
            }
        }
    }
}
#endif
