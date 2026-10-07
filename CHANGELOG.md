# Changelog
All notable changes to the **Scene Nexus** package will be documented in this file.

## [1.1.0] - 2026-10-05
### Upgrade Notice (From v1.0.x)
- **Migrating to UPM Package**: SceneNexus has transitioned to an official Unity Package Manager (UPM) structure.
- **Action Required for Existing Projects**: If your project contains the old version inside `Assets/JCTool/SceneNexus`, you **must delete the old `Assets/JCTool/SceneNexus` folder** before installing this package to avoid duplicate class conflicts. All scene references, prefabs, and settings will automatically reconnect via their GUIDs.


## [1.0.6] - 2026-07-11
### Fixed
- Resolve FindObjectOfType deprecation warning with backward compatibility
- Replaced obsolete `FindObjectOfType` with `FindFirstObjectByType` for Unity 2023.1 and newer, while adding preprocessor directives to maintain compatibility with older Unity versions (2022.3 and below).
- Removed Sample folder

## [1.0.5] - 2026-07-08
### Added
- Added User Manual

## [1.0.4] - 2026-05-19
### Added
- Added the ability to cleanly remove missing or deleted scenes. The favourite star automatically turns into a red cross button when a scene asset is missing, allowing users to remove it from all tracking histories.

### Fixed
- Rebuilt scene row layouts using a Rect-based system to ensure the "Open" button and tracking badges never get pushed off-screen by long scene names.
- Long scene names now flexibly expand and smoothly clip when the window is narrowed.

## [1.0.3] - 2026-05-19
### Added
- "Include Packages" toggle in the header to filter out scenes from UPM packages by default, keeping the All Scenes list clean.
- Auto-save preference for "Include Packages" state using Unity `EditorPrefs`.

### Changed
- Increased header bar height to 32px for a more spacious, premium feel.

### Fixed
- Fixed layout hit-box bugs where stretching native toolbar styles made buttons unclickable.
- Resolved `NullReferenceException` and cascading "Invalid GUILayout state" crash when Unity recompiled scripts/reloaded domains.

## [1.0.2] - 2026-05-18
### Changed
- Reorder of the tabs.
- Improve UI look and feel.

## [1.0.1] - 2026-05-15
### Fixed
- The error was happening in the middle of a frame when switching tabs.

## [1.0.0] - 2026-05-15
### Added
- Initial release of Scene Nexus.
- **All Scenes** tab: Displays all `.unity` files in the project.
- **Favourites** tab: Pin frequently used scenes with a visual star icon.
- **Recent** tab: Tracks chronologically opened scenes with relative time stamps.
- **Most Opened** tab: Ranks scenes by open frequency.
- **Visual Thumbnails**: Automatically captures and renders scene thumbnails from the main camera.
- **Quick Search**: Instantly filter the scene list.
- **Project Ping**: Click a scene's name to locate it in the Project window.