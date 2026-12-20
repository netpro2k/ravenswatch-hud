# Ravenswatch HUD

On a 21:9 monitor, the health bar and minimap sit at opposite ends of the screen. This mod brings them closer to the action bar. Press **F8** during a run to move individual panels, including subtitles and party portraits.

**[Download RavenswatchHUD.zip](https://github.com/netpro2k/ravenswatch-hud/releases/latest/download/RavenswatchHUD.zip)** · [Install](#install) · [Controls](#controls) · [Uninstall](#uninstall)

## Layouts

**Ultrawide inset (default)** moves the health bar and minimap closer to the center. At 3440 × 1440, both move inward by 440 pixels.

![Default inset with health and stats just left of the action bar and the minimap to its right](docs/inset.jpg)

| Original | Stack health |
| --- | --- |
| ![Original HUD with health at the far left and the minimap at the far right](docs/original.jpg) | ![Inset HUD with health, XP and stats in a row above the action bar](docs/stack-health.jpg) |
| Restores the game's layout. | Moves health, XP and stats above the action bar and raises subtitles to clear them. |

## Install

1. Close Ravenswatch. In Steam, right-click **Ravenswatch** and choose **Manage → Browse local files**.
2. Look for `winhttp.dll` beside `Ravenswatch.exe`. **If it's already there, don't overwrite it.** Ravenswatch Mod Manager (RSMM) uses the same filename.
3. Extract [RavenswatchHUD.zip](https://github.com/netpro2k/ravenswatch-hud/releases/latest/download/RavenswatchHUD.zip) into that folder. You should see `winhttp.dll` and a `plugins\RavenswatchHUD` folder beside `Ravenswatch.exe`.
4. Launch from Steam as usual. The inset applies automatically when the HUD appears.

Already using the standalone version? Close the game and replace the files inside `plugins\RavenswatchHUD` with the ones from the new ZIP. Keep your `Layouts` folder and the existing loader.

Tested on the Windows Steam build **1.06.02.03**. The mod skips unknown game builds.

## Controls

Press **F8** in the starting camp to open the editor. Pick a preset or drag a panel by its label. The game can keep running while you edit.

![The editor showing four party slots above the minimap](docs/editor.jpg)

| Input | Action |
| --- | --- |
| Ctrl + drag | Snap panel edges together |
| Shift + drag | Move the party together, or drag another panel to move its whole side |
| Tab | Select the next panel, even when panels overlap |
| Arrow keys | Move one pixel, or ten with Ctrl |
| F8 or Enter | Save and close |
| Esc | Cancel changes |

To line up **Stats** with **Health + XP**, hold Ctrl and drag Stats to the lower-right corner of the health bar. When both green guides appear, release the mouse first, then Ctrl.

## Subtitles

Press **F8** and drag **Subtitles** to move the dialogue, speaker name and background together. You can position the frame even when nobody is speaking. If another panel covers it, press **Tab** until Subtitles is highlighted, then use the arrow keys.

Choosing **Stack health** leaves room for subtitles above the health bar. To keep a custom layout, drag just **Subtitles** and press **F8** to save.

## Co-op

Look for **Party 1** through **Party 4** above the minimap. Drag one slot to move its portrait, health bar and status indicators together. Hold **Shift** to move the whole party without moving the minimap. Add **Ctrl** to snap the group to another panel.

Dashed outlines let you arrange the slots before anyone joins. Slots are numbered from right to left and stay with their position in the party, regardless of who joins. If the game presents an unfamiliar arrangement, use the single **Party** handle to move the row.

Each player can arrange their own HUD. Your layout stays on your PC.

## Saved layouts

The mod saves a separate layout for each resolution in `plugins\RavenswatchHUD\Layouts`. Your game saves are untouched.

## Uninstall

Close Ravenswatch, then remove `plugins\RavenswatchHUD` and the `winhttp.dll` that came with the mod. Copy the **Layouts** folder first if you want to keep your settings. The original HUD returns on the next launch.

[Setup and troubleshooting](docs/INSTALL.md) · [Build and test](DEVELOPMENT.md) · [Release notes](https://github.com/netpro2k/ravenswatch-hud/releases/latest)

The download includes [Ultimate ASI Loader](https://github.com/ThirteenAG/Ultimate-ASI-Loader/releases/tag/v10.1.4) under its [MIT license](Ultimate-ASI-Loader-LICENSE.txt). Thanks to the RSMM team for documenting [how Ravenswatch builds the HUD](https://github.com/Ravenswatch-Modding/RavenswatchModManager/blob/main/docs/_re/ui-hud-builders.md).
