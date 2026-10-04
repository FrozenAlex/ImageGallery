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
        private static readonly Dictionary<string,string> Help = new Dictionary<string,string>
        {
            { "Next / Previous Controls", Controls },
            { "Image folder", "Choose any folder of PNG or JPEG images on your computer. Images do not need to be imported into Unity." },
            { "New atlas folder", "Creates a new folder inside Assets. Existing atlas exports are preserved." },
            { "Images per atlas", "More images per atlas use fewer textures, but give each image fewer pixels." },
            { "Atlas size", "Larger atlases improve image resolution but use more texture memory." },
            { "Background", "Fills unused image space. Transparent backgrounds need transparent PC materials; Quest uses an opaque background." },
            { "Sort by", "Sets the image order used by the menu and next / previous controls." },
            { "Descending order", "Reverses the selected sort order." },
            { "Include subfolders", "Also includes images in folders below the selected image folder." },
            { "Remove white print border", "Crops detected white print borders before packing. Off by default." },
            { "Unity texture compression", "Compressed textures use less memory. Uncompressed textures preserve more detail but are much larger." },
            { "Build Atlases", "Packs 1–255 images into a new atlas set and selects it in Step 2." },
            { "Advanced Settings", "Image ordering, background, border removal and texture compression." },
            { "Avatar (optional)", "Drag your avatar GameObject or prefab here." },
            { "Menu name (optional)", "The avatar menu label. Leave empty to use Gallery." },
            { "Atlas set", "Preview of the selected atlas. Step 1 selects its completed export automatically." },
            { "Selected atlas set", "Preview of the selected atlas. Step 1 selects its completed export automatically." },
            { "Rescan", "Refreshes the list of generated atlas sets." },
            { "Use another atlas folder…", "Select an existing ImageGallery export containing manifest.json. Usually Step 1 selects this for you." },
            { "Material / shader", "Chooses the PC material appearance. Automatic prefers lilToon when installed; Quest always uses opaque Mobile Toon Lit." },
            { "Source material", "Copies appearance settings. The gallery replaces the main texture and UV settings; the source material is unchanged." },
            { "Grid View — shows all images together", "Adds one mesh and material slot per atlas. Hidden meshes still count toward the avatar performance rank." },
            { "Do not armature link/bone proxy to chest", "Removes the chest bone proxy from MainViewerRoot/DefaultPosition. The viewer keeps its authored constraints, but you must position and attach its anchor yourself." },
            { "Remove viewer PhysBone", "Removes the viewer PhysBone from Bone1, reducing physics cost. The viewer no longer swings or responds to PhysBone grabbing." },
            { "Image menu labels", "Numbers preserve the image order. Filenames omit extensions and shorten long or duplicate labels without changing parameters." },
            { "Optional Settings", "Configure Grid View, attachment, physics and image menu labels." },
            { "Platform support", "PC, Quest or one prefab with both material variants. Android settings are kept here to simplify the main workflow." },
            { "Build for", "PC, Quest or one prefab with both material variants. Android settings are kept here to simplify the main workflow." },
            { "Quest shader", "Quest avatars require supported mobile shaders. The gallery uses opaque VRChat/Mobile/Toon Lit." },
            { "Android atlas maximum", "Caps the generated Android atlas resolution. Smaller textures reduce memory and download size; PC textures are unchanged." },
            { "White Android background", "Flattens transparent atlas areas onto white instead of black for the opaque Android material." },
            { "Estimated performance", "Estimates include hidden components. Only an SDK build can verify the final avatar and download size." },
            { "Result for", "Switches the displayed platform thresholds and texture estimates. Does not switch Unity's build target." },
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
            { "Step 1. Pack images on atlas", "Choose any folder of PNG or JPEG images on your computer. Images do not need to be imported into Unity." },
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
            return EditorGUI.Toggle(field, new GUIContent("", content.tooltip), value);
        }
    }
}
#endif
