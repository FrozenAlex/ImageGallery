#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using nadena.dev.modular_avatar.core;
using VRC.Dynamics;
using VRC.SDK3.Dynamics.Constraint.Components;

namespace PhotoSystemTools
{
    public static partial class PhotoSystemGenerator
    {
        private const string MainDropPath = "WorldDropMain";
        private const string GridDropPath = "WorldDropGrid";
        private const string MainViewerPath = MainDropPath + "/MainViewer";
        private const string GridViewPath = GridDropPath + "/GridView";

        private static void PrepareWorldDrop(GameObject root, bool addGrid)
        {
            var armature = root.transform.Find("MainViewerArmature");
            var viewer = root.transform.Find("MainViewer");
            if (armature == null || viewer == null)
                throw new InvalidDataException("Prefab needs MainViewer and MainViewerArmature for world drop.");

            // Keep the constraint outside the objects controlled by visibility clips.
            // Moving the renderer with its bones also keeps its culling bounds together.
            var main = CreateDropAnchor(root.transform, MainDropPath);
            armature.SetParent(main, false);
            viewer.SetParent(main, false);
            if (addGrid)
                root.transform.Find("GridView").SetParent(CreateDropAnchor(root.transform, GridDropPath), false);
        }

        private static Transform CreateDropAnchor(Transform parent, string name)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            var constraint = anchor.gameObject.AddComponent<VRCParentConstraint>();
            constraint.Sources.Add(new VRCConstraintSource(parent, 1f, Vector3.zero, Vector3.zero));
            constraint.GlobalWeight = 1f;
            constraint.IsActive = true;
            constraint.Locked = true;
            constraint.FreezeToWorld = false;
            constraint.RebakeOffsetsWhenUnfrozen = false;
            return anchor;
        }

        private static void BuildWorldDropControls(GameObject root, AnimatorController controller,
            string generatedRoot, string instanceName, bool addGrid)
        {
            AddWorldDropControl(root, controller, generatedRoot, instanceName, "Main", MainDropPath);
            if (addGrid)
                AddWorldDropControl(root, controller, generatedRoot, instanceName, "Grid", GridDropPath);
        }

        private static void AddWorldDropControl(GameObject root, AnimatorController controller,
            string generatedRoot, string instanceName, string target, string anchorPath)
        {
            string parameter = instanceName + "_Drop" + target;
            controller.AddParameter(parameter, AnimatorControllerParameterType.Bool);
            var parameters = root.GetComponent<ModularAvatarParameters>();
            parameters.parameters.Add(new ParameterConfig
            {
                nameOrPrefix = parameter, syncType = ParameterSyncType.Bool,
                localOnly = false, saved = false, defaultValue = 0f,
                hasExplicitDefaultValue = true
            });
            EditorUtility.SetDirty(parameters);

            controller.AddLayer("Drop " + target);
            var layers = controller.layers;
            var layer = layers[layers.Length - 1];
            layer.defaultWeight = 1f;
            AnimatorState following = null, dropped = null;
            for (int i = 0; i < 2; i++)
            {
                var clip = new AnimationClip
                {
                    name = instanceName + "_Drop" + target + (i == 0 ? "_Follow" : "_Frozen")
                };
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(
                    anchorPath, typeof(VRCParentConstraint), nameof(VRCParentConstraint.FreezeToWorld)),
                    AnimationCurve.Constant(0f, 1f, i));
                AssetDatabase.CreateAsset(clip, generatedRoot + "/Animations/" + clip.name + ".anim");
                var state = layer.stateMachine.AddState(i == 0 ? "Following" : "Dropped");
                state.motion = clip;
                state.writeDefaultValues = true;
                if (i == 0) following = state;
                else dropped = state;
            }
            layer.stateMachine.defaultState = following;
            var drop = following.AddTransition(dropped);
            drop.AddCondition(AnimatorConditionMode.If, 0f, parameter);
            var recall = dropped.AddTransition(following);
            recall.AddCondition(AnimatorConditionMode.IfNot, 0f, parameter);
            foreach (var transition in new[] { drop, recall })
            {
                transition.hasExitTime = false;
                transition.duration = 0f;
            }
            controller.layers = layers;
            EditorUtility.SetDirty(controller);

            var menu = new GameObject("MI_Drop" + target);
            menu.transform.SetParent(root.transform.Find("MI_Setting"), false);
            var item = menu.AddComponent<ModularAvatarMenuItem>();
            item.label = "Drop " + target;
            item.isSynced = true;
            item.isSaved = false;
            SetControl(item, PortableControlType.Toggle, parameter, 1f);
        }
    }
}
#endif
