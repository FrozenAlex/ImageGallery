#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ImageGalleryTools
{
    public static class ImageGalleryLayoutValidation
    {
        public static void Run()
        {
            if (!Application.isBatchMode || !File.Exists("ImageGalleryValidationProject.marker")) throw new InvalidOperationException("Isolated project required.");
            var checks = new List<string>();
            void Check(bool passed, string message)
            {
                if (!passed) throw new InvalidOperationException(message);
                checks.Add("PASS: " + message);
            }
            var root = UnityEngine.Object.Instantiate(ImageGalleryAssets.Template());
            var graph = PlayableGraph.Create("Initial resize validation");
            int result = 0;
            try
            {
                Check(ImageGalleryAssets.DownloadFolder.EndsWith("/Step 0. VRCImgDL") && ImageGalleryAssets.AtlasFolder.EndsWith("/Step 1. Gen. Atlas") && ImageGalleryAssets.BuildFolder.EndsWith("/Step 2. Gen. Prefab"), "Short generated output folder names");
                Check(ImageGalleryAssets.UpdatedOutputFolder(ImageGalleryAssets.ToolFolder + "/Step 1. Generated Atlas/User 2", "Step 1. Generated Atlas", ImageGalleryAssets.AtlasFolder) == ImageGalleryAssets.AtlasFolder + "/User 2", "Remembered default atlas output migrates to short folder");
                Check(ImageGalleryAssets.UpdatedOutputFolder("Assets/Custom Output", "Step 1. Generated Atlas", ImageGalleryAssets.AtlasFolder) == "Assets/Custom Output", "Custom output folder remains unchanged");
                foreach (string path in new[] { "", "Assets", "Assets/", Application.dataPath, "Assets/New Atlases", Path.Combine(Application.dataPath, "new/folder"), "Assets/../Assets/new" })
                    Check(!ImageGalleryAssets.IsOutsideAssets(path), "No outside-Assets warning: " + path);
                foreach (string path in new[] { "AssetsOther/atlas", "Assets/../../outside", Path.Combine(Path.GetDirectoryName(Application.dataPath), "Elsewhere") })
                    Check(ImageGalleryAssets.IsOutsideAssets(path), "Outside-Assets warning: " + path);

                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ImageGalleryAnimator.TemplatePath);
                var hash = AssetDatabase.GetAssetDependencyHash(ImageGalleryAnimator.TemplatePath);
                var paths = new[] { ImageGalleryGenerator.MainViewerPath, ImageGalleryAnimator.LeftControl, ImageGalleryAnimator.RightControl };
                var renderers = new[] { ImageGalleryGenerator.MainViewerPath, ImageGalleryAnimator.LeftRenderer, ImageGalleryAnimator.RightRenderer };
                var fullBounds = renderers.Select(p => root.transform.Find(p).GetComponent<Renderer>().bounds).ToArray();
                ImageGalleryGenerator.ConfigureResizePhysics(root);
                ImageGalleryGenerator.ApplyInitialResize(root, controller);
                var scales = paths.Select(p => root.transform.Find(p).localScale).ToArray();
                var positions = paths.Select(p => root.transform.Find(p).localPosition).ToArray();
                for (int i = 0; i < renderers.Length; i++)
                {
                    var bounds = root.transform.Find(renderers[i]).GetComponent<Renderer>().bounds;
                    Check(Vector3.Distance(bounds.size, fullBounds[i].size * ImageGalleryGenerator.DefaultScale) < .0001f,
                        "Initial image, arrow and contact branch scale is 33%: " + renderers[i]);
                }
                void CheckGap(string label)
                {
                    var bounds = renderers.Select(p => root.transform.Find(p).GetComponent<Renderer>().bounds).ToArray();
                    float leftGap = bounds[0].min.x - bounds[1].max.x;
                    float rightGap = bounds[2].min.x - bounds[0].max.x;
                    Check(leftGap > .02f * bounds[0].size.x && leftGap < .05f * bounds[0].size.x &&
                        rightGap > .02f * bounds[0].size.x && rightGap < .05f * bounds[0].size.x,
                        "Arrows have a small proportional gap beside the slide: " + label);
                    Debug.Log("LAYOUT " + label + " width=" + bounds[0].size.x + " arrowWidth=" + bounds[1].size.x + " gaps=" + leftGap + "," + rightGap);
                }
                CheckGap("installed pose");
                var animator = root.GetComponent<Animator>();
                if (animator == null) animator = root.AddComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = AnimatorControllerPlayable.Create(graph, controller);
                AnimationPlayableOutput.Create(graph, "Resize", animator).SetSourcePlayable(playable);
                graph.Play(); playable.SetInteger(ImageGalleryAnimator.Index, 1);
                for (int i = 0; i < 4; i++) graph.Evaluate(.1f);
                for (int i = 0; i < paths.Length; i++)
                {
                    var t = root.transform.Find(paths[i]);
                    Check(Vector3.Distance(t.localScale, scales[i]) < .0001f && Vector3.Distance(t.localPosition, positions[i]) < .0001f,
                        "Installed pose matches actual default animator playback: " + paths[i]);
                }
                foreach (float slider in new[] { 0f, ImageGalleryGenerator.DefaultResize, 1f })
                {
                    playable.SetFloat(ImageGalleryAnimator.Resize, slider);
                    for (int i = 0; i < 4; i++) graph.Evaluate(.1f);
                    float factor = Mathf.Lerp(.1f, 1, slider);
                    for (int i = 0; i < renderers.Length; i++)
                        Check(Vector3.Distance(root.transform.Find(renderers[i]).GetComponent<Renderer>().bounds.size, fullBounds[i].size * factor) < .0001f,
                            "Image and arrows resize proportionally at " + factor + ": " + renderers[i]);
                    CheckGap("resize " + factor);
                }
                graph.Destroy();
                UnityEngine.Object.DestroyImmediate(root.transform.Find(ImageGalleryAnimator.LeftBone).gameObject);
                UnityEngine.Object.DestroyImmediate(root.transform.Find(ImageGalleryAnimator.RightBone).gameObject);
                ImageGalleryGenerator.ApplyInitialResize(root, controller);
                Check(Mathf.Approximately(root.transform.Find(ImageGalleryGenerator.MainViewerPath).localScale.x, ImageGalleryGenerator.DefaultScale), "Initial resize supports removed controls");
                Check(hash == AssetDatabase.GetAssetDependencyHash(ImageGalleryAnimator.TemplatePath), "Resize template and clips remain unchanged");
            }
            catch (Exception e) { checks.Add("FAILED: " + e); Debug.LogException(e); result = 1; }
            finally
            {
                if (graph.IsValid()) graph.Destroy();
                UnityEngine.Object.DestroyImmediate(root);
                File.WriteAllLines("ImageGallery-layout-results.txt", checks);
                EditorApplication.Exit(result);
            }
        }
    }
}
#endif
