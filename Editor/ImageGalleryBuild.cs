/*
 * ImageGallery — Generate viewer materials and animation controllers.
 *
 * Install the complete ImageGallery folder under Assets, including its .meta files.
 * Open Tools > ImageGallery to import images, build atlases, and add a gallery.
 * Editor-only tooling; no runtime scripts are added to your avatar.
 * Third-party attribution is retained in ThirdPartyNotices.
 */
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ImageGalleryTools
{
    public static partial class ImageGalleryGenerator
    {
        private const int ItemsPerPage = 8;
        internal const string MainViewerPath = "MainViewerRoot/MainViewerArmature/Bone1/Bone2/MainViewer/default";
        internal const string PositionPreviewPath = "MainViewerRoot/MainViewerArmature/Bone1/Bone2/this is just to help position and is EditorOnly tag. it will be deleted on build/default";
        private const string GridViewPath = "GridViewRoot/GridView";

        private static GameObject BuildCore(
            string manifestFolder, string instanceName, string generatedRoot, ImageGalleryBuildOptions options)
        {
            bool addGrid = options.AddGrid;
            // Resolve the template before creating any generated assets.
            var prefab = ImageGalleryAssets.Template();
            string projectRoot = Path.GetFullPath(Application.dataPath + "/..");

            var manifest = ManifestData.Read(manifestFolder);
            string pIndex = "ImageGallery_ImageIndex";
            string pHidden = "ImageGallery_Hidden";
            string pGrid = "ImageGallery_Grid";

            // --- textures ---
            var atlases = new List<Texture2D>();
            foreach (var a in manifest.atlases)
            {
                string p = manifestFolder.TrimEnd('/') + "/" + a.file;
                ConfigureTextureImport(p, manifest);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(p);
                if (t == null) throw new FileNotFoundException(ImageGalleryLocalization.F("Atlas not found: {0}", p).ToString());
                atlases.Add(t);
            }

            // --- entries (UVs inset 1.5 texels to avoid edge bleed) ---
            var entries = new List<PhotoEntry>();
            int idx = 0;
            for (int a = 0; a < manifest.atlases.Count; a++)
                foreach (var s in manifest.atlases[a].slots)
                {
                    if (string.IsNullOrEmpty(s.source)) continue;
                    var uv = ImageGalleryAtlasLayout.Uv(s.index, manifest);
                    var off = uv.position;
                    var scl = uv.size;
                    Vector2 inset = new Vector2(1.5f / atlases[a].width, 1.5f / atlases[a].height);
                    off += inset;
                    scl -= inset * 2f;

                    entries.Add(new PhotoEntry
                    {
                        photoIndex = idx++, atlasIndex = a, slotIndex = s.index,
                        sourceName = s.source, atlasTexture = atlases[a],
                        uvOffset = off, uvScale = scl,
                    });
                }
            if (entries.Count == 0) throw new InvalidDataException("No populated photo slots.");

            // --- materials (transparent shader so alpha = see-through) ---
            string matsFolder = generatedRoot + "/Materials";
            Directory.CreateDirectory(Path.Combine(projectRoot, matsFolder));
            var viewerMats = new List<Material>();
            Shader shader = Shader.Find("Unlit/Transparent")
                ?? Shader.Find("Sprites/Default")
                ?? Shader.Find("Unlit/Texture");
            foreach (var e in entries)
            {
                var m = new Material(shader) { name = $"{instanceName}_V_{e.photoIndex:000}" };
                m.mainTexture = e.atlasTexture;
                m.mainTextureScale = e.uvScale;
                m.mainTextureOffset = e.uvOffset;
                AssetDatabase.CreateAsset(m, $"{matsFolder}/{m.name}.mat");
                viewerMats.Add(m);
            }
            AssetDatabase.SaveAssets();

            // --- use the authored template hierarchy and attachment setup ---
            var root = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                root.name = instanceName;
                var rootMenu = root.GetComponent<nadena.dev.modular_avatar.core.ModularAvatarMenuItem>();
                rootMenu.label = string.IsNullOrWhiteSpace(options.OwnerDisplayName) ? "My Images" : options.OwnerDisplayName.Trim() + "'s Images";
                if (options.DetachFromChest)
                    UnityEngine.Object.DestroyImmediate(root.transform.Find("MainViewerRoot/DefaultPosition")
                        .GetComponent<nadena.dev.modular_avatar.core.ModularAvatarBoneProxy>());

                var viewerTf = root.transform.Find(MainViewerPath);
                if (viewerTf == null)
                    throw new InvalidDataException("Prefab has no MainViewerRoot/MainViewer.");

                var viewerRenderer = viewerTf.GetComponent<MeshRenderer>();
                Type viewerRendererType = typeof(MeshRenderer);
                viewerRenderer.sharedMaterial = viewerMats[0];
                viewerTf.gameObject.SetActive(false);

                GameObject gridGO = null;
                if (addGrid)
                {
                    var gridTf = root.transform.Find(GridViewPath);
                    if (gridTf == null)
                        throw new InvalidDataException(
                            "Prefab has no GridViewRoot/GridView. (Add one, or untick Add Grid View.)");
                    gridGO = gridTf.gameObject;

                    for (int i = gridTf.childCount - 1; i >= 0; i--)
                        if (gridTf.GetChild(i).name.StartsWith("AtlasCell_", StringComparison.Ordinal))
                            UnityEngine.Object.DestroyImmediate(gridTf.GetChild(i).gameObject);

                    gridGO.SetActive(false); // FX layer owns m_IsActive in-game

                    int cols = Mathf.CeilToInt(Mathf.Sqrt(manifest.atlases.Count));
                    int rows = Mathf.CeilToInt(manifest.atlases.Count / (float)cols);
                    const float cellSize = 1f;
                    float gap = 0.1f;
                    for (int a = 0; a < atlases.Count; a++)
                    {
                        var cell = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        cell.name = $"AtlasCell_{a:000}";
                        cell.transform.SetParent(gridTf, false);
                        UnityEngine.Object.DestroyImmediate(cell.GetComponent<Collider>());
                        var gm = new Material(shader) { name = $"{instanceName}_Grid_{a:000}" };
                        gm.mainTexture = atlases[a];
                        AssetDatabase.CreateAsset(gm, $"{matsFolder}/{gm.name}.mat");
                        cell.GetComponent<MeshRenderer>().sharedMaterial = gm;
                        cell.transform.localScale = Vector3.one * cellSize;
                        float x = (a % cols - (cols - 1) / 2f) * (cellSize + gap);
                        float y = -((a / cols) - (rows - 1) / 2f) * (cellSize + gap);
                        cell.transform.localPosition = new Vector3(x, y, 0f);
                    }
                }

                if (!addGrid)
                {
                    var gridRoot = root.transform.Find("GridViewRoot");
                    if (gridRoot != null) UnityEngine.Object.DestroyImmediate(gridRoot.gameObject);
                }

                // --- clips (bound to whatever renderer type MainViewer actually has) ---
                string clipsFolder = generatedRoot + "/Animations";
                Directory.CreateDirectory(Path.Combine(projectRoot, clipsFolder));

                var photoClips = new List<AnimationClip>();
                foreach (var e in entries)
                {
                    var c = new AnimationClip { name = $"{instanceName}_P_{e.photoIndex:000}" };
                    AnimationUtility.SetObjectReferenceCurve(c,
                        new EditorCurveBinding
                        {
                            path = MainViewerPath, type = viewerRendererType,
                            propertyName = "m_Materials.Array.data[0]",
                        },
                        new[] { new ObjectReferenceKeyframe { time = 0f, value = viewerMats[e.photoIndex] } });
                    AssetDatabase.CreateAsset(c, $"{clipsFolder}/{c.name}.anim");
                    photoClips.Add(c);
                }

                // --- controller ---
                string ctrlPath = $"{generatedRoot}/{instanceName}_Controller.controller";
                var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
                ctrl.AddParameter(pIndex, AnimatorControllerParameterType.Int);
                ctrl.AddParameter(pHidden, AnimatorControllerParameterType.Bool);
                if (addGrid) ctrl.AddParameter(pGrid, AnimatorControllerParameterType.Bool);

                // Layer 0: photo index
                var l0 = ctrl.layers[0];
                l0.name = "PhotoIndex";
                var sm0 = l0.stateMachine;
                var idle = sm0.AddState("Idle");
                sm0.defaultState = idle;
                for (int i = 0; i < entries.Count; i++)
                {
                    var st = sm0.AddState($"P_{i:000}");
                    st.motion = photoClips[i];
                    var t = sm0.AddAnyStateTransition(st);
                    t.AddCondition(AnimatorConditionMode.Equals, i + 1, pIndex);
                    t.duration = 0f; t.hasExitTime = false; t.canTransitionToSelf = false;
                }

                // Layer: grid on/off
                if (addGrid && gridGO != null)
                {
                    ctrl.AddLayer("Grid");
                    var smG = ctrl.layers[ctrl.layers.Length - 1].stateMachine;
                    var off = smG.AddState("Off");
                    smG.defaultState = off;
                    var offClip = new AnimationClip { name = instanceName + "_GridOff" };
                    offClip.SetCurve(GridViewPath, typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0f, 1f, 0f));
                    AssetDatabase.CreateAsset(offClip, clipsFolder + "/" + offClip.name + ".anim");
                    off.motion = offClip;

                    var onClip = new AnimationClip { name = $"{instanceName}_GridOn" };
                    onClip.SetCurve(GridViewPath, typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0f, 1f, 1f));
                    AssetDatabase.CreateAsset(onClip, $"{clipsFolder}/{onClip.name}.anim");
                    var on = smG.AddState("On");
                    on.motion = onClip;

                    var tOn = smG.AddAnyStateTransition(on);
                    tOn.AddCondition(AnimatorConditionMode.If, 0, pGrid);
                    tOn.duration = 0f; tOn.hasExitTime = false; tOn.canTransitionToSelf = false;
                    var tOff = smG.AddAnyStateTransition(off);
                    tOff.AddCondition(AnimatorConditionMode.IfNot, 0, pGrid);
                    tOff.duration = 0f; tOff.hasExitTime = false; tOff.canTransitionToSelf = false;
                }

                // Keep visibility separate from selection so Hide Images is reversible.
                {
                    ctrl.AddLayer("Hide");
                    var smH = ctrl.layers[ctrl.layers.Length - 1].stateMachine;
                    var shown = smH.AddState("Shown");
                    var shownClip = new AnimationClip { name = instanceName + "_ViewerShown" };
                    shownClip.SetCurve(MainViewerPath, typeof(GameObject), "m_IsActive", AnimationCurve.Constant(0f, 1f, 1f));
                    AssetDatabase.CreateAsset(shownClip, clipsFolder + "/" + shownClip.name + ".anim");
                    shown.motion = shownClip;

                    var hiddenClip = new AnimationClip { name = $"{instanceName}_ViewerHidden" };
                    hiddenClip.SetCurve(MainViewerPath, typeof(GameObject), "m_IsActive",
                        AnimationCurve.Constant(0f, 1f, 0f));
                    AssetDatabase.CreateAsset(hiddenClip, $"{clipsFolder}/{hiddenClip.name}.anim");
                    var hidden = smH.AddState("Hidden");
                    hidden.motion = hiddenClip;
                    smH.defaultState = hidden;

                    var tHide = smH.AddAnyStateTransition(hidden);
                    tHide.AddCondition(AnimatorConditionMode.Equals, 0, pIndex);
                    tHide.duration = 0f; tHide.hasExitTime = false; tHide.canTransitionToSelf = false;
                    var tHidden = smH.AddAnyStateTransition(hidden);
                    tHidden.AddCondition(AnimatorConditionMode.If, 0, pHidden);
                    tHidden.duration = 0f; tHidden.hasExitTime = false; tHidden.canTransitionToSelf = false;
                    var tShow = smH.AddAnyStateTransition(shown);
                    tShow.AddCondition(AnimatorConditionMode.Greater, 0, pIndex);
                    tShow.AddCondition(AnimatorConditionMode.IfNot, 0, pHidden);
                    tShow.duration = 0f; tShow.hasExitTime = false; tShow.canTransitionToSelf = false;
                }

                // ALL non-base layers must play at full weight
                var finalLayers = ctrl.layers;
                for (int i = 1; i < finalLayers.Length; i++)
                    finalLayers[i].defaultWeight = 1f;
                ctrl.layers = finalLayers;

                EditorUtility.SetDirty(ctrl);
                AssetDatabase.SaveAssets();

                BuildMAIntegration(root, ctrl, entries, generatedRoot, atlases,
                    instanceName, pIndex, pHidden, pGrid, addGrid);
                BuildResizeControl(root, ctrl, generatedRoot, instanceName);
                // The authored EditorOnly helper shows the initial image without revealing the runtime viewer.
                var preview = root.transform.Find(PositionPreviewPath);
                preview.GetComponent<MeshRenderer>().sharedMaterial = viewerMats[0];
                preview.GetComponent<MeshRenderer>().enabled = true;
                preview.localScale *= DefaultScale;
                preview.parent.gameObject.SetActive(true);
                preview.gameObject.SetActive(true);
                ApplyMenuIcons(root);
                AssetDatabase.SaveAssets();

                AssetDatabase.Refresh();
                return root;
            }
            catch { UnityEngine.Object.DestroyImmediate(root); throw; }
        }
    }
}
#endif
