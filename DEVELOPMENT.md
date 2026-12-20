# Building Ravenswatch HUD

Use x64 Windows with .NET Framework 4.8 and Visual Studio 2022 C++ desktop tools, including the Windows SDK. Run `build.cmd` from a normal command prompt or an x64 developer prompt. It builds the native ASI entry point and the managed editor under `dist\plugins\RavenswatchHUD`.

Run `.\package.ps1` in PowerShell to build and package the standalone ZIP. It downloads the [official x64 NoPDB archive](https://github.com/ThirteenAG/Ultimate-ASI-Loader/releases/tag/v10.1.4) unless already cached in dist, checks its SHA-256, and packages the unmodified loader under its supported winhttp.dll filename. An explicit file list keeps user layouts and development files out of the release. The ZIP includes the offline guide from [docs/INSTALL.md](docs/INSTALL.md) as README.md. No game files are required to build.

## How it works

Ultimate ASI Loader calls InitializeASI in the native plugin. A worker starts the .NET Framework runtime and loads the adjacent RavenswatchHUD.dll. The managed editor owns a background STA thread with its own Windows message loop. The game remains the main process. The editor listens for F8 only when the HUD is ready and the game or editor is in front.

Hud.cs checks the exact Steam executable hash before reading the local HUD. It looks up the expected window types and names, checks identities again before each move, and changes the base and current XY pairs. An unsupported build, missing panel or inconsistent tree prevents normal operation. This is a polling implementation. The game can rebuild UI objects between a check and a write. Retest after game updates and verify the UI structures before supporting another build.

## Checks

Run these commands at the project root in a Windows command prompt.

```bat
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist dist mkdir dist
"%CSC%" /platform:x64 /out:dist\SnapTests.exe src\Snap.cs tests\SnapTests.cs
"%CSC%" /platform:x64 /out:dist\EditorTests.exe src\Snap.cs src\Editor.cs tests\EditorTests.cs
dist\SnapTests.exe
dist\EditorTests.exe
set "PARTY_TEST=%TEMP%\RavenswatchParty-%RANDOM%-%RANDOM%"
mkdir "%PARTY_TEST%" || exit /b 1
"%CSC%" /platform:x64 /out:"%PARTY_TEST%\PartyTests.exe" src\Hud.cs tests\PartyTests.cs
"%PARTY_TEST%\PartyTests.exe"
```

PartyTests builds a local copy of the HUD hierarchy in the test process and writes a disposable test layout beside the test executable. The one-player dimensions come from Steam build 1.06.02.03 at 3440 × 1440. Additional slots are simulated. The tests exercise group and card positions, a changing roster, preview layouts, persistence, resets and fallback behavior.

The subtitle fixture reproduces the 1135 × 101 frame observed at (1152, 1123) in a 3440 × 1440 co-op run. The game animates the child frame. The mod moves only its single-child, full-screen wrapper. Tests cover preview, loading a saved offset, animation, replacement, an unfamiliar hierarchy, the stacked preset and restoration. For a live check, move Subtitles between lines and verify the next line, speaker and background all follow.

For a private co-op check, arrange the dashed party slots before inviting a friend. Verify that each occupied slot moves its portrait and health bar together, Shift moves the party independently of the minimap, and changing the party size does not disable F8.

For a live smoke test, use the README install steps and a solo camp. Verify Steam starts the game directly, the plugin log reports HUD readiness, F8 opens the editor, Ctrl snaps the Stats panel to Health + XP, Escape discards changes and F8 saves per resolution. Back up Layouts before uninstalling. Relaunch without the plugin and loader and confirm the default edge positions.
