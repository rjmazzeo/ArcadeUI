# ArcadeCabinetUI

A lightweight WinForms front end for a MAME arcade cabinet. Browse games with keyboard navigation, show artwork on a secondary monitor, and launch MAME.

## Requirements

- Windows
- [.NET Framework 3.5](https://dotnet.microsoft.com/download/dotnet-framework/net35-sp1) (included with the build script’s compiler path)
- MAME, ROMs, and optional artwork folders

## Build

```bat
build.bat
```

Output: `bin\Release\ArcadeCabinetUI.exe`

## First run

1. Launch the app and press `F2` to open the **Classic editor**.
2. Open **Settings** from the toolbar or menu and set the MAME executable, ROM path, and artwork root.
3. Click **Rebuild** to scan MAME and build the game lists.

Settings and cached lists live in:

`%AppData%\ArcadeCabinetUI\`

## Modes

| Mode | How to reach it |
|------|-----------------|
| **Cabinet browse** | Default on launch (unless “start in attract mode” is enabled) |
| **Attract mode** | Idle timeout from browse, or Esc |
| **Classic editor** | `F2` from browse or attract |

Cabinet browse supports four lists (cycle with `3` / `5` by default): **Favorites**, **Recommended**, **Parent Sets (Working)**, and **All Games**.

Keyboard shortcuts are editable under **Settings → Keyboard**.

## Artwork

Assign monitors in Settings. Preview artwork appears in cabinet browse; a secondary display can show full-screen artwork during browse and attract mode.

## Notes

- Recommended games are defined in `Models/RecommendedGames.cs`.
- Parent Sets filters out clones, BIOS/device sets, and non-working games using MAME list output.
- While a game is running, the browse idle timer pauses so you are not bounced back to attract mode.
