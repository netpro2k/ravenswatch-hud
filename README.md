# Ravenswatch HUD

On a 21:9 monitor, the health bar and minimap sit at opposite ends of the screen. This mod brings them closer to the action bar. Press **F8** during a run to drag any of eight HUD panels into place.

**[Download RavenswatchHUD.zip](https://github.com/netpro2k/ravenswatch-hud/releases/latest/download/RavenswatchHUD.zip)** · [Install](#install) · [Controls](#controls) · [Uninstall](#uninstall)

## Layouts

**Ultrawide inset (default)** moves the health bar and minimap closer to the center. At 3440 × 1440, both move inward by 440 pixels.

![Default inset with health and stats just left of the action bar and the minimap to its right](docs/inset.jpg)

| Original | Stack health |
| --- | --- |
| ![Original HUD with health at the far left and the minimap at the far right](docs/original.jpg) | ![Inset HUD with health, XP and stats in a row above the action bar](docs/stack-health.jpg) |
| Restores the game's layout. | Keeps the inset and moves health, XP and stats above the action bar. |

## Install

1. Close Ravenswatch. In Steam, right-click **Ravenswatch** and choose **Manage → Browse local files**.
2. Look for `winhttp.dll` beside `Ravenswatch.exe`. **If it's already there, don't overwrite it.** Ravenswatch Mod Manager (RSMM) uses the same filename.
3. Extract [RavenswatchHUD.zip](https://github.com/netpro2k/ravenswatch-hud/releases/latest/download/RavenswatchHUD.zip) into that folder. You should see `winhttp.dll` and a `plugins\RavenswatchHUD` folder beside `Ravenswatch.exe`.
4. Launch from Steam as usual. The inset applies automatically when the HUD appears.

Tested on the Windows Steam build **1.06.02.03**. The mod skips unknown game builds. Remove it before playing multiplayer.

## Controls

Press **F8** in the starting camp to open the editor. Pick a preset or drag a panel by its label. The game can keep running while you edit.

![The editor showing all eight draggable panels with the minimap selected](docs/editor.jpg)

| Input | Action |
| --- | --- |
| Ctrl + drag | Snap panel edges together |
| Shift + drag | Move panels on the same side as a group |
| Tab | Select the next panel, even when panels overlap |
| Arrow keys | Move one pixel, or ten with Ctrl |
| F8 or Enter | Save and close |
| Esc | Cancel changes |

To line up **Stats** with **Health + XP**, hold Ctrl and drag Stats to the lower-right corner of the health bar. When both green guides appear, release the mouse first, then Ctrl.

The mod saves a separate layout for each resolution in `plugins\RavenswatchHUD\Layouts`. Your game saves are untouched.

## Uninstall

Close Ravenswatch, then remove `plugins\RavenswatchHUD` and the `winhttp.dll` that came with the mod. Copy the **Layouts** folder first if you want to keep your settings. The original HUD returns on the next launch.

[Setup and troubleshooting](docs/INSTALL.md) · [Build and test](DEVELOPMENT.md) · [Release notes](https://github.com/netpro2k/ravenswatch-hud/releases/latest)

The download includes [Ultimate ASI Loader](https://github.com/ThirteenAG/Ultimate-ASI-Loader/releases/tag/v10.1.4) under its [MIT license](Ultimate-ASI-Loader-LICENSE.txt). Thanks to the RSMM team for documenting [how Ravenswatch builds the HUD](https://github.com/Ravenswatch-Modding/RavenswatchModManager/blob/main/docs/_re/ui-hud-builders.md).
