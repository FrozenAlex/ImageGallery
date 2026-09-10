#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using nadena.dev.modular_avatar.core;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        internal const string MenuIconsFolder = "Assets/jwwwun/Photosystemgenerator/MenuIcons";

        internal static void ApplyMenuIcons(GameObject root)
        {
            foreach (var item in root.GetComponentsInChildren<ModularAvatarMenuItem>(true))
            {
                string iconName = item.gameObject == root ? "photosystem" :
                    item.name == "MI_Setting" ? "settings" :
                    item.name == "MI_GridView" ? "grid" :
                    item.name == "MI_HideViewer" ? "hide" :
                    item.name == "MI_Shrink" ? "shrink" : null;
                if (iconName == null) continue;
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuIconsFolder + "/" + iconName + ".png");
                if (icon == null) continue;
                item.Control.icon = icon;
                EditorUtility.SetDirty(item);
                PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }

            // VRCFury owns the drop controls. Use its serialized fields so the
            // generator does not depend on VRCFury's internal model classes.
            foreach (var component in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (component == null || component.GetType().FullName != "VF.Model.VRCFury") continue;
                var serialized = new SerializedObject(component);
                var content = serialized.FindProperty("content");
                var menuName = content?.FindPropertyRelative("name")?.stringValue;
                string iconName = menuName != null && menuName.EndsWith("/Drop Main") ? "drop-main" :
                    menuName != null && menuName.EndsWith("/Drop Grid") ? "drop-grid" : null;
                if (iconName == null) continue;
                var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(MenuIconsFolder + "/" + iconName + ".png");
                var enabled = content.FindPropertyRelative("enableIcon");
                var reference = content.FindPropertyRelative("icon")?.FindPropertyRelative("objRef");
                if (icon == null || enabled == null || reference == null) continue;
                enabled.boolValue = true;
                reference.objectReferenceValue = icon;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            }
        }
    }
}
#endif
