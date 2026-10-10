# Development validation

This folder is optional development tooling. Exclude the entire `Tests` folder and its adjacent `Tests.meta` when exporting a release package. Keep `Editor` nested here so Unity compiles these scripts as editor-only code.

`ImageGalleryTools.ImageGalleryValidation.Run` is an explicit Unity batch entry point for an isolated test project. It requires an `ImageGalleryValidationProject.marker` file at that project's root and refuses to run in the interactive editor. It creates fixtures under `Assets/ImageGalleryValidation` and writes `ImageGallery-validation-results.txt`. Checks cover packing, layout, manifests, SDK thresholds, generated prefabs, positioning previews, resize/visibility clips, menu ranges, limits, placement, Undo, and Modular Avatar parameter isolation. Never run it against a production project.

`ImageGalleryTools.ImageGalleryUiValidation.Run` uses the same isolated-project guard to exercise all three tabs in all six languages at minimum and larger window sizes. It checks Unity's actual IMGUI layout caches, wrapped completion messages, and tab clicks, reporting results in `ImageGallery-ui-results.txt`.

The integration suite includes 1, 2, 8, 9 and 255 images, rejection at 256, Unicode/duplicate filename labels, preserved MA Menu Installer settings, editable template immutability, direct visibility/grid transitions, navigation holds/wraparound/simultaneous touches, hand source weights, PC/Android dependency selection, PhysBone removal, and source-material immutability with available shaders. `ImageGalleryTools.ImageGalleryValidation.RunFeatures` runs the focused feature subset and writes `ImageGallery-feature-results.txt`.

Navigation tests evaluate the real AnimatorController in a PlayableGraph. Since SDK parameter drivers run in VRChat, the harness applies their documented Set/Add effects on observed state entry. A two-player VRChat test is still required to confirm live contact interaction and synchronization. UI checks observe the actual toggle rectangles and require left alignment (box before label) and nonempty tooltips for all Step 1/2 checkboxes in all six languages.

`ImageGalleryTools.ImageGalleryTemplateAuthoring.Create` is a guarded development bootstrap used to author the shipped Resources/Animator assets. It refuses to overwrite an existing template and is not a Tools menu item. End users edit the shipped assets directly.

`ImageGalleryTools.ImageGalleryLayoutValidation.Run` uses the same isolated-project guard and writes `ImageGallery-layout-results.txt`. It checks atlas-path warning boundaries and compares the installed image/arrow pose with actual animator playback at 10%, 33% and 100%, including proportional arrow sizing, a small gap, removed controls and template immutability.

Resize regression checks also process two galleries through Modular Avatar, verify that their render branches are excluded from PhysBone simulation, and play the merged FX controller to check bone movement and scale. Performance checks compare gallery-only, projected whole-avatar and installed contributions, including shared texture deduplication. UI validation checks contribution labels in all six languages. Folder checks cover the shortened defaults and migration of remembered default output locations while preserving custom locations.

Before release, verify actual Android build-only results and size-limit failures with a valid scene avatar, Android Build Support and SDK prerequisites. Also verify hand placement, PhysBone behavior and transparent sorting in VRChat. Scripted estimates and editor playback do not certify these live-avatar behaviors.
