/*
 * ImageGallery — Resize the regular viewer mesh through a radial control.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        internal const float DefaultScale = .33f;
        internal const float DefaultResize = (DefaultScale - .1f) / .9f;
        internal static void BuildResizeControl(GameObject root, AnimatorController controller,
            string generatedRoot, string instanceName)
        {
            var viewer = root.transform.Find(MainViewerPath);
            var authoredScale = viewer.localScale;
            viewer.localScale = authoredScale * DefaultScale;
            const string parameter = "ImageGallery_Resize";
            controller.AddParameter(new AnimatorControllerParameter
            { name = parameter, type = AnimatorControllerParameterType.Float, defaultFloat = DefaultResize });
            var parameters = root.GetComponent<ModularAvatarParameters>();
            parameters.parameters.Add(new ParameterConfig
            {
                nameOrPrefix = parameter, internalParameter = true, syncType = ParameterSyncType.Float,
                localOnly = false, saved = false, defaultValue = DefaultResize, hasExplicitDefaultValue = true
            });
            var tree = new BlendTree
            { name = "ImageGallery_Resize", blendType = BlendTreeType.Simple1D, blendParameter = parameter, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, controller);
            for (int i = 0; i <= 1; i++)
            {
                var clip = new AnimationClip { name = instanceName + "_Resize_" + i };
                Vector3 scale = authoredScale * (i == 0 ? .1f : 1f);
                for (int axis = 0; axis < 3; axis++)
                    AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(MainViewerPath, typeof(Transform),
                        "m_LocalScale." + "xyz"[axis]), AnimationCurve.Constant(0f, 1f, scale[axis]));
                AssetDatabase.CreateAsset(clip, generatedRoot + "/Animations/" + clip.name + ".anim");
                tree.AddChild(clip, i);
            }
            controller.AddLayer("Resize");
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1f;
            var state = layer.stateMachine.AddState("Resize");
            state.motion = tree;
            state.writeDefaultValues = true;
            layer.stateMachine.defaultState = state;
            controller.layers = layers;
            BindTemplateMenuParameter(root, "MI_Setting/MI_Resize", parameter, radial: true);
            EditorUtility.SetDirty(parameters);
            EditorUtility.SetDirty(controller);
        }
    }
}
#endif
