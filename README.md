# Photo System Generator

The workflow runs entirely in the Unity Editor using C#. No Python installation or pip packages are required.

Requires the VRChat Avatars SDK with native VRChat Constraints (tested with SDK 3.10.5) and Modular Avatar. VRCFury is not required.

**Setting > Drop Main / Drop Grid** use native `VRCParentConstraint` world freezing, driven by synced boolean parameters. Turn a drop toggle on to leave that object in place; turn it off to return it to the avatar. Both default to off and are not saved between avatar loads. Drop Grid is only included when building with Grid View. Hiding an object keeps its drop holder active. Rebuild older generated photo-system prefabs to replace their previous drop setup.

1. Open **Tools > Photo System > 1. VRChat Image Downloader**. Sign in through the installed VRChat SDK, load prints/gallery photos, select images, and download them.
2. Click **Open Atlas Builder**, or open **Tools > Photo System > 2. Photo Atlas Builder**. Choose a folder of PNG/JPEG images and a new output folder under `Assets/jwwwun`.
3. Choose transparent, black, or white padding, sorting, and optional **Remove white print border**. Cropping happens on each source image before resizing and packing. Build creates 4096 x 4096 PNG atlases with four centered images each and a relative-path `manifest.json`.
4. Click **Build Photo System**, or open **Tools > Photo System > 3. Photo System Builder**. Choose Grid View, then build the avatar prefab.

Existing atlases made by the earlier Python builder remain compatible. New builds require a new output folder, and cancelling discards temporary results. Original downloaded images are preserved.

PNG and JPEG are supported directly. The VRChat downloader normalizes its output to PNG. Other image formats should be exported as PNG/JPEG before packing.

The border option uses VRCX's standard print crop for a 2048 x 1440 print: a 1920 x 1080 photo starting at top-left (64, 69). White content inside the photo is preserved. Other sizes use conservative white-frame detection. The generated atlases drive the main viewer, grid and thumbnails. To remove borders from an older atlas set, rebuild its atlases with this option enabled. VRCX attribution is included in `ThirdPartyNotices`.
## Editor language

Each tool window has the same **Editor Language** selector used by Modular Avatar. English, Japanese, Russian, Korean, Simplified Chinese and Traditional Chinese translations are included. The language preference is shared with Modular Avatar/NDMF, saved between sessions, and applied immediately to labels, window titles and progress messages. Other registered languages fall back to English for this tool. Generated avatar parameter names and asset paths remain stable.
