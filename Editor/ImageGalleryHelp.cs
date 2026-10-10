#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
namespace ImageGalleryTools
{
    internal static class ImageGalleryHelp
    {
        // Optional editor-test observer; observes the same rectangles used by IMGUI.
        internal static System.Action<string, Rect, Rect, string> ObserveToggle;
        internal const string Controls = "Adds arrows beside the image that you and other players can touch to move to the next or previous image. Each touch changes one image; the sequence wraps at the ends.";
        internal const string ImageFolder = "Choose a folder of PNG or JPEG images anywhere on your computer. Images do not need to be imported into Unity.";
        // Lists exactly the properties ImageGalleryMaterials.Configure writes on a copied material.
        internal const string CopyMaterial = "Copies your material and replaces only the image on the copy. Only these fields are changed: _MainTex and its tiling/offset; " +
            "Poiyomi _MainTexUV, _MainTexPan, _MainTexStochastic, _MainPixelMode, _MainIgnoreTexAlpha, _EnableUVManipulation, _ParallaxEnabled, _EnableParallax, _UVSettings…0; " +
            "lilToon _MainTex_ScrollRotate, _ShiftBackfaceUV, _UseParallax, _UsePOM, _MainTexUVMode. Your source material is never changed.";
        internal const string CopyMaterialNote = "Copy My Material: the only change is the image, meaning the main texture (_MainTex), its tiling/offset and the main-texture scrolling/UV effects that would move it. Everything else is copied as-is. Your source material is never changed.";
        internal const string Performance = "Estimates include hidden components. Only an SDK build can verify the final avatar and download size.\n\n" +
            "The (+value) is this gallery's estimated addition to the avatar. Shared textures are counted once. Bounds and enabled/disabled flags are not additive. Only metrics the gallery changes are listed.\n\n" +
            "For an actual performance measurement, use something like anatawa12's Actual Performance Window (vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/).";
        internal const string Quest = "Builds Quest-only materials. Quest support is experimental and untested: many features, such as world drop, don't work on Quest, and no further Quest features are planned.";
        private static readonly Dictionary<string,string> Help = new Dictionary<string,string>
        {
            { "Add next/previous control buttons", Controls },
            { "Image folder", ImageFolder },
            { "New atlas folder", "Creates a new folder inside Assets. Existing atlas exports are preserved." },
            { "Images per atlas", "More images per atlas use fewer textures, but give each image fewer pixels." },
            { "Atlas size", "Larger atlases improve image resolution but use more texture memory." },
            { "Background", "Fills unused image space. Transparent backgrounds need transparent PC materials, which can have sorting issues and overdraw; Quest uses an opaque background." },
            { "PC performance estimate", "Atlas textures only; desktop texture imports. Step 2 estimates the whole gallery." },
            { "Sort by", "Sets the image order used by the menu and next / previous controls." },
            { "Descending order", "Reverses the selected sort order." },
            { "Include subfolders", "Also includes images in folders below the selected image folder." },
            { "Remove white print border", "Crops detected white print borders before packing. Off by default." },
            { "Unity texture compression", "Compressed textures use less memory. Uncompressed textures preserve more detail but are much larger." },
            { "Build Atlases", "Packs 1–255 images into a new atlas set and selects it in Step 2." },
            { "Advanced Settings", "Image ordering, background, border removal and texture compression." },
            { "Avatar (optional)", "Drag your avatar GameObject or prefab here." },
            { "Menu name (optional)", "The avatar menu label. Leave empty to use Gallery." },
            { "Atlas set", "Click an atlas set to use it. Step 1 selects its completed export automatically." },
            { "Rescan", "Refreshes the list of generated atlas sets." },
            { "Use another atlas folder…", "Select an existing ImageGallery export containing manifest.json. Usually Step 1 selects this for you." },
            { "Material / shader of viewer", "Chooses the PC material appearance. Automatic prefers lilToon when installed; Quest always uses opaque Mobile Toon Lit. Transparent atlas backgrounds use transparent materials, which can have sorting issues and overdraw." },
            { "Copy My Material (experiment)", CopyMaterial },
            { "Source material", CopyMaterial },
            { "Grid View", "Shows all images together. Adds one mesh and material slot per atlas. Hidden meshes still count toward the avatar performance rank." },
            { "Do not armature link/bone proxy to chest", "Removes the chest bone proxy from MainViewerRoot/DefaultPosition. The viewer keeps its authored constraints, but you must position and attach its anchor yourself." },
            { "Do not add hand constraint", "Removes the Hand Constraint menu toggle and the right-hand bone proxy on MainViewerRoot/RightHandPosition. The viewer always stays at its chest position." },
            { "Remove PhysBone", "Removes the PhysBone on MainViewerRoot/MainViewerArmature/Bone1, reducing physics cost. The viewer no longer swings or responds to PhysBone grabbing." },
            { "Image menu labels", "Filenames omit extensions and shorten long or duplicate labels without changing parameters. Numbers show the image order instead." },
            { "More Optional Settings", "Image menu labels, menu name, material, Grid View, attachment, physics, Quest and the Tips menu." },
            { "Quest", Quest },
            { "Android atlas maximum", "Caps the generated Android atlas resolution. Smaller textures reduce memory and download size; PC textures are unchanged." },
            { "Turn black filler background white", "Quest materials are opaque, so transparent atlas areas are filled with black. This fills them with white instead." },
            { "I understand how world drop and syncing works", "Removes the Tips submenu from Settings. Leave this off to keep the in-game reminders about world drop and late joiners." },
            { "Estimated performance", Performance },
            { "Cost details", "Shows atlas sizes, optional feature costs, material assets, shader passes and synchronized parameter bits." },
            { "Build ImageGallery", "Creates a new gallery prefab and attaches it to the selected avatar. Existing galleries are preserved." },
            { "Verify Android avatar", "Builds the installed scene avatar with the VRChat SDK without uploading. Requires Android to be the active build target." },
            { "Verifying…", "Builds the installed scene avatar with the VRChat SDK without uploading. Requires Android to be the active build target." },
            { "Browse", "Opens a folder picker. You can also type or paste a folder path." },
            { "Cancel", "Stops the current operation. Completed downloads are kept; incomplete atlas exports are discarded." },
            { "Prints", "Include prints saved to your VRChat account." },
            { "Gallery photos", "Include gallery photos saved to your VRChat account." },
            { "Load images", "Loads available images using your existing VRChat SDK login. Select images before downloading." },
            { "All", "Selects every listed image for download." },
            { "None", "Clears the current download selection." },
            { "Download folder", "Local destination for downloaded images. Completed downloads become the Step 1 input folder." },
            { "Download selected", "Downloads selected images to the local folder. Already downloaded files are kept." },
            { "Open SDK account panel", "This reuses your login in VRChat SDK > Show Control Panel > Authentication." },
            { "Open VRChat SDK to sign in", "This reuses your login in VRChat SDK > Show Control Panel > Authentication." },
            { "Step 0. Import images from VRC", "Optional: import images from VRChat, or go straight to Step 1 with your own image folder." },
            { "Step 1. Pack images on atlas", ImageFolder },
            { "Step 2. Pack atlas on your avatar", "Creates a new gallery prefab and attaches it to the selected avatar. Existing galleries are preserved." },
        };
        internal static GUIContent C(string label, string help = null) => new GUIContent(ImageGalleryLocalization.T(label),
            ImageGalleryLocalization.T(help ?? (Help.TryGetValue(label, out var description) ? description : label)));
        internal static string Tooltip(string label) => C(label).tooltip;
        internal static bool Toggle(string label, bool value)
        {
            var content = C(label);
            var rect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
            var field = new Rect(rect.xMax - 18, rect.y, 18, rect.height);
            var text = new Rect(rect.x, rect.y, rect.width - 24, rect.height);
            if (Event.current.type == EventType.Repaint) ObserveToggle?.Invoke(label, rect, field, content.tooltip);
            EditorGUI.LabelField(text, content);
            if (GUI.enabled && Event.current.type == EventType.MouseDown && Event.current.button == 0 && text.Contains(Event.current.mousePosition))
            { value = !value; GUI.changed = true; Event.current.Use(); }
            // EditorGUI.Toggle indents its own rect, which pushes the box past the right edge inside indented sections.
            int indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            try { return EditorGUI.Toggle(field, new GUIContent("", content.tooltip), value); }
            finally { EditorGUI.indentLevel = indent; }
        }
    }
}
#endif
