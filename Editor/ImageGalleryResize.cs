#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using nadena.dev.modular_avatar.core;
using VRC.SDK3.Dynamics.PhysBone.Components;
namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        internal const float DefaultScale = .33f;
        internal const float DefaultResize = (DefaultScale - .1f) / .9f;
        internal static void BuildResizeControl(GameObject root, AnimatorController controller, string generatedRoot, string instanceName)
        {
            ConfigureResizePhysics(root);
            ApplyInitialResize(root, controller);
            var parameters = root.GetComponent<ModularAvatarParameters>();
            parameters.parameters.Add(new ParameterConfig { nameOrPrefix = ImageGalleryAnimator.Resize, internalParameter = true,
                syncType = ParameterSyncType.Float, localOnly = false, saved = false, defaultValue = DefaultResize, hasExplicitDefaultValue = true });
            BindTemplateMenuParameter(root, "Setting/Resize", ImageGalleryAnimator.Resize, radial: true);
        }

        internal static void ConfigureResizePhysics(GameObject root)
        {
            var bone = root.transform.Find("MainViewerRoot/MainViewerArmature/Bone1")?.GetComponent<VRCPhysBone>();
            if (bone == null) return;
            // The support bones still provide spring motion. Keep the visible branches rigid
            // relative to Bone2, so PhysBone simulation cannot overwrite their resize animation.
            var ignored = bone.ignoreTransforms == null ? new System.Collections.Generic.List<Transform>() : bone.ignoreTransforms.ToList();
            foreach (string path in new[] { ImageGalleryAnimator.BoneRoot + "MainViewer", ImageGalleryAnimator.LeftBone, ImageGalleryAnimator.RightBone })
            {
                var branch = root.transform.Find(path);
                if (branch != null && !ignored.Contains(branch)) ignored.Add(branch);
            }
            bone.ignoreTransforms = ignored;
        }

        internal static void ApplyInitialResize(GameObject root, AnimatorController controller)
        {
            // Use the editable Resize motion for the scene pose too. Scaling only the image
            // leaves full-sized arrows and contact volumes until the animator first runs.
            var motion = controller.layers.First(l => l.name == "Resize").stateMachine.defaultState.motion;
            foreach (string path in new[] { MainViewerPath, ImageGalleryAnimator.LeftControl, ImageGalleryAnimator.RightControl })
            {
                var target = root.transform.Find(path);
                if (target == null) continue; // The optional controls may have been removed.
                target.localPosition = SampleResizeVector(motion, path, "m_LocalPosition", target.localPosition);
                target.localScale = SampleResizeVector(motion, path, "m_LocalScale", target.localScale);
            }
        }

        private static Vector3 SampleResizeVector(Motion motion, string path, string property, Vector3 fallback)
        {
            if (motion is AnimationClip clip)
            {
                for (int axis = 0; axis < 3; axis++)
                {
                    var binding = EditorCurveBinding.FloatCurve(path, typeof(Transform), property + "." + "xyz"[axis]);
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    if (curve != null) fallback[axis] = curve.Evaluate(0);
                }
                return fallback;
            }
            if (motion is BlendTree tree && tree.blendType == BlendTreeType.Simple1D && tree.blendParameter == ImageGalleryAnimator.Resize)
            {
                var children = tree.children.OrderBy(c => c.threshold).ToArray();
                if (children.Length == 0) return fallback;
                if (DefaultResize <= children[0].threshold)
                    return SampleResizeVector(children[0].motion, path, property, fallback);
                for (int i = 1; i < children.Length; i++)
                {
                    if (DefaultResize > children[i].threshold) continue;
                    return Vector3.Lerp(
                        SampleResizeVector(children[i - 1].motion, path, property, fallback),
                        SampleResizeVector(children[i].motion, path, property, fallback),
                        Mathf.InverseLerp(children[i - 1].threshold, children[i].threshold, DefaultResize));
                }
                return SampleResizeVector(children[children.Length - 1].motion, path, property, fallback);
            }
            throw new InvalidDataException("The Resize layer needs a clip or a 1D blend tree using ImageGallery_Resize.");
        }
    }
}
#endif
