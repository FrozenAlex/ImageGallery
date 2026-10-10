#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using VRC.SDK3.Avatars.Components;
using VRC.SDKBase;

namespace ImageGalleryTools
{
    internal static class ImageGalleryAnimator
    {
        internal const string BoneRoot = "MainViewerRoot/MainViewerArmature/Bone1/Bone2/";
        internal const string LeftBone = BoneRoot + "Bone3.L";
        internal const string RightBone = BoneRoot + "Bone3.R";
        internal const string LeftControl = LeftBone + "/Bone3.L.001";
        internal const string RightControl = RightBone + "/Bone3.R.001";
        internal const string LeftRenderer = LeftControl + "/Triangle/default";
        internal const string RightRenderer = RightControl + "/Triangle/default";
        internal const string Index = "ImageGallery_ImageIndex", Hidden = "ImageGallery_Hidden", Grid = "ImageGallery_Grid";
        internal const string Hand = "ImageGallery_Hand", Resize = "ImageGallery_Resize";
        internal const string Next = "ImageGallery_Next", Prev = "ImageGallery_Prev", Contacts = "ImageGallery_Contacts";
        internal static string TemplatePath => ImageGalleryAssets.ToolFolder + "/Resources/Animator/ImageGalleryTemplate.controller";
        internal static void ValidateTemplate(GameObject prefab, ImageGalleryBuildOptions options)
        {
            var template = AssetDatabase.LoadAssetAtPath<AnimatorController>(TemplatePath);
            if (template == null) throw new InvalidDataException("Resources/Animator/ImageGalleryTemplate.controller is missing. Reimport ImageGallery.");
            foreach (string name in new[] { "PhotoIndex", "Grid", "Hide", "Resize", "Constraint to head or chest" })
                if (!template.layers.Any(l => l.name == name)) throw new InvalidDataException("Animator template is missing layer: " + name);
            var constraint = prefab.transform.Find("MainViewerRoot/WorldPosition")?.GetComponent<VRC.SDK3.Dynamics.Constraint.Components.VRCParentConstraint>();
            if (constraint == null || constraint.Sources.Count < 2 || constraint.Sources[0].SourceTransform == null || constraint.Sources[1].SourceTransform == null)
                throw new InvalidDataException("The template needs chest and hand sources on MainViewerRoot/WorldPosition.");
            if (!options.AddSideContacts) return;
            foreach (string path in new[] { LeftRenderer, RightRenderer })
            {
                var target = prefab.transform.Find(path);
                if (target == null || target.GetComponent<MeshRenderer>() == null || target.GetComponent<VRC.SDK3.Dynamics.Contact.Components.VRCContactReceiver>() == null)
                    throw new InvalidDataException("The template needs a side mesh and contact receiver at " + path);
            }
        }

