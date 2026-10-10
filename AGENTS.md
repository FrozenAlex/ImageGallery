# AGENTS.md

Guidance for AI coding agents working on ImageGallery. User-facing behavior is documented in [Documentation.md](Documentation.md); validation tooling in [Tests/README.md](Tests/README.md). Read both before changing behavior.

## What this is

A Unity **editor-only** tool for VRChat avatars, opened from **Tools > ImageGallery**. It has three steps (tabs):

0. **Download** (optional) — fetch Prints / Gallery photos from VRChat using the SDK's login (`ImageGalleryDownloadPanel`, `ImageGalleryVRChatClient`).
1. **Atlas** — pack images into texture atlases plus a manifest (`ImageGalleryAtlasPanel`, `ImageGalleryAtlasBuilder`, `ImageGalleryAtlasGpu` + `Resources/ImageGalleryAtlasResize.compute`).
2. **Build** — generate a gallery prefab from the template and attach it to an avatar via Modular Avatar (`ImageGalleryBuildPanel`, `ImageGalleryBuild`, `ImageGalleryAnimator`, `ImageGalleryModularAvatar`, `ImageGalleryMaterials`).

No runtime scripts ship on the avatar. The only non-editor script, `ImageGalleryPlatformSettings.cs`, is an `IEditorOnly` authoring component that the NDMF pass in `ImageGalleryPlatformPass.cs` consumes and removes before Modular Avatar runs.

## Environment

- Unity **2022.3** (host project uses 2022.3.22f1), VRChat Avatars SDK 3.x, Modular Avatar + NDMF.
- lilToon and Poiyomi are **optional**. Don't add compile-time references to them, or to ThryEditor; reach them through reflection or shader lookup (see `ImageGalleryMaterials.cs`).
- The folder sits inside a larger Unity project (`D:/VRC/FakePrints`). There are no `.asmdef` files, so scripts compile into the project's default assemblies. The `Editor/` folder names make code editor-only, and editor files are also wrapped in `#if UNITY_EDITOR`.
- You can't build or test from the shell without a Unity installation. Unless you have actually compiled, say that changes are unverified.

## Layout

```
Editor/                  Editor tooling (namespace ImageGalleryTools)
ImageGalleryPlatformSettings.cs   IEditorOnly authoring component + shared enums
Resources/               Template prefab, animator controller/clips, meshes, menu icons, compute shader
Tests/                   Dev-only validation; excluded from release packages
ThirdPartyNotices/       VRCX attribution — keep intact
Documentation.md         End-user documentation
```

Generated output folders (`Step 0. VRCImgDL`, `Step 1. Gen. Atlas`, `Step 2. Gen. Prefab`, defined in `ImageGalleryAssets.cs`) are local-only and must never be committed. If you rename them, update `.gitignore`, and keep the migration of remembered default paths working (see `ImageGalleryAssets.UpdatedOutputFolder`).

## Code conventions

- Namespace `ImageGalleryTools`. All types are prefixed `ImageGallery…`. Prefer `internal static` helper classes. `ImageGalleryGenerator` and some panels are `partial` across files.
- Each Editor file starts with the standard header comment block (one-line purpose + the four install/usage lines), then `#if UNITY_EDITOR`. Copy that pattern into new files.
- The code style is compact: few blank lines, expression-bodied members, and short single-line `if`/`foreach` bodies. Comments are sparse and explain *why*. Match this style.
- **Every Unity asset needs its `.meta` file committed.** When you add, move or rename a file, also add, move or rename its `.meta`, keeping the GUID. Never regenerate GUIDs: `ImageGalleryAssets.ToolFolder` locates the tool by the hard-coded GUID of `ImageGalleryWindow.cs`, and prefabs/controllers reference assets by GUID.
- Scene and asset changes made by tools must support Undo.

## Localization (required for any UI text)

UI strings are English keys passed through `ImageGalleryLocalization.T("...")` or `F("...", args)`. NDMF's localizer serves the translations. When you add or change a user-visible string, add translations for **all six languages** (en, ja, ru, ko, zh-Hans, zh-Hant):

- New strings go in `ImageGalleryNewStrings.cs` via `Add(en, ja, ru, ko, hans, hant)`.
- Older strings live in `ImageGalleryLocalization.cs` (ja/ru) and `ImageGalleryLocalizationCJK.cs` (ko/hans/hant). If you change an English key, update it in every table.
- A missing translation silently falls back to English. The validation suite checks translation coverage and the layout of wrapped text in every language.

## Invariants to preserve

- Limit of **255 images** per gallery; 256 must be rejected.
- Animator template `Resources/Animator/ImageGalleryTemplate.controller` is user-editable. Generation **deep-copies** it and must never modify the template. Layers `Grid`, `Hide`, `Resize` and `Constraint to head or chest` are authored. `PhotoIndex` and `Next Previous Controls` are generator-owned and rebuilt.
- Parameter names `ImageGallery_ImageIndex`, `ImageGallery_Hidden`, `ImageGallery_Grid`, `ImageGallery_Resize` and `ImageGallery_Hand` are a fixed contract. Never derive parameter names from filenames or menu labels.
- The prefab's MA Menu Installer is preserved (a missing installer is an error). Other MA components are generated.
- `Setting/Syncing Tips` is authored in the prefab. The generator only translates its labels and removes it when `HideTips` is set. The World Drop items (`Setting/MainViewerWorldFix`, `Setting/GridViewWorldFix`) are always forced to unsaved and default-off.
- Copy Material must never modify or unlock the source material.
- PC and Quest builds (the UI is a single Quest tickbox; `ImageGalleryTarget.Both` remains only for older galleries) create new assets and must not alter earlier galleries or atlas manifests.
- Performance estimates must never leave temporary objects in the scene; destroy every instance in `finally`.
- Several galleries on one avatar must stay independent: separate sibling names and private, local receiver parameters.

When you change behavior, update `Documentation.md` in the same change. Keep its tone short and user-facing.

## Validation

All suites are Unity batch-mode entry points (`-batchmode -executeMethod …`). They **refuse to run** unless the project root contains `ImageGalleryValidationProject.marker`. Run them only in a separate, disposable test project, never in the user's real avatar project.

| Entry point | Output |
|---|---|
| `ImageGalleryTools.ImageGalleryValidation.Run` | `ImageGallery-validation-results.txt` |
| `ImageGalleryTools.ImageGalleryValidation.RunFeatures` | `ImageGallery-feature-results.txt` |
| `ImageGalleryTools.ImageGalleryUiValidation.Run` | `ImageGallery-ui-results.txt` |
| `ImageGalleryTools.ImageGalleryLayoutValidation.Run` | `ImageGallery-layout-results.txt` |

When you add a feature or fix a bug, add checks to the matching suite. Some things can't be scripted: live contacts and sync, Android build-only verification, hand placement, PhysBone behavior and transparent sorting. These need a manual check in VRChat, so call that out instead of claiming they were verified.

## Don'ts

- Don't add runtime MonoBehaviours to the avatar, or new third-party compile-time dependencies.
- Don't create a Tools menu item for template authoring (`ImageGalleryTemplateAuthoring` is a guarded dev bootstrap).
- Don't commit downloaded images, generated atlases or prefabs, `#BuildResult`, or validation result files.
- Don't remove or edit `ThirdPartyNotices/`.
