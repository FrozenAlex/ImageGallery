# Photo System Generator

The workflow runs entirely in the Unity Editor. No Python installation or pip packages are required.

Atlas resizing and placement use a Unity compute shader automatically when supported, with a C# CPU fallback. Source-border detection still happens before resizing. GPU processing preserves image channel values and premultiplied-alpha filtering; PNG encoding and file writing run on a worker thread. Atlas sizes are selectable: 512, 1024, 2048, 4096 or 8192 pixels per side, with four photos per atlas. New windows default to 2048 with Unity texture compression enabled. PNG preserves transparency; optional JPEG output with a quality slider reduces source file sizes when using a black or white background. Unity compression reduces texture memory; optional Crunch and its quality slider additionally reduce avatar download size where supported, at the cost of longer imports. These import settings are saved in the manifest and retained by Photo System Builder. Atlases no longer require a CPU-readable texture copy; thumbnails are generated on the GPU.

Requires the VRChat Avatars SDK with native VRChat Constraints (tested with SDK 3.10.5) and Modular Avatar. VRCFury is not required.

The template owns the attachment and world-fix setup under `MainViewerRoot` and `GridViewRoot`, including their existing MA bone proxies. The generator adds no root Chest proxy or world-drop holders. It fills `MainViewerRoot/MainViewer` and `GridViewRoot/GridView`, reuses `MI_Setting` and its controls, and binds generated parameters to them. Disabling Grid View omits `GridViewRoot`, `MI_GridView` and `GridViewWorldFix`. Rebuild older generated prefabs to use the new hierarchy.

1. Open **Tools > Photo System > 1. VRChat Image Downloader**. Sign in through the installed VRChat SDK, load prints/gallery photos, select images, and download them.
2. Click **Open Atlas Builder**, or open **Tools > Photo System > 2. Photo Atlas Builder**. Choose a folder of PNG/JPEG images and a new output folder under `Assets/jwwwun`.
3. Choose transparent, black, or white padding, sorting, and optional **Remove white print border**. Cropping happens on each source image before resizing and packing. Choose atlas size, image format and texture compression. Build creates atlases at that resolution with four centered images each and a relative-path `manifest.json`. Each photo fits within half the atlas width and height.
4. Click **Build Photo System**, or open **Tools > Photo System > 3. Photo System Builder**. Choose Grid View, then build the avatar prefab.

Existing atlases made by the earlier Python builder remain compatible. New builds require a new output folder, and cancelling discards temporary results. Original downloaded images are preserved.

PNG and JPEG are supported directly. The VRChat downloader normalizes its output to PNG. Other image formats should be exported as PNG/JPEG before packing.

The border option uses VRCX's standard print crop for a 2048 x 1440 print: a 1920 x 1080 photo starting at top-left (64, 69). White content inside the photo is preserved. Other sizes use conservative white-frame detection. The generated atlases drive the main viewer, grid and thumbnails. To remove borders from an older atlas set, rebuild its atlases with this option enabled. VRCX attribution is included in `ThirdPartyNotices`.
## Editor language

Each tool window has the same **Editor Language** selector used by Modular Avatar. English, Japanese, Russian, Korean, Simplified Chinese and Traditional Chinese translations are included. The language preference is shared with Modular Avatar/NDMF, saved between sessions, and applied immediately to labels, window titles and progress messages. Other registered languages fall back to English for this tool. Generated avatar parameter names and asset paths remain stable.