        internal static AnimatorController Create(string output, string name, List<Material> materials, ImageGalleryBuildOptions options)
        {
            Directory.CreateDirectory(output);
            AssetDatabase.Refresh();
            string path = output + "/" + name + "_Controller.controller";
            if (!AssetDatabase.CopyAsset(TemplatePath, path)) throw new IOException("Could not copy the animator template.");
            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            // Copy external motions/masks as well as the controller's already-copied subassets.
            var dependencies = EditorUtility.CollectDependencies(new UnityEngine.Object[] { ctrl });
            var replacements = new Dictionary<UnityEngine.Object, UnityEngine.Object>();
            foreach (var source in dependencies.Where(o => o is Motion || o is AvatarMask).Distinct())
            {
                if (AssetDatabase.GetAssetPath(source) == path) continue;
                var copy = UnityEngine.Object.Instantiate(source);
                copy.name = source.name;
                string target = AssetDatabase.GenerateUniqueAssetPath(output + "/" + ImageGalleryAssets.SafeName(source.name) + (copy is AnimationClip ? ".anim" : ".asset"));
                AssetDatabase.CreateAsset(copy, target);
                replacements[source] = copy;
            }
            foreach (var obj in AssetDatabase.LoadAllAssetsAtPath(path).Concat(replacements.Values))
            {
                var serialized = new SerializedObject(obj);
                var iterator = serialized.GetIterator();
                while (iterator.Next(true))
                    if (iterator.propertyType == SerializedPropertyType.ObjectReference && iterator.objectReferenceValue != null && replacements.TryGetValue(iterator.objectReferenceValue, out var replacement))
                        iterator.objectReferenceValue = replacement;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            if (!options.AddGrid)
            {
                ctrl.RemoveLayer(Array.FindIndex(ctrl.layers, l => l.name == "Grid"));
                int parameter = Array.FindIndex(ctrl.parameters, p => p.name == Grid);
                if (parameter >= 0) ctrl.RemoveParameter(parameter);
            }
            if (options.NoHandConstraint)
            {
                ctrl.RemoveLayer(Array.FindIndex(ctrl.layers, l => l.name == "Constraint to head or chest"));
                int parameter = Array.FindIndex(ctrl.parameters, p => p.name == Hand);
                if (parameter >= 0) ctrl.RemoveParameter(parameter);
            }
            if (!options.AddSideContacts)
                foreach (var clip in ctrl.animationClips.Distinct())
                    foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                        if (binding.path.StartsWith(LeftBone, StringComparison.Ordinal) || binding.path.StartsWith(RightBone, StringComparison.Ordinal))
                            AnimationUtility.SetEditorCurve(clip, binding, null);

            var sm = ctrl.layers.First(l => l.name == "PhotoIndex").stateMachine;
            foreach (var state in sm.states.ToArray()) sm.RemoveState(state.state);
            foreach (var transition in sm.anyStateTransitions.ToArray()) sm.RemoveAnyStateTransition(transition);
            var idle = sm.AddState("Idle", new Vector3(250, 0)); sm.defaultState = idle;
            for (int i = 0; i < materials.Count; i++)
            {
                var clip = new AnimationClip { name = name + "_P_" + i.ToString("000") };
                MaterialCurve(clip, ImageGalleryGenerator.MainViewerPath, materials[i]);
                if (options.AddSideContacts)
                {
                    MaterialCurve(clip, LeftRenderer, materials[(i + materials.Count - 1) % materials.Count]);
                    MaterialCurve(clip, RightRenderer, materials[(i + 1) % materials.Count]);
                }
                AssetDatabase.CreateAsset(clip, output + "/" + clip.name + ".anim");
                var state = sm.AddState("P_" + i.ToString("000"), new Vector3(500 + (i / 16) * 230, (i % 16) * 60));
                state.motion = clip; state.writeDefaultValues = false;
                var transition = sm.AddAnyStateTransition(state);
                Configure(transition); transition.AddCondition(AnimatorConditionMode.Equals, i + 1, Index);
            }
            if (options.AddSideContacts) AddNavigation(ctrl, materials.Count);
            var layers = ctrl.layers;
            for (int i = 0; i < layers.Length; i++) layers[i].defaultWeight = 1;
            ctrl.layers = layers;
            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }
        internal static void MaterialCurve(AnimationClip clip, string path, Material material) =>
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve(path, typeof(MeshRenderer), "m_Materials.Array.data[0]"),
                new[] { new ObjectReferenceKeyframe { time = 0, value = material } });
        internal static void Configure(AnimatorStateTransition transition)
        { transition.duration = 0; transition.hasExitTime = false; transition.canTransitionToSelf = false; }
        internal static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to, string parameter, AnimatorConditionMode condition, float value = 0)
        {
            var transition = from.AddTransition(to); Configure(transition);
            transition.AddCondition(condition, value, parameter); return transition;
        }
        private static void AddNavigation(AnimatorController ctrl, int count)
        {
            ctrl.AddParameter(Next, AnimatorControllerParameterType.Bool);
            ctrl.AddParameter(Prev, AnimatorControllerParameterType.Bool);
            // True when the owner turned the arrow contacts off from the Settings menu.
            ctrl.AddParameter(Contacts, AnimatorControllerParameterType.Bool);
            if (count <= 1) return;
            if (!ctrl.parameters.Any(p => p.name == "IsLocal")) ctrl.AddParameter("IsLocal", AnimatorControllerParameterType.Bool);
            ctrl.AddLayer("Next Previous Controls");
            var sm = ctrl.layers.Last().stateMachine;
            var wait = sm.AddState("Wait for release", new Vector3(250, 0));
            var ready = sm.AddState("Ready", new Vector3(250, 110));
            wait.writeDefaultValues = ready.writeDefaultValues = false;
            sm.defaultState = wait;
            var arm = Transition(wait, ready, Next, AnimatorConditionMode.IfNot);
            arm.AddCondition(AnimatorConditionMode.IfNot, 0, Prev);
            arm.AddCondition(AnimatorConditionMode.If, 0, "IsLocal");
            arm.AddCondition(AnimatorConditionMode.Greater, 0, Index);
            arm.AddCondition(AnimatorConditionMode.IfNot, 0, Hidden);
            arm.AddCondition(AnimatorConditionMode.IfNot, 0, Contacts);
            var both = Transition(ready, wait, Next, AnimatorConditionMode.If);
            both.AddCondition(AnimatorConditionMode.If, 0, Prev);
            Transition(ready, wait, Hidden, AnimatorConditionMode.If);
            Transition(ready, wait, Contacts, AnimatorConditionMode.If);
            Transition(ready, wait, Index, AnimatorConditionMode.Equals, 0);
            Transition(ready, wait, "IsLocal", AnimatorConditionMode.IfNot);
            void Step(string label, string input, string opposite, AnimatorConditionMode range, int boundary, VRC_AvatarParameterDriver.ChangeType operation, float value, int row)
            {
                var state = sm.AddState(label, new Vector3(520, row * 90)); state.writeDefaultValues = false;
                var driver = state.AddStateMachineBehaviour<VRCAvatarParameterDriver>();
                driver.localOnly = true;
                driver.parameters = new List<VRC_AvatarParameterDriver.Parameter>
                { new VRC_AvatarParameterDriver.Parameter { name = Index, type = operation, value = value } };
                var transition = Transition(ready, state, input, AnimatorConditionMode.If);
                transition.AddCondition(AnimatorConditionMode.IfNot, 0, opposite);
                transition.AddCondition(range, boundary, Index);
                // Empty driver states have no reliable motion exit time. Return on the next
                // evaluation regardless of ownership, then require both receivers to release.
                Transition(state, wait, "IsLocal", AnimatorConditionMode.If);
                Transition(state, wait, "IsLocal", AnimatorConditionMode.IfNot);
            }
            Step("Next", Next, Prev, AnimatorConditionMode.Less, count, VRC_AvatarParameterDriver.ChangeType.Add, 1, 0);
            Step("Wrap to first", Next, Prev, AnimatorConditionMode.Equals, count, VRC_AvatarParameterDriver.ChangeType.Set, 1, 1);
            Step("Previous", Prev, Next, AnimatorConditionMode.Greater, 1, VRC_AvatarParameterDriver.ChangeType.Add, -1, 2);
            Step("Wrap to last", Prev, Next, AnimatorConditionMode.Equals, 1, VRC_AvatarParameterDriver.ChangeType.Set, count, 3);
        }
    }
}
#endif
