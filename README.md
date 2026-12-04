# Scene Nexus

![Scene Nexus](Editor/Images/SceneNexus_CoverImage.png)

**Scene Nexus is a free Unity Editor tool for tracking, managing, and quickly navigating your favourite, recent, and most opened scenes, with visual thumbnails.**

[**Get it free on the Unity Asset Store**](https://assetstore.unity.com/packages/tools/utilities/scene-nexus-380958)

- **Package name:** `com.jctool.scenenexus`
- **Unity version:** 2022.3 or newer
- **Author:** JCTool

## Features

- **Favourites**: pin frequently used scenes with a star.
- **All Scenes**: browse every `.unity` file in the project, with an optional "Include Packages" toggle.
- **Recent**: scenes in the order you opened them, with relative time stamps.
- **Most Opened**: scenes ranked by how often you open them.
- **Thumbnails**: captured automatically from the scene's main camera, with adjustable size and spacing.
- **Quick Search**: filter the scene list instantly.
- **Project Ping**: click a scene name to locate it in the Project window.
- **Missing scene cleanup**: the star turns into a red cross for deleted scenes so you can remove them from all lists.

## Installation

The recommended way is through the Unity Asset Store:

1. Open the [Scene Nexus page](https://assetstore.unity.com/packages/tools/utilities/scene-nexus-380958) and click **Add to My Assets**.
2. In Unity, open **Window > Package Manager > My Assets**.
3. Select **Scene Nexus**, then click **Download** and **Import** (or **Install**).

## Usage

Open the window from **Tools > JCTool > Scene Nexus > Open Scene Nexus**, or press `Ctrl+Shift+O` (`Cmd+Shift+O` on macOS).

See `User Manual.pdf` in the package for the full guide.

## Upgrading from v1.0.x

Earlier versions were installed inside `Assets/JCTool/SceneNexus`. Starting with v1.1.0 Scene Nexus is a Package Manager (UPM) package, and keeping both copies causes duplicate class errors.

When the old folder is detected, Scene Nexus asks whether to:

- **Back Up & Remove**: moves it to `<Project>/SceneNexus_LegacyBackup/<timestamp>/`, outside `Assets/`.
- **Delete Permanently**: deletes it from disk.
- **Remind Me Later / Don't Ask Again**.

You can run the check manually at any time from **Tools > JCTool > Scene Nexus > Check for Old Version in Assets**. Scene references, prefabs, and settings reconnect automatically through their GUIDs.

## Support

Questions or bug reports? Open an issue on this repository or email **jctoolservice@gmail.com**.

## License

Scene Nexus is free to use, but it is not open source. See [LICENSE.md](LICENSE.md) for details. Release history is in [CHANGELOG.md](CHANGELOG.md).
