# Development validation

This folder is optional development tooling. Exclude the entire `Tests` folder and its adjacent `Tests.meta` when exporting a release package. Keep `Editor` nested here so Unity compiles these scripts as editor-only code.

`ImageGalleryTools.ImageGalleryValidation.Run` is an explicit Unity batch entry point for an isolated test project. It requires an `ImageGalleryValidationProject.marker` file at that project's root and refuses to run in the interactive editor. It creates fixtures under `Assets/ImageGalleryValidation` and writes `ImageGallery-validation-results.txt`. Checks cover packing, layout, manifests, SDK thresholds, generated prefabs, positioning previews, resize/visibility clips, menu ranges, limits, placement, Undo, and Modular Avatar parameter isolation. Never run it against a production project.

`ImageGalleryTools.ImageGalleryUiValidation.Run` uses the same isolated-project guard to exercise all three tabs in all six languages at minimum and larger window sizes. It checks Unity's actual IMGUI layout caches, wrapped completion messages, and tab clicks, reporting results in `ImageGallery-ui-results.txt`.
