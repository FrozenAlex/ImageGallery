# ImageGallery

```
>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>
>>>
>>>   STEP -1.   OPEN THE TOOL:      Tools  >  ImageGallery
>>>
>>>   ^^^ the WHITE MENU BAR at the VERY TOP of the Unity window ^^^
>>>       (File  Edit  Assets  GameObject  Component  TOOLS ...)
>>>
>>>   THIS FILE IS ONLY THE MANUAL.  THE TOOL IS IN THAT MENU.
>>>
>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>>
```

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

The image folder can be anywhere on your computer; images don't need to be imported into Unity. Generated atlas output must be inside the Unity project's `Assets` folder. The suggested export name is your sanitized SDK username, with `Image Atlases` as the fallback. Repeated exports receive a suffix.

The grid preview shows the last atlas with your actual images in its cells; gray cells are unused space. For example, a 4096-pixel atlas with 16 images gives each image a 1024 × 1024 cell. Images keep their proportions.

Defaults are 2048 pixels, four images per atlas, subfolders included, and sorting by **Date modified**, oldest first. **Advanced Settings** includes sorting, subfolders, background, white-border removal, and compression. Transparent backgrounds need transparent PC materials, which can have sorting issues and overdraw.

The image count and the images' total file size update after scanning. More than 255 images blocks generation; reduce the selection or split the folder. The **PC performance estimate** covers atlas textures only. All images share the viewer's single material slot; selecting an image swaps what is shown in it. In Step 2, the next/previous arrows add 2 slots and Grid View adds 1 per atlas. Step 2 includes the gallery's components and materials.

Exports go into `Step 1. Gen. Atlas`. You can edit the suggested folder name. Repeated builds create separate folders. A completed export is selected in Step 2.

## Step 2. Pack atlas on your avatar

Click an atlas set, then click **Build ImageGallery**. The button stays at the bottom of the window, so you don't need to scroll to it. Each tile shows a preview, the image count, the layout (for example 4 × 4 per atlas), the atlas size and the date. Each gallery supports up to **255 images**. **Use another atlas folder…** selects a different manifest.

- **Avatar selected:** the gallery is attached to it. Selecting a prefab asset creates an avatar instance in the scene.
- **Avatar left empty:** a dialog names the new gallery. Drag it from the Hierarchy onto your avatar's root GameObject.

Use the visible first-image preview and arrows to position the gallery. The image preview (`this is just an EditorOnly tag preview…/move DefaultPosition and RightHandPosition`) is removed when you build the avatar; the actual viewer and arrows start hidden in-game. Scene placement supports Undo. If the position looks wrong after testing in Gesture Manager, move **DefaultPosition** (chest position) and **RightHandPosition** under `<gallery>/MainViewerRoot`.

**Add next/previous control buttons** is enabled by default. The right arrow advances and the left goes back, wrapping at either end. Each touch requires release before another step. Touching both arrows does nothing until both are released. A one-image gallery stays on that image. Arrows and receivers disappear when the viewer is hidden or no image is selected.

Contacts are evaluated locally on the owner while allowing self/other contacts with the prefab's authored collision tags. Only the resulting image index is synchronized. VRChat's interaction permissions and safety settings still apply. Each gallery's receiver parameters are private and local.

**More Optional Settings:**

- **Image menu labels:** Filenames by default (without extensions), or Numbers. Labels preserve Unicode, omit control characters, and fit 32 text elements including duplicate suffixes. Parameter names remain independent of labels.
- **Menu name (optional):** the menu's full name. It defaults to your SDK display name, or the name saved with the atlas export. When empty, the avatar menu uses **Gallery**.
- **Material / shader of viewer:** see *Materials and platforms*.
- **Grid View:** off by default. Shows all images together. Adds one mesh and one material slot per atlas. SDK counts include hidden meshes.
- **Do not armature link/bone proxy to chest:** disables the automatic chest attachment. You'll need to arrange the gallery's attachment and position yourself.
- **Do not add hand constraint:** removes the **Hand Constraint** menu toggle, its parameter and animator layer, and the right-hand bone proxy. The viewer stays at its chest position.
- **Remove PhysBone:** off by default. Removes only the PhysBone component on `MainViewerRoot/MainViewerArmature/Bone1`.
- **I understand how world drop and syncing works:** off by default. When on, the **Syncing Tips** submenu is removed.

