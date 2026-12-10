# Forest Defenders

A Windows-first 2D tower defense game built with Unity and C#. Place and upgrade Archer Towers, defend winding forest roads, and prepare for the Crystal Guardian.

## Download and play on Windows

1. Sign in to GitHub and open the [Windows build run](https://github.com/B232270023/Forest-defenders/actions/runs/47907261007#artifacts).
2. Under **Artifacts**, select **Forest-Defenders-Windows** to download the playable ZIP.
3. Extract the entire ZIP, open the extracted folder, and launch the game's `.exe`.

If the build has expired, open [Forest Defenders CI/CD](https://github.com/B232270023/Forest-defenders/actions/workflows/ci.yml) and look for a newer successful run with a **Forest-Defenders-Windows** artifact.

## What I built

- **Two playable levels** with enemy waves, level unlocks, tower upgrades, and a two-phase Crystal Guardian boss.
- **Tower placement and combat** with live placement feedback, collision checks against the road, terrain, and nearby towers, and reusable projectiles.
- **Player interface** with level selection, tower stats and range, pause and restart controls, and adjustable game speed.
- **Build automation** with GitHub Actions that runs tower placement tests and packages the Windows build as a ZIP.

## Levels

| Forest Gate | Enchanted Forest |
| --- | --- |
| ![Forest Gate gameplay map](Assets/Art/LevelSelect/ForestGatePreview.png) | ![Enchanted Forest gameplay map](Assets/Art/LevelSelect/Level02_EnchantedForestCurrentPreview.png) |
| Learn tower placement and defend against five waves. | Unlock after beating Forest Gate. Face mixed waves and a two-phase boss. |

## Gameplay

- Select **Play** from the main menu, then choose a level. Beating Level 1 unlocks Level 2.
- Click the Archer button and click clear grass to place a tower. Red previews indicate a blocked position. Right-click or press **Esc** to cancel placement.
- Hold the left mouse button on a placed tower to inspect its stats and range, upgrade it where supported, or sell it.
- Use the speed control to cycle between **1×**, **2×** and **5×**. The in-game menu supports pausing, restarting and returning to the main menu.

## Technical highlights

- **Placement:** Level 2 checks tower footprints against the rendered curved road, terrain blockers and nearby towers. The same validation drives the placement preview.
- **Combat:** Towers track targets and fire pooled arrows. Enemies follow waypoints, and damage popups reuse pooled objects.
- **Progression:** ScriptableObject level definitions and saved unlocks connect the main menu, level selection and gameplay scenes.
- **Boss encounter:** The Crystal Guardian changes pace at half health. The level uses rune flashes, a music cue and a wave preview to signal what is coming.

## Run in Unity

1. Clone this repository to keep a working copy you can update with Git.
2. In Unity Hub, add the cloned folder and open it with the project's editor version, **Unity 6000.5.6f1**.
3. Open `Assets/Scenes/MainMenu.unity` and press **Play**. To make a Windows build, open **File → Build Profiles** and select Windows. The enabled build scenes start with `MainMenu`.

## Continue development on another computer

On a new computer, clone the repo and add the **Forest-defenders** folder to Unity Hub:

```sh
git clone https://github.com/B232270023/Forest-defenders.git
```

If you already have this checkout, save and commit your local changes, then get the latest project:

```sh
git switch main
git pull --ff-only origin main
```

Unity imports packages and rebuilds its local cache on the first open. When moving your own changes to another computer, commit `Assets` (including `.meta` files), `Packages`, and `ProjectSettings` as needed, then push your commits. Unity-generated folders such as `Library` and local player builds stay out of Git.

## Credits

Menu music: [The Budding of Consciousness](https://opengameart.org/node/182247) by Yoiyami, released under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Included third-party notices are kept with their assets.
