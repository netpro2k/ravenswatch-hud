# Ravenswatch HUD

**Ultrawide inset (default)** moves the health bar and minimap closer to the center. At 3440 × 1440, both move inward by 440 pixels. **Stack health** also puts health, XP and stats above the action bar.

## Standalone Windows install

1. Close Ravenswatch. In Steam, choose **Manage → Browse local files**.
2. Check for an existing `winhttp.dll` beside `Ravenswatch.exe`. If present, stop here. This package uses that filename for Ultimate ASI Loader. Never overwrite another loader, including RSMM's.
3. Extract the ZIP beside `Ravenswatch.exe`, keeping `winhttp.dll` at the top level and the HUD files in `plugins\RavenswatchHUD`.
4. Press **Play** in Steam as usual. Press **F8** once the HUD appears. Use borderless or windowed mode if the editor is hidden.

No launcher, Steam arguments or mod manager are needed. The .asi plugin starts the editor DLL inside Ravenswatch. This package includes [Ultimate ASI Loader v10.1.4 for x64](https://github.com/ThirteenAG/Ultimate-ASI-Loader/releases/tag/v10.1.4) under the included MIT license. The loader can also load other ASI plugins in the game directory. Only install plugins you trust.

### Updating the standalone mod

Close Ravenswatch. Copy the files from the ZIP’s `plugins\RavenswatchHUD` folder over the previous version in that folder. Keep your `Layouts` folder and the loader installed with the mod.

### Upgrading from the EXE edition

Remove the previous RavenswatchHUD launcher command from Steam properties, preserving any unrelated game arguments. Copy your old `Layouts` folder into `plugins\RavenswatchHUD` before retiring the EXE. Never use both editions together.

## Move panels

Drag the labeled frames for the minimap (including its markers), health and XP, stats, talents and items, clock, melodies, resources, and action bar. Edit in the starting area. The editor does not guarantee a pause.

| Control | Action |
| --- | --- |
| Ctrl + drag | Snap matching or touching edges. Mint lines show alignment. Release the mouse first to keep the snap. |
| Shift + drag | Move the editable panels on one side together. Add Ctrl to snap the group. |
| Tab | Select the next panel, including an overlapping one |
| Arrows | Nudge one pixel, or ten with Ctrl |
| F8, Enter or Save | Save for this resolution and close |
| Escape or Cancel | Discard the current edit |
| Original | Restore game positions. Save to keep this choice. |
| Ultrawide inset | Pull both sides inward |
| Stack health | Put health and stats above the action bar and raise subtitles to clear them |

For example, hold Ctrl and drag Stats near the bottom right of Health + XP. When both guides appear, release the mouse. At 1440p the snap distance is 16 pixels. The editor aligns panel frames. Artwork can extend past the frame or have transparent padding.

The objective strip follows the inset when present. Menus, individual sub-icons, temporary popups, and overhead character bars have no separate handles. In the tray menu, choose **Edit layout** if the shortcut is unavailable.

## Subtitles

Press **F8** and drag **Subtitles** to move the speaker name, dialogue and background together. You can place the frame without waiting for a line of dialogue. Press **Tab** to select it if another panel is in the way. Press **F8** again to save.

Existing layouts keep their positions. Choose **Stack health** to start from a preset with subtitles above the health bar, or move just **Subtitles** to preserve your other changes.

## Party frames

The four **Party** slots appear above the minimap, numbered from the right. Drag a slot to reposition its portrait, health bar and status indicators. **Shift + drag** on a slot moves the entire party row independently of the minimap. **Ctrl** snaps either a slot or the row to nearby edges.

Dashed outlines are previews. You can position them in a solo run and press **F8** to save them for co-op. Layouts follow the slot, regardless of which player occupies it. If individual slots cannot be identified, the editor offers a single **Party** handle for the row.

## Layouts and removal

**Save** writes to `plugins\RavenswatchHUD\Layouts\<width>x<height>.txt`. Back up that folder to keep your custom layout when uninstalling. The mod only moves live HUD coordinates. It does not save them in the game profile or patch any original files.

* To restore the HUD for the session, right-click the HUD tray icon and choose **Restore HUD and disable editor**. The loader stays in memory until the game exits.
* To uninstall, close the game. Delete `plugins\RavenswatchHUD` and the `winhttp.dll` supplied with this ZIP. Leave other plugins alone. If another plugin relies on this loader, keep the loader. Steam Play works with the original HUD on the next launch.

## Compatibility

Requires Windows x64 and .NET Framework 4.8. Tested with Steam 1.06.02.03 at 3440 × 1440 in Scarlet's first camp. The plugin checks the executable hash before applying HUD changes and skips unknown builds. A game update may require a new plugin. Check `plugins\RavenswatchHUD\HUD.log` for the last startup status. The mod folder must be writable to save layouts and logs.

The HUD works in solo and co-op. Each player controls their own layout. This standalone version has no RSMM integration.

Unofficial. [Nacon's license, section 3](https://store.steampowered.com/eula/2071280_eula_0?eulaLang=english) and the [Steam Subscriber Agreement](https://store.steampowered.com/subscriber_agreement/) restrict unauthorized modifications. Personal use does not establish permission.

Technical reference from [RSMM's UI notes](https://github.com/Ravenswatch-Modding/RavenswatchModManager/blob/main/docs/_re/ui-hud-builders.md).