**Estimated performance** is collapsed by default; its header shows the overall rank. Expand it for every metric. See *Estimated performance and Android verification*.

**Quest**, below the estimate, builds Quest-only materials. See *Materials and platforms*.

Generated prefabs are saved in `Step 2. Gen. Prefab`.

## In VRChat

- Select an image to show it. Select the same image again to turn it off.
- **Hide Images** hides the viewer without losing the selection. Turn it off to restore the selected image. Changing images while hidden keeps the viewer hidden.
- **Resize** adjusts the image from 10% to 100%, starting at 33%.
- **Hand Constraint** crossfades between chest and the authored right-hand position in 0.2 seconds. The authored hand bone proxy and constraint offsets are retained.
- **Disable Next/Previous Contacts** (when the arrows are added) stops touches from changing the image; the arrows stay visible. It is off by default, local to you, and remembered between sessions.
- **World Drop** and **Grid World Drop** start off every time the avatar loads and are never remembered between sessions.
- **Settings > Syncing Tips** holds reminders: after a world drop, stay still for about 1 second, or other players may see it in a different position; players who load your avatar late may see it in a different position, so world drop again to sync it for them. It also shows the credits. The buttons do nothing.

Menu titles in **Settings** (Settings, Hide Images, Hand Constraint, Resize, Grid View, World Drop, Syncing Tips and its reminders) use the editor language selected when you build. Image labels and your menu name are not translated.

You can add multiple galleries to one avatar; their controls work independently.

Generated galleries keep the viewer PhysBone on its support bones, but exclude the image and both arrow branches from its simulation. This lets the resize animation move `Bone3.L.001` and `Bone3.R.001` toward the center without physics overwriting their positions. Existing generated galleries need rebuilding to receive this change. [PhysBone ignored-transform behavior](https://creators.vrchat.com/common-components/physbones/). Galleries also receive distinct sibling names during installation or avatar processing so duplicate instances have independent animation paths.

## Materials and platforms

Automatic uses lilToon when installed, otherwise Unlit. Black/white atlas backgrounds use opaque rendering; transparent backgrounds use transparent rendering. Transparent surfaces can overlap incorrectly and cost more overdraw.

You can also select Unlit, lilToon, Poiyomi Toon, **Copy My Material (experiment)**, or `VRChat/Mobile/Toon Lit`. lilToon and Poiyomi are optional: missing shaders are disabled. Poiyomi Toon is an explicit choice and does not change Automatic. Opaque Poiyomi materials need no ThryEditor rendering-preset API; if a Poiyomi version can't switch a material to Transparent, use a black or white atlas background. Specialized Pro, fur, refraction, and grabpass materials are not supported.

**Copy My Material** copies your material and changes only the image on the copy. The only fields it writes are `_MainTex` and its tiling/offset, plus main-texture scrolling/UV fields that would move the image: Poiyomi `_MainTexUV`, `_MainTexPan`, `_MainTexStochastic`, `_MainPixelMode`, `_MainIgnoreTexAlpha`, `_EnableUVManipulation`, `_ParallaxEnabled`, `_EnableParallax`, `_UVSettings…0`; lilToon `_MainTex_ScrollRotate`, `_ShiftBackfaceUV`, `_UseParallax`, `_UsePOM`, `_MainTexUVMode`. Everything else, including the rendering mode, is copied as-is. It never unlocks or changes the source. Standard locked Poiyomi Toon materials are restored into a copy through an optional reflection adapter and generated copies are optimized after setup. The installer has no compile-time dependency on Poiyomi/ThryEditor or lilToon. Other effects and additional texture layers retain their own appearance, so inspect the result before upload.

**Quest** initially follows Unity's build target and remembers changes. Ticking it builds Quest-only materials; unticked builds PC. **Quest support is experimental and untested. Many features, such as world drop, don't work on Quest, and no further Quest features are planned.** Each build creates new assets without changing previous galleries or atlas manifests. Galleries built earlier with both PC and Quest variants keep working: the NDMF resolving pass selects the build target before Modular Avatar and removes the authoring component, excluding the unused variant from the built avatar.

Quest always uses opaque Mobile Toon Lit. Separate Android atlas PNGs flatten transparency on black (or white with **Turn black filler background white**), use ASTC 6×6, and default to a 1024-pixel maximum. UV insets use the generated texture dimensions. PC source atlas assets are preserved.

## Estimated performance and Android verification

Step 2 lists only the metrics the gallery changes, with native SDK rank icons and ratings, sorted worst first. **Gallery only** measures the prospective gallery; its totals are the gallery's cost. Selecting an avatar shows a **Whole-avatar estimate**, where each total is followed by the gallery's contribution, such as `12345 (+240)`. Contributions compare the avatar with and without the selected gallery; shared textures are deduplicated. Bounds and boolean flags have no additive value. Verified SDK results remain measured totals without an unverified contribution. Existing exports stay in their original folders; new output uses the shortened step-folder names.

Estimates are marked partial because Modular Avatar and other build plugins can change the result. Hidden components count toward SDK ranks; EditorOnly placement helpers do not. Cost details show optional meshes/contacts, atlas dimensions, shader passes, material assets and synchronized parameter bits without assigning invented ranks to them. For an actual performance measurement, use something like anatawa12's [Actual Performance Window](https://vpm.anatawa12.com/gists/en/docs/reference/actual-performance-window/) (from anatawa12's gist pack).

