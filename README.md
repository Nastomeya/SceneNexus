# Scene Nexus

**Scene Nexus** is a powerful Unity Editor productivity tool designed to help you quickly manage and navigate between scenes. It eliminates the need to dig through your project folders by providing visual thumbnails and tracking your scene history.

## Features

- **\u2605 Favorites**: Pin your most important scenes for instant access.
- **\u23F1 Recent History**: Automatically tracks the scenes you've opened recently.
- **\u2191 Most Opened**: Keeps track of the scenes you open the most frequently.
- **\uD83D\uDDBC Visual Thumbnails**: Automatically captures and caches scene thumbnails (using the Main Camera) so you can visually identify scenes at a glance.
- **\uD83D\uDD0D Quick Search**: Instantly filter scenes by name.
- **Project Ping**: Click any scene name to instantly ping it in the Project window.

## Installation

### Via Unity Package Manager (Git)
1. Open Unity and go to **Window > Package Manager**.
2. Click the **+** button in the top left and select **Add package from git URL...**
3. Paste the URL of the repository and click **Add**.

### Via Local Package
1. Download the package folder.
2. Open Unity and go to **Window > Package Manager**.
3. Click the **+** button in the top left and select **Add package from disk...**
4. Select the `package.json` file inside the downloaded folder.

## Usage

1. In the Unity Editor, open the tool via the top menu: **Tools > JCTool > Scene Nexus**
   *Shortcut: `Ctrl+Shift+O` (Windows) / `Cmd+Shift+O` (Mac)*
2. The window will automatically populate with all `.unity` files in your project.
3. Click the **Star (\u2606)** next to any scene to add it to your Favorites tab.
4. Click **Open** to immediately load the scene.

## Data Storage
Scene Nexus stores its history and thumbnails entirely outside of your version control (inside the `Library/SceneNexus` folder). This ensures your repository stays clean and your personal history remains local to your machine.

---
**Developed by JCTool**
