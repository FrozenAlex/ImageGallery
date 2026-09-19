# ImageGallery

Build an avatar image gallery in **Tools > ImageGallery**. The three tabs keep their state while you work. Step 0 is optional: local PNG and JPEG folders work too.

## Install

Keep the complete ImageGallery folder anywhere under Assets, including its .meta files. You can rename or move the folder; defaults, resource lookup, and atlas discovery follow its location. Requires Unity 2022.3, the VRChat Avatars SDK (validated with 3.10.5), and Modular Avatar (1.18.7 with NDMF 1.14.8). No Python installation or VRCFury is required.

The repository lives in this folder. Keep its hidden .git directory when moving it if you want to retain version history. Editor scripts are in Editor; the mesh, template, compute shader, and icons are in Resources. The template is an input to the tool: use Step 2 to create your gallery.

## Step 0. Import images from VRC (optional)

Sign in through **VRChat SDK > Show Control Panel > Authentication**. ImageGallery reuses that SDK session. Choose Prints, Gallery photos, or both, load images, select what you want, and download them.

Downloads default to ImageGallery/Step 0. VRCImageDownloads, organized by account into prints/photos folders. Existing nonempty PNGs are skipped. Downloaded images are ignored by Git. Cancelling preserves completed downloads. A successful download prepares Step 1 without switching tabs.

## Step 1. Pack images on atlas

Choose an image folder, export folder, atlas size, and images per atlas. The preview shows the cell layout and unused cells in the final atlas. For example, 4096 with 16 images gives each image a 1024 × 1024 cell. Images retain their proportions.

Defaults are 2048 pixels, four images per atlas, transparent padding, standard texture compression, and subfolders included. Advanced Settings contains sorting, padding, border removal, subfolder scope, and compression. Crunch is not supported.

The texture-memory estimate uses desktop import formats and the installed VRChat SDK rating thresholds. It describes the generated atlas textures, not your whole avatar. Lowering resolution or using standard compression reduces memory.

Exports default to `Step 1. Generated Atlas/Image Atlases` inside the tool folder. When signed in, your display name is included in the suggested name. You can edit it; repeated builds use new folders. Custom exports can go anywhere under Assets. Each export contains PNG atlases and a versioned manifest with layout, import settings, owner, and creation time. Old development exports must be rebuilt.

Packing uses a compute shader when available and a CPU fallback otherwise. Cancelling does not publish an incomplete atlas set. Original images are unchanged. Remove white print border uses the standard VRCX print crop for 2048 × 1440 prints and conservative border detection for other sizes; attribution is in ThirdPartyNotices.

## Step 2. Pack atlas on your avatar

Select an export using its full-atlas preview and metadata. Optionally drag your avatar into the Avatar field. A scene avatar receives the gallery directly. An avatar prefab asset creates a scene instance; its source prefab stays unchanged. With no avatar selected, the tool creates a standalone gallery to attach yourself. Scene placement supports Undo.

Optional Settings contains:

- **Add grid view:** off by default. Each atlas adds one mesh and one active material slot when the grid is shown.
- **Menu owner:** defaults to the owner saved with the export. The menu reads Bob's Images, or My Images when empty.
- **Do not armature link/bone proxy to chest:** off by default. Enabling it removes the chest proxy on MainViewerRoot/DefaultPosition. Existing constraints remain; arrange the anchor's attachment and position yourself.

Builds are saved under `Step 2. Generated Prefabs` inside the tool folder. All three default step folders follow the ImageGallery tool folder if it is relocated. Atlas discovery searches the tool folder and includes explicitly selected custom exports. Downloads and generated outputs, including their folder metadata, are ignored by Git. The generated root uses the atlas folder's name. Position that object if the gallery is out of view.

Step 2 also fills the template's EditorOnly positioning helper with the first image at the viewer's initial 33% size. Use this visible preview to position the gallery in the editor. The helper is removed during the avatar build; the actual viewer still starts hidden.

## In VRChat

The viewer starts hidden, including when animations are not running. Select an image to reveal it; select the same image again to turn it off. Hide Images is a toggle: enable it to hide the viewer, then disable it to show the selected image again. It uses the synced ImageGallery_Hidden parameter without clearing ImageGallery_ImageIndex. Selecting another image while hidden updates the selection but keeps the viewer hidden until Hide Images is disabled. With no image selected (index zero), the viewer stays hidden. Image menus use ranges such as 1–8 and 9–16. A gallery supports up to 255 images; split larger collections into separate atlas sets. Modular Avatar isolates each gallery's parameters, allowing multiple galleries on one avatar. Rebuild existing galleries in Step 2 to use the reversible Hide Images toggle.

Resize scales the regular mesh between 10% and 100% of its authored size, initially 33%. It uses ImageGallery_Resize and does not require a skinned mesh or blendshapes. Experimental radial image selection is deferred.

## Editor language

English, Japanese, Russian, Korean, Simplified Chinese, and Traditional Chinese are supported. The language selector shares Modular Avatar/NDMF preferences and updates labels and progress immediately.

## Development validation

ImageGalleryValidation.Run is an explicit Unity batch entry point for an isolated test project. It requires an ImageGalleryValidationProject.marker file at that project's root and refuses to run in the interactive editor. It creates fixtures under Assets/ImageGalleryValidation and writes ImageGallery-validation-results.txt. Checks cover packing, layout, manifests, SDK thresholds, generated prefabs, resize/visibility clips, menu ranges, limits, placement, Undo, and Modular Avatar parameter isolation. Never run it against a production project.

ImageGalleryUiValidation.Run uses the same isolated-project guard to exercise all three tabs in all six languages at minimum and larger window sizes. It inspects Unity's actual IMGUI layout caches for visible panel areas and controls and reports GUI errors in ImageGallery-ui-results.txt.
