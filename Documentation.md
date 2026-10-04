# ImageGallery

Create an image gallery for your VRChat avatar through **Tools > ImageGallery**.

Requires **Unity 2022.3**, the **VRChat Avatars SDK**, and **Modular Avatar**.

## Step 0. Import images from VRC — optional

Already have PNG or JPEG images? Start at **Step 1**.

1. Sign in through **VRChat SDK > Show Control Panel > Authentication**. ImageGallery uses that login.
2. Choose **Prints**, **Gallery photos**, or both, then click **Load images**.
3. Select the images you want and click **Download selected**.

Downloads are organized by account in `Step 0. VRCImgDL`. Already downloaded images are skipped. Cancelling keeps completed downloads.

When downloading finishes, Step 1 is prepared for you. Switch tabs when you're ready.

## Step 1. Pack images on atlas

Choose your image folder, output folder, atlas size, and images per atlas, then click **Build Atlases**.

The grid preview shows the image cells and any unused space. For example, a 4096-pixel atlas with 16 images gives each image a 1024 × 1024 cell. Images keep their proportions.

Defaults are 2048 pixels, four images per atlas, and sorting by **Date modified**, oldest first. **Advanced Settings** includes sorting, subfolders, padding, white-border removal, and compression.

The image folder can be anywhere on your computer. Generated atlas output must be inside the Unity project's `Assets` folder. The suggested export name is your sanitized SDK username, with `Image Atlases` as the fallback. Repeated exports receive a suffix.

The image count updates after scanning. More than 255 images blocks generation; reduce the selection or split the folder. Step 1's texture estimate covers atlas textures only. Step 2 includes the gallery's components and materials.

Exports go into `Step 1. Gen. Atlas`. You can edit the suggested folder name. Repeated builds create separate folders. A completed export is selected in Step 2.

## Step 2. Pack atlas on your avatar

Select your atlas export and click **Build ImageGallery**. Each gallery supports up to **255 images**.

**Menu name (optional)** lets you choose the menu's full name. It defaults to your SDK display name, or the name saved with the atlas export. When empty, the avatar menu uses **Gallery**. The automatically selected atlas is shown above these settings; **Use another atlas folder…** selects a different manifest.

- **Avatar selected:** the gallery is attached to it. Selecting a prefab asset creates an avatar instance in the scene.
- **Avatar left empty:** a dialog names the new gallery. Drag it from the Hierarchy onto your avatar's root GameObject.

Use the visible first-image preview to position the gallery. This preview is removed when you build the avatar; the actual viewer starts hidden. Scene placement supports Undo.

**Optional Settings:**

- **Grid View — shows all images together:** off by default. Adds one mesh and one material slot per atlas. SDK counts include hidden meshes.
- **Chest attachment opt-out:** disables the automatic chest attachment. You'll need to arrange the gallery's attachment and position yourself.
- **Remove viewer PhysBone:** off by default. Removes only the PhysBone component on `MainViewerRoot/MainViewerArmature/Bone1`.
- **Image menu labels:** Numbers by default, or Filenames without extensions. Labels preserve Unicode, omit control characters, and fit 32 text elements including duplicate suffixes. Parameter names remain independent of labels.

**Next / Previous Controls** is enabled by default, outside Optional Settings. The right arrow advances and the left goes back, wrapping at either end. Each touch requires release before another step. Touching both arrows does nothing until both are released. A one-image gallery stays on that image. Arrows and receivers disappear when the viewer is hidden or no image is selected.

Contacts are evaluated locally on the owner while allowing self/other contacts with the prefab's authored collision tags. Only the resulting image index is synchronized. VRChat's interaction permissions and safety settings still apply. Each gallery's receiver parameters are private and local.

Generated prefabs are saved in `Step 2. Gen. Prefab`.

## In VRChat

- Select an image to show it. Select the same image again to turn it off.
- **Hide Images** hides the viewer without losing the selection. Turn it off to restore the selected image. Changing images while hidden keeps the viewer hidden.
- **Resize** adjusts the image from 10% to 100%, starting at 33%.
- **Hand Constraint** crossfades between chest and the authored right-hand position in 0.2 seconds. The authored hand bone proxy and constraint offsets are retained.

You can add multiple galleries to one avatar; their controls work independently.

