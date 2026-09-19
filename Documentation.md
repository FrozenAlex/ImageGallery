# ImageGallery

Create an image gallery for your VRChat avatar through **Tools > ImageGallery**.

Requires **Unity 2022.3**, the **VRChat Avatars SDK**, and **Modular Avatar**.

## Step 0. Import images from VRC — optional

Already have PNG or JPEG images? Start at **Step 1**.

1. Sign in through **VRChat SDK > Show Control Panel > Authentication**. ImageGallery uses that login.
2. Choose **Prints**, **Gallery photos**, or both, then click **Load images**.
3. Select the images you want and click **Download selected**.

Downloads are organized by account in `Step 0. VRCImageDownloads`. Already downloaded images are skipped. Cancelling keeps completed downloads.

When downloading finishes, Step 1 is prepared for you. Switch tabs when you're ready.

## Step 1. Pack images on atlas

Choose your image folder, output folder, atlas size, and images per atlas, then click **Build Atlases**.

The grid preview shows the image cells and any unused space. For example, a 4096-pixel atlas with 16 images gives each image a 1024 × 1024 cell. Images keep their proportions.

Defaults are 2048 pixels, four images per atlas, and sorting by **Date modified**, oldest first. **Advanced Settings** includes sorting, subfolders, padding, white-border removal, and compression.

**Estimated prefab performance** shows texture memory and its SDK rating. This covers the gallery textures; your full avatar may have a different rating. Smaller atlases use less memory.

Exports go into `Step 1. Generated Atlas`. You can edit the suggested folder name. Repeated builds create separate folders. A completed export is selected in Step 2.

## Step 2. Pack atlas on your avatar

Select your atlas export and click **Build ImageGallery**. Each gallery supports up to **255 images**.

**Menu name (optional)** lets you choose the menu's full name. It defaults to your SDK display name, or the name saved with the atlas export. When empty, the field shows **Gallery** as a placeholder and the avatar menu uses **Gallery**.

- **Avatar selected:** the gallery is attached to it. Selecting a prefab asset creates an avatar instance in the scene.
- **Avatar left empty:** a dialog names the new gallery. Drag it from the Hierarchy onto your avatar's root GameObject.

Use the visible first-image preview to position the gallery. This preview is removed when you build the avatar; the actual viewer starts hidden. Scene placement supports Undo.

**Optional Settings:**

- **Grid view:** off by default. Adds one mesh and one active material slot per atlas when shown.
- **Chest attachment opt-out:** disables the automatic chest attachment. You'll need to arrange the gallery's attachment and position yourself.

Generated prefabs are saved in `Step 2. Generated Prefabs`.

## In VRChat

- Select an image to show it. Select the same image again to turn it off.
- **Hide Images** hides the viewer without losing the selection. Turn it off to restore the selected image. Changing images while hidden keeps the viewer hidden.
- **Resize** adjusts the image from 10% to 100%, starting at 33%.

You can add multiple galleries to one avatar; their controls work independently.

## Language

Use the language selector at the top of the window. English, Japanese, Russian, Korean, Simplified Chinese, and Traditional Chinese are supported.
