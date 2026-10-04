#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Dynamics.Constraint.Components;

namespace ImageGalleryTools
{
    // Development-only batch entry point. Shipped users edit the assets in Resources/Animator.
    public static class ImageGalleryTemplateAuthoring
    {
        public static void Create()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker"))
                throw new InvalidOperationException("Template authoring requires the isolated validation project.");
            if (File.Exists(ImageGalleryAnimator.TemplatePath)) throw new InvalidOperationException("Never overwrite an authored template.");
            var prefab = ImageGalleryAssets.Template();
            string folder = Path.GetDirectoryName(ImageGalleryAnimator.TemplatePath).Replace('\\', '/');
            Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ImageGalleryAnimator.TemplatePath);
            ctrl.AddParameter(ImageGalleryAnimator.Index, AnimatorControllerParameterType.Int);
            ctrl.AddParameter(ImageGalleryAnimator.Hidden, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(ImageGalleryAnimator.Grid, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(ImageGalleryAnimator.Hand, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(new AnimatorControllerParameter { name = ImageGalleryAnimator.Resize, type = AnimatorControllerParameterType.Float,
                defaultFloat = ImageGalleryGenerator.DefaultResize });
            var baseLayers = ctrl.layers; baseLayers[0].name = "PhotoIndex"; ctrl.layers = baseLayers;
            var idle = ctrl.layers[0].stateMachine.AddState("Idle"); ctrl.layers[0].stateMachine.defaultState = idle;
            AnimatorStateMachine Layer(string name)
            { ctrl.AddLayer(name); return ctrl.layers.Last().stateMachine; }
            AnimationClip Clip(string name)
            { var c = new AnimationClip { name = name }; AssetDatabase.CreateAsset(c, folder + "/" + name + ".anim"); return c; }
            void Curve(AnimationClip clip, string path, Type type, string property, float value) =>
                AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, type, property), AnimationCurve.Constant(0, 1, value));
            AnimatorState State(AnimatorStateMachine sm, string name, AnimationClip clip, float x)
            { var state = sm.AddState(name, new Vector3(x, 100)); state.motion = clip; state.writeDefaultValues = false; return state; }
            var grid = Layer("Grid");
            var offClip = Clip("GridOff"); var onClip = Clip("GridOn");
            Curve(offClip, ImageGalleryGenerator.GridViewPath, typeof(GameObject), "m_IsActive", 0);
            Curve(onClip, ImageGalleryGenerator.GridViewPath, typeof(GameObject), "m_IsActive", 1);
            var off = State(grid, "OFF", offClip, 200); var on = State(grid, "ON", onClip, 500); grid.defaultState = off;
            ImageGalleryAnimator.Transition(off, on, ImageGalleryAnimator.Grid, AnimatorConditionMode.If);
            ImageGalleryAnimator.Transition(on, off, ImageGalleryAnimator.Grid, AnimatorConditionMode.IfNot);
            var visibility = Layer("Hide"); var hiddenClip = Clip("ViewerHidden"); var shownClip = Clip("ViewerShown");
            foreach (string path in new[] { ImageGalleryGenerator.MainViewerPath, ImageGalleryAnimator.LeftRenderer, ImageGalleryAnimator.RightRenderer })
            { Curve(hiddenClip, path, typeof(GameObject), "m_IsActive", 0); Curve(shownClip, path, typeof(GameObject), "m_IsActive", 1); }
            var hidden = State(visibility, "Hidden", hiddenClip, 200); var shown = State(visibility, "Shown", shownClip, 500); visibility.defaultState = hidden;
            ImageGalleryAnimator.Transition(shown, hidden, ImageGalleryAnimator.Index, AnimatorConditionMode.Equals, 0);
            ImageGalleryAnimator.Transition(shown, hidden, ImageGalleryAnimator.Hidden, AnimatorConditionMode.If);
            var show = ImageGalleryAnimator.Transition(hidden, shown, ImageGalleryAnimator.Index, AnimatorConditionMode.Greater, 0);
            show.AddCondition(AnimatorConditionMode.IfNot, 0, ImageGalleryAnimator.Hidden);
            var constraint = Layer("Constraint to head or chest");
            var chestClip = Clip("OnChest"); var handClip = Clip("OnHand");
            foreach (var pair in new[] { (chestClip, 1f), (handClip, 0f) })
            {
                Curve(pair.Item1, "MainViewerRoot/WorldPosition", typeof(VRCParentConstraint), "Sources.source0.Weight", pair.Item2);
                Curve(pair.Item1, "MainViewerRoot/WorldPosition", typeof(VRCParentConstraint), "Sources.source1.Weight", 1 - pair.Item2);
            }
            var chest = State(constraint, "OnChest", chestClip, 200); var hand = State(constraint, "OnHand", handClip, 500); constraint.defaultState = chest;
            foreach (var transition in new[] { ImageGalleryAnimator.Transition(chest, hand, ImageGalleryAnimator.Hand, AnimatorConditionMode.If),
                ImageGalleryAnimator.Transition(hand, chest, ImageGalleryAnimator.Hand, AnimatorConditionMode.IfNot) })
            { transition.duration = .2f; transition.hasFixedDuration = true; transition.interruptionSource = TransitionInterruptionSource.SourceThenDestination; }
            var resize = Layer("Resize");
            var tree = new BlendTree { name = "ImageGallery_Resize", blendType = BlendTreeType.Simple1D,
                blendParameter = ImageGalleryAnimator.Resize, useAutomaticThresholds = false };
            AssetDatabase.AddObjectToAsset(tree, ctrl);
            var main = prefab.transform.Find(ImageGalleryGenerator.MainViewerPath);
            for (int endpoint = 0; endpoint < 2; endpoint++)
            {
                float factor = endpoint == 0 ? .1f : 1f;
                var clip = Clip(endpoint == 0 ? "ResizeSmall" : "ResizeLarge");
                foreach (string path in new[] { ImageGalleryGenerator.MainViewerPath, ImageGalleryAnimator.LeftControl, ImageGalleryAnimator.RightControl })
                {
                    var target = prefab.transform.Find(path);
                    if (target == null) throw new InvalidOperationException("Missing template resize target: " + path);
                    for (int axis = 0; axis < 3; axis++)
                        Curve(clip, path, typeof(Transform), "m_LocalScale." + "xyz"[axis], target.localScale[axis] * factor);
                    if (path == ImageGalleryGenerator.MainViewerPath) continue;
                    var position = SidePosition(main, target, path, factor);
                    for (int axis = 0; axis < 3; axis++) Curve(clip, path, typeof(Transform), "m_LocalPosition." + "xyz"[axis], position[axis]);
                }
                tree.AddChild(clip, endpoint);
            }
            var resizing = resize.AddState("Resize", new Vector3(250, 100)); resizing.motion = tree; resizing.writeDefaultValues = false; resize.defaultState = resizing;
            var layers = ctrl.layers; foreach (var layer in layers) layer.defaultWeight = 1; ctrl.layers = layers;
            EditorUtility.SetDirty(ctrl); AssetDatabase.SaveAssets();
            Debug.Log("ImageGallery animator template authored: " + ImageGalleryAnimator.TemplatePath);
        }