Generated galleries keep the viewer PhysBone on its support bones, but exclude the image and both arrow branches from its simulation. This lets the resize animation move `Bone3.L.001` and `Bone3.R.001` toward the center without physics overwriting their positions. Existing generated galleries need rebuilding to receive this change. [PhysBone ignored-transform behavior](https://creators.vrchat.com/common-components/physbones/). Galleries also receive distinct sibling names during installation or avatar processing so duplicate instances have independent animation paths.

## Materials and platforms

Automatic uses lilToon when installed, otherwise Unlit. Black/white atlas backgrounds use opaque rendering; transparent backgrounds use transparent rendering. Transparent surfaces can overlap incorrectly and cost more overdraw.

You can also select Unlit, lilToon, Poiyomi Toon, Copy Material, or `VRChat/Mobile/Toon Lit`. lilToon and Poiyomi are optional: missing shaders are disabled. Poiyomi Toon is an explicit choice and does not change Automatic. Specialized Pro, fur, refraction, and grabpass materials are not supported.

Copy Material preserves supported appearance settings and rendering mode on a new material. It replaces the main image texture, tiling and offset; resets main-image scrolling/rotation and supported UV distortion; and never unlocks or changes the source. Standard locked Poiyomi Toon materials are restored into a copy through an optional reflection adapter and generated copies are optimized after setup. The installer has no compile-time dependency on Poiyomi/ThryEditor or lilToon. Other effects and additional texture layers retain their own appearance, so inspect the result before upload.

The collapsed **Platform support** section initially follows Unity's build target and remembers changes. PC, Quest, and Both create new assets without changing previous galleries or atlas manifests. Both creates one prefab with shared geometry/menu parameters and separate material/controller variants. The NDMF resolving pass selects the build target before Modular Avatar and removes the authoring component, excluding the unused variant from the built avatar.

Quest always uses opaque Mobile Toon Lit. Separate Android atlas PNGs flatten transparency on black (or optional white), use ASTC 6×6, and default to a 1024-pixel maximum. UV insets use the generated texture dimensions. PC source atlas assets are preserved.

## Estimated performance and Android verification

Performance estimates display each numeric total followed by the gallery contribution, such as `12345 (+240)`. Whole-avatar contributions compare the avatar with and without the selected gallery; shared textures are deduplicated. Gallery-only contributions equal the gallery totals. Bounds and boolean flags have no additive value. Verified SDK results remain measured totals without an unverified contribution. Existing exports stay in their original folders; new output uses the shortened step-folder names.

Step 2 shows native SDK rank icons and metric ratings, sorted worst first. **Gallery only** measures the prospective gallery; selecting an avatar shows a **Whole-avatar estimate**. These are marked partial because Modular Avatar and other build plugins can change the result. Hidden components count toward SDK ranks; EditorOnly placement helpers do not. Cost details show optional meshes/contacts, atlas dimensions, shader passes, material assets and synchronized parameter bits without assigning invented ranks to them.

Texture estimates deduplicate shared textures and include copied-material textures and menu icons. They are estimates, not measurements of the final compressed avatar download. Thresholds come from the installed SDK and differ between PC and Android.

Android upload limits are **10 MB compressed download** and **40 MB uncompressed bundle**. These are separate from texture-memory ranks. After installation, expand Platform support and use **Verify Android avatar** with Android active and a scene avatar selected. Open the VRChat SDK Builder panel first. This uses the SDK build-only API, never uploads, and reports measured bundle sizes and processed-avatar statistics. A failed/incomplete build cannot produce verified results; avatar or relevant option changes invalidate previous verification.

Reference: [VRChat contacts](https://creators.vrchat.com/common-components/contacts/), [performance ranks](https://creators.vrchat.com/avatars/avatar-performance-ranking-system/), [upload size limits](https://creators.vrchat.com/avatars/avatar-size-limits/).

## Editing the animator template

Edit `Resources/Animator/ImageGalleryTemplate.controller` and its clips directly. There is no Tools command to generate this template. Generation deep-copies the controller, masks, blend trees and motions, leaving template edits intact.

Static editable layers are **Grid**, **Hide**, **Resize**, and **Constraint to head or chest**. Keep their names and parameters. Grid and Hide use direct state transitions. Hide must honor both index zero and the independent Hidden bool. Resize blends from 10% to 100%; its side-preview scale/position bindings target `Bone3.L.001` and `Bone3.R.001` and are removed when controls are disabled. Keep its default motion as a 1D blend tree driven by `ImageGallery_Resize` (or a fixed clip). Generation samples these editable curves at the initial 33% setting so the scene image, arrows, contact volumes and small gap match animator playback immediately. The shipped arrow gap is about 3% of the slide width and scales with it. The Hand layer keys both `Sources.source0.Weight` and `Sources.source1.Weight` on the VRC Parent Constraint at `MainViewerRoot/WorldPosition` (chest 1/0, hand 0/1).

**PhotoIndex** is generator-owned: its per-image material clips and zero-duration, non-self Any State transitions are rebuilt. **Next Previous Controls** is also generator-owned and handles owner-only navigation and release gating. Preserve `ImageGallery_ImageIndex`, `ImageGallery_Hidden`, `ImageGallery_Grid`, `ImageGallery_Resize` and `ImageGallery_Hand`; do not derive these names from filenames.

The prefab's MA Menu Installer and target menu are preserved. A missing installer is an error. Other dynamic MA components are generated. The updated hand proxy, world-fix setup and constraint offsets remain authored in the prefab.

## Language

Use the language selector at the top of the window. English, Japanese, Russian, Korean, Simplified Chinese, and Traditional Chinese are supported.