Texture estimates deduplicate shared textures and include copied-material textures and menu icons. They are estimates, not measurements of the final compressed avatar download. Thresholds come from the installed SDK and differ between PC and Android. If the avatar already has a gallery built for the other platform, it is estimated with its current materials.

Android upload limits are **10 MB compressed download** and **40 MB uncompressed bundle**. These are separate from texture-memory ranks. After installation with **Quest** ticked, use **Verify Android avatar** with Android active and a scene avatar selected. Open the VRChat SDK Builder panel first. This uses the SDK build-only API, never uploads, and reports measured bundle sizes and processed-avatar statistics. A failed/incomplete build cannot produce verified results; avatar or relevant option changes invalidate previous verification.

Reference: [VRChat contacts](https://creators.vrchat.com/common-components/contacts/), [performance ranks](https://creators.vrchat.com/avatars/avatar-performance-ranking-system/), [upload size limits](https://creators.vrchat.com/avatars/avatar-size-limits/).

## Editing the animator template

Edit `Resources/Animator/ImageGalleryTemplate.controller` and its clips directly. There is no Tools command to generate this template. Generation deep-copies the controller, masks, blend trees and motions, leaving template edits intact.

Static editable layers are **Grid**, **Hide**, **Resize**, and **Constraint to head or chest**. Keep their names and parameters. Grid and Hide use direct state transitions. Hide must honor both index zero and the independent Hidden bool. Resize blends from 10% to 100%; its side-preview scale/position bindings target `Bone3.L.001` and `Bone3.R.001` and are removed when controls are disabled. Keep its default motion as a 1D blend tree driven by `ImageGallery_Resize` (or a fixed clip). Generation samples these editable curves at the initial 33% setting so the scene image, arrows, contact volumes and small gap match animator playback immediately. The shipped arrow gap is about 3% of the slide width and scales with it. The Hand layer keys both `Sources.source0.Weight` and `Sources.source1.Weight` on the VRC Parent Constraint at `MainViewerRoot/WorldPosition` (chest 1/0, hand 0/1); it is removed from the copy when **Do not add hand constraint** is on.

**PhotoIndex** is generator-owned: its per-image material clips and zero-duration, non-self Any State transitions are rebuilt. **Next Previous Controls** is also generator-owned and handles owner-only navigation, release gating and the local, saved `ImageGallery_Contacts` switch behind the template's `Setting/Next Previous Contacts` menu item. Preserve `ImageGallery_ImageIndex`, `ImageGallery_Hidden`, `ImageGallery_Grid`, `ImageGallery_Resize` and `ImageGallery_Hand`; do not derive these names from filenames.

The prefab's MA Menu Installer and target menu are preserved. A missing installer is an error. Other dynamic MA components are generated. The **Syncing Tips** submenu is authored in the prefab: generation translates its labels (the text after the last rich-text tag) and removes it when **I understand how world drop and syncing works** is on. The updated hand proxy, world-fix setup and constraint offsets remain authored in the prefab, but generation always makes the World Drop toggles unsaved and off by default.

## Language

Use the language selector at the top of the window. English, Japanese, Russian, Korean, Simplified Chinese, and Traditional Chinese are supported. The same language is used for the avatar's Settings menu titles and Syncing Tips when you build.