        private static Vector3 SidePosition(Transform main, Transform target, string path, float factor)
        {
            // Add a little breathing room to the prefab's original near-touching layout.
            float direction = path == ImageGalleryAnimator.LeftControl ? -1 : 1;
            var offset = main.TransformVector(Vector3.right * main.GetComponent<MeshFilter>().sharedMesh.bounds.size.x * .025f * direction);
            return target.parent.InverseTransformPoint(main.position + (target.position + offset - main.position) * factor);
        }

        public static void UpdateArrowSpacing()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker"))
                throw new InvalidOperationException("Template authoring requires the isolated validation project.");
            var prefab = ImageGalleryAssets.Template();
            var main = prefab.transform.Find(ImageGalleryGenerator.MainViewerPath);
            string folder = Path.GetDirectoryName(ImageGalleryAnimator.TemplatePath).Replace('\\', '/');
            for (int endpoint = 0; endpoint < 2; endpoint++)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(folder + (endpoint == 0 ? "/ResizeSmall.anim" : "/ResizeLarge.anim"));
                foreach (string path in new[] { ImageGalleryAnimator.LeftControl, ImageGalleryAnimator.RightControl })
                {
                    var position = SidePosition(main, prefab.transform.Find(path), path, endpoint == 0 ? .1f : 1f);
                    for (int axis = 0; axis < 3; axis++)
                        AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), "m_LocalPosition." + "xyz"[axis]), AnimationCurve.Constant(0, 1, position[axis]));
                }
                EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
