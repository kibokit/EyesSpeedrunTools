# Eyes Speedrun Tools

**1.0.3-preview · by Kibokit**  
Unofficial mod for **Eyes – The Horror Game 2.2 (Windows, Unity 4.1.2f1, x86)**.

[Русский](README.ru.md) · [Changelog](CHANGELOG.md) · [Technical documentation](DEVELOPMENT.md) · [Testing](TESTING.md)

## Features

- Millisecond timer (MM:SS:mmm), R to restart and optional run details on End/Over.
- Repeatable seed-based sack, eye, key and initial monster placement; seed lock, preview and ranked finder.
- Developer labels, practice mode, favorites and seed import/export.
- Separate local PBs for Casual / Normal / Hard and Random Seed / Set Seed, splits, history and attempt counters.
- Native NGUI interface and settings through Mod Manager.

## Requirements

- Your own original Eyes 2.2 Windows installation. The modern Steam/mobile versions are not supported.
- Windows PowerShell 5.1 and .NET Framework 4.x; source builds additionally require a .NET Framework C# compiler. Mono.Cecil 0.11.5 is downloaded from NuGet for the patcher (or supply `-CecilPath`). No Visual Studio or dnSpy is required.
- Install Eyes Mod Suite first, with Loader 0.3.0, API 0.2.0 and Manager 0.5.0 (Suite 0.9.0 or 1.0.0-rc.1). The mod extends the Suite runtime; do not reinstall Suite over it. Launch Game once to build the seed catalogue.

## Installation

1. Close Eyes and back up your game folder.
2. Download the release ZIP, extract it to a separate directory, and run `Install.cmd`.
3. Enter the path to the folder containing `eyes-2.2-windows.exe`, or press Enter to use the default Desktop path. A dry build/patch check runs first. Type `YES` to install after it succeeds.
4. Open Eyes and use Speedrun next to Mods in the main menu.

Alternatively, in Windows PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -GamePath 'D:\Games\eyes-2.2-windows' -BuildOnly
powershell -NoProfile -ExecutionPolicy Bypass -File .\install.ps1 -GamePath 'D:\Games\eyes-2.2-windows'
```

A `-source.zip` distribution compiles on your PC. A `-windows.zip` distribution contains prebuilt project DLLs and the patcher; it checks their SHA-256 manifest and patches your own game files locally. It does not need a compiler to install. `-CompileFromSource` forces compilation. No original or patched game DLLs are distributed. The installer uses a process-local PowerShell execution policy override, not a system-wide change. Inspect scripts before running them.

## Recovery

Close Eyes and run `rollback.ps1` in Windows PowerShell with the same `-GamePath`. See DEVELOPMENT.md for options and backup behavior. Backups are stored in `ModBackups`; retain them. Suite safe mode: create `Config/SafeMode.flag`, restart, and delete it to restore normal loading. Logs: `Logs/ModLoader.log` and the game's `output_log.txt`.

## Release status and limitations

This is the 1.0.3 preview code, including fixes for the input field outlines, missing menu button and seed finder. Earlier builds were tested on Windows; full regression testing of 1.0.3 is not yet documented. The new prebuilt installer and release packaging still require Windows testing, including a clean installation. See TESTING.md and RELEASE-CHECKLIST.md.

Local PB validation is not tamper-proof and does not establish approval for official leaderboards. Seeds reproduce item placement and the initial monster spawn, not subsequent AI decisions.

## Build and publish

See [RELEASING.md](RELEASING.md). The source package is intended for a GitHub pre-release. Once a binary package passes the checklist, upload that ZIP and its checksum as release assets.

## Credits and license

Author: **Kibokit**. Independent fan project, not affiliated with the game developers. Game, Unity and NGUI assets/code belong to their respective owners; the original game is not included. The MIT license applies only to original project code and documentation; it does not grant rights to the game or third-party components. Mono.Cecil is a separate dependency, obtained from its official NuGet package.
