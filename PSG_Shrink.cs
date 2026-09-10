#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        internal const float DefaultShrink = 0.67f;

        internal static void BuildShrinkControl(GameObject root, AnimatorController controller,
            string generatedRoot, string instanceName)
        {
            var viewer = root.transform.Find(MainViewerPath)?.GetComponent<SkinnedMeshRenderer>();
            if (viewer == null || viewer.sharedMesh == null)
                throw new InvalidDataException("MainViewer needs a skinned mesh with a Shrink blendshape.");
            int shapeIndex = -1;
            for (int i = 0; i < viewer.sharedMesh.blendShapeCount; i++)
                if (string.Equals(viewer.sharedMesh.GetBlendShapeName(i), "Shrink", StringComparison.OrdinalIgnoreCase))
                    shapeIndex = i;
            if (shapeIndex < 0)
                throw new InvalidDataException("MainViewer mesh has no Shrink blendshape.");

            viewer.SetBlendShapeWeight(shapeIndex, DefaultShrink * 100f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(viewer);
            string parameter = instanceName + "_Shrink";
            controller.AddParameter(new AnimatorControllerParameter
            {
                name = parameter, type = AnimatorControllerParameterType.Float, defaultFloat = DefaultShrink
            });
            var parameters = root.GetComponent<ModularAvatarParameters>();
            parameters.parameters.Add(new ParameterConfig
            {
                nameOrPrefix = parameter, syncType = ParameterSyncType.Float,
                localOnly = false, saved = false, defaultValue = DefaultShrink,
                hasExplicitDefaultValue = true
            });
            EditorUtility.SetDirty(parameters);

            var tree = new BlendTree
            {
                name = instanceName + "_Shrink", blendType = BlendTreeType.Simple1D,
                blendParameter = parameter, useAutomaticThresholds = false
            };
            AssetDatabase.AddObjectToAsset(tree, controller);
            for (int i = 0; i <= 1; i++)
            {
                var clip = new AnimationClip { name = instanceName + "_Shrink_" + (i * 100) };
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                    MainViewerPath, typeof(SkinnedMeshRenderer),
                    "blendShape." + viewer.sharedMesh.GetBlendShapeName(shapeIndex)),
                    AnimationCurve.Constant(0f, 1f, i * 100f));
                AssetDatabase.CreateAsset(clip, generatedRoot + "/Animations/" + clip.name + ".anim");
                tree.AddChild(clip, i);
            }
            controller.AddLayer("Shrink");
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1f;
            var state = layer.stateMachine.AddState("Shrink");
            state.motion = tree;
            state.writeDefaultValues = true;
            layer.stateMachine.defaultState = state;
            controller.layers = layers;

            var menu = new GameObject("MI_Shrink");
            menu.transform.SetParent(root.transform.Find("MI_Setting"), false);
            var item = menu.AddComponent<ModularAvatarMenuItem>();
            item.label = "Shrink";
            SetControl(item, PortableControlType.RadialPuppet, parameter);
            EditorUtility.SetDirty(controller);
        }
    }
}
#endif
