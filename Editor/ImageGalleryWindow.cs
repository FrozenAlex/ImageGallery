/*
 * ImageGallery — Three-step editor workflow and shared UI.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace ImageGalleryTools
{
    public sealed class ImageGalleryWindow : EditorWindow
    {
        [SerializeField] private int step;
        [SerializeField] private ImageGalleryDownloadPanel download;
        [SerializeField] private ImageGalleryAtlasPanel atlas;
        [SerializeField] private ImageGalleryBuildPanel build;
        [MenuItem("Tools/ImageGallery")]
        public static void Open() => GetWindow<ImageGalleryWindow>("ImageGallery");
        private void OnEnable()
        {
            minSize = new Vector2(700, 620);
            download = download != null ? download : CreateInstance<ImageGalleryDownloadPanel>();
            atlas = atlas != null ? atlas : CreateInstance<ImageGalleryAtlasPanel>();
            build = build != null ? build : CreateInstance<ImageGalleryBuildPanel>();
            foreach (var panel in Panels) { panel.hideFlags = HideFlags.HideAndDontSave; panel.Owner = this; }
            ImageGalleryLocalization.Watch(this, "ImageGallery");
        }
        private ImageGalleryPanel[] Panels => new ImageGalleryPanel[] { download, atlas, build };
        private void OnDisable()
        {
            foreach (var panel in Panels) if (panel != null) DestroyImmediate(panel);
            download = null; atlas = null; build = null;
        }
        private void OnInspectorUpdate()
        {
            foreach (var panel in Panels) if (panel != null) panel.Tick();
        }
        private void OnGUI()
        {
            if (download == null || atlas == null || build == null) return;
            float headerHeight = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing + 56f;
            using (new GUILayout.AreaScope(new Rect(0, 0, position.width, headerHeight)))
            {
                ImageGalleryLocalization.DrawSelector();
                string[] titles = { "Step 0. Import images from VRC", "Step 1. Pack images on atlas", "Step 2. Pack atlas on your avatar" };
                var labels = new GUIContent[3];
                for (int i = 0; i < 3; i++)
                    labels[i] = new GUIContent(ImageGalleryLocalization.T(titles[i]) +
                        (i == 0 ? "\n<b>(" + ImageGalleryLocalization.T("Optional") + ")</b>" : ""),
                        Panels[i].Completed ? ImageGalleryUI.Icon(true) : null,
                        ImageGalleryHelp.Tooltip(titles[i]));
                // Toolbar substitutes different first/middle/last styles. Draw each
                // tab with the same style and explicit bounds so all sizes match.
                var tabStyle = new GUIStyle(EditorStyles.miniButton)
                {
                    wordWrap = true,
                    richText = true,
                    alignment = TextAnchor.MiddleCenter,
                    fixedWidth = 0,
                    fixedHeight = 0,
                    margin = new RectOffset(),
                    padding = new RectOffset(8, 8, 4, 4)
                };
                float tabY = EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing + 4f;
                float tabWidth = position.width / labels.Length;
                int nextStep = step;
                for (int i = 0; i < labels.Length; i++)
                    // The current tab also returns true; it must not override a clicked earlier tab.
                    if (GUI.Toggle(new Rect(i * tabWidth, tabY, tabWidth, 48f), step == i, labels[i], tabStyle) && i != step)
                        nextStep = i;
                if (nextStep != step)
                {
                    step = nextStep;
                    Repaint();
                    // The new panel needs its own Layout pass before handling input or repaint.
                    GUIUtility.ExitGUI();
                }
            }
            // GetRect returns a dummy rectangle during Layout. BeginArea caches that
            // rectangle, so using GetRect here clips the entire panel to a few pixels.
            // Use window coordinates, which are valid on every IMGUI event instead.
            var area = new Rect(0, headerHeight, position.width, Mathf.Max(1, position.height - headerHeight));
            var active = Panels[step];
            DrawPanel(active, area);
        }
        internal static void DrawPanel(ImageGalleryPanel active, Rect area)
        {
            active.position = new Rect(0, 0, area.width, area.height);
            using (new GUILayout.AreaScope(area)) active.Draw();
        }
        internal void DownloadsCompleted(string folder) => atlas.SetInput(folder);
        internal void AtlasesCompleted(string folder) => build.SelectFolder(folder);
    }
    public abstract class ImageGalleryPanel : ScriptableObject
    {
        [System.NonSerialized] internal ImageGalleryWindow Owner;
        [System.NonSerialized] internal Rect position;
        [SerializeField] internal bool Completed;
        protected void Repaint() { if (Owner != null) Owner.Repaint(); }
        internal abstract void Draw();
        internal virtual void Tick() { }
    }
    internal static class ImageGalleryUI
    {
        internal static Texture2D Icon(bool success) => Resources.Load<Texture2D>(
            "PerformanceIcons/" + (success ? "Perf_Great_32" : "Perf_Horrible_32"));
        internal static void Status(string text, bool success, float availableWidth = 0)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label(Icon(success), GUILayout.Width(22), GUILayout.Height(22));
                // GUILayout calculates wrapped height from the actual available width.
                // EditorGUILayout.LabelField reserves a single line and clips long results.
                if (availableWidth > 0)
                {
                    // Reserve room for the icon, margins and a vertical scroll bar even
                    // on the first layout after changing language or window size.
                    float height = EditorStyles.wordWrappedLabel.CalcHeight(new GUIContent(text), Mathf.Max(1, availableWidth - 64));
                    GUILayout.Label(text, EditorStyles.wordWrappedLabel, GUILayout.ExpandWidth(true), GUILayout.MinHeight(height));
                }
                else GUILayout.Label(text, EditorStyles.wordWrappedLabel, GUILayout.ExpandWidth(true));
            }
        }
    }
}
#endif
