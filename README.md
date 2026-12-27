![TMNT 2003 Continued](docs/banner.svg)

<div align="center">

**Unofficial Windows 11 launcher for Teenage Mutant Ninja Turtles (2003)**

English　·　[Русский](README.ru.md)

[**Download TMNTLauncher.exe**](https://github.com/dantemorrigan/tmnt2003_continued/releases/latest/download/TMNTLauncher.exe)　·　[Releases & checksums](https://github.com/dantemorrigan/tmnt2003_continued/releases)　·　[Report a bug](https://github.com/dantemorrigan/tmnt2003_continued/issues/new)

</div>

Choose a rendering resolution up to **4K**, play local co-op on one keyboard and keep five copies of your story progress. The launcher includes a graphics wrapper and input tools. **You need your own installed copy of the game.**

<a id="какая-версия-игры-нужна"></a>

## Which game build do I need?

Use **Konami’s Teenage Mutant Ninja Turtles (2003) for Windows, 32-bit (x86)**. Battle Nexus, Mutant Nightmare, TMNT (2007) and console images are incompatible. **1.7.0** is the launcher version. The supported game executable has no version number in Windows file properties.

The launcher checks the original `TMNT.exe` and shows its compatibility status. **Unlimited continues and automatic game state detection** require an exact SHA-256 match.

| File | Supported PC build |
|:--|:--|
| `TMNT.exe` size | 2,150,400 bytes |
| `TMNT.exe` SHA-256 | `6D51922B33855BD5DA262E795A5156068B3C095DB642758ED0C4A076699DA8D4` |
| Game data in the same folder | TMNT.DAT, TMNT_V00.DAT, TMNT_V01.DAT, TMNT_V02.DAT, bgm.afs, se.afs, voice.afs |

<details>
<summary>Check your game before installation with PowerShell</summary>

Open the game folder in File Explorer, type `powershell` in the address bar and press Enter. Paste this command and press Enter again.

```powershell
(Get-FileHash -LiteralPath .\TMNT.exe -Algorithm SHA256).Hash -eq '6D51922B33855BD5DA262E795A5156068B3C095DB642758ED0C4A076699DA8D4'
```

- **True** — the executable matches the supported build.
- **False** — compatibility is unverified. The launcher keeps the original continue rules. If the game runs, use **F11** to switch mouse modes manually.

</details>

## First launch

1. Install the game in a folder you can write to. Start it once, save the in-game settings and quit.
2. Run **TMNTLauncher.exe**. When prompted, select the original **TMNT.exe** next to **TMNT.DAT** and confirm the destination.
3. Start with the **Compatibility** profile at **60 FPS**. For two players, select **Assign both players** under **Controls**. Select **Play**.

Run the launcher from the game folder next time. The interface follows the Windows language on first use. You can switch between English and Russian in the launcher. The game keeps its own language.

![Mouse and keyboard settings in TMNT 2003 Continued](docs/controls.png)

## Two players, one keyboard

| Action | Player 1 | Player 2 |
|:--|:--|:--|
| Move | WASD | Arrow keys |
| Light / heavy attack | Left / right click or F / G | Num 1 / Num 2 |
| Jump | Space | Num 0 |
| Dash / throw | E / R | Num 4 / Num 6 |
| Special attack | Middle click or C | Num 5 |
| Throw / switch shuriken | Wheel up / down or X / Q | Num 3 / Num + |
| Start / confirm | Enter | Num Enter |

- **Menus** — left-click to select, right-click to go back, scroll to move and press the wheel to confirm.
- **F11** cycles through menu, combat and automatic mouse modes. Use it if clicks still navigate menus during a fight.
- On a supported build, **Esc** pauses combat and sends the confirm key to skip scenes that accept it. **Shift + Esc** passes Esc through to the game. Automatic Konami logo skipping is optional.

These shortcuts apply while the game window has focus and you started it through the launcher.

## Display and performance

Use **60 FPS** as the baseline. The Full HD, QHD and 4K profiles use DirectX 11 with 4× MSAA and 16× anisotropic filtering. Scaling preserves the original field of view.

If part of the screen is dark or cropped, exit the game and apply **Compatibility**. This profile uses the desktop resolution without MSAA. In borderless mode the launcher can lower the internal game setting to 1280 × 720 while dgVoodoo renders at your selected resolution.

## Continues and save slots

**Unlimited continues** (experimental) creates a separate `TMNT-Continue.exe` on your PC. It prevents the game from spending shared hearts and stops the ten-second continue countdown. Press **Enter** to rejoin as player 1 or **Num Enter** as player 2 with the co-op preset. To play with the original rules, set **Story continues** to **Normal**. The original `TMNT.exe` stays intact.

**Five manual slots and one automatic backup** keep copies of `savegame.dat` in `StorySlots`. Save through the game's own menu first. To restore, exit the game, load a slot in the launcher, start the game and choose **Load** in its menu. You return to the point the game saved. Slots cannot capture a fight in progress. On the supported build, the launcher checks the save size, format and checksum before copying it.

## Updates and troubleshooting

- **Alt+Tab** — use borderless fullscreen. The launcher removes the game's always-on-top flag, releases its simulated keys in the background and fits the window again on return. New installs start with cursor capture off. For an older installation, turn off **Tools → Keep the cursor in the window** if needed.
- **Keyboard volume** — **Tools → Route volume keys to Windows** is on by default. It forwards mute and volume down/up while the game is active. Disable it if a keyboard utility already handles these keys.
- **Update** — download the latest launcher from GitHub, close the installed launcher and run the download from a different folder. The installer backs up the previous launcher as a `.bak` file. It leaves existing `D3D9.dll` and `dgVoodoo.conf` files in place.
- **Missing controls** — save settings in the game to create a compatible `savesetting.dat`. The launcher keeps settings backups in `LauncherBackups`.
- **Launch problems** — check `TMNTLauncher.log` in the game folder. For the supported game build, look for `Engine FPS` and `Story` entries to see performance and continue events. In a bug report, include Windows version, GPU, resolution and steps to reproduce. Remove personal paths from log excerpts.

## Practice Lab

[Download TMNTLab.exe](https://github.com/dantemorrigan/tmnt2003_continued/releases/latest/download/TMNTLab.exe) · [Practice Lab guide and known issues](PracticeLab/README.md)

Place this optional tool beside the supported `TMNT.exe`. Choose from 38 starting areas, including Shredder and Oroku Saki. By default, Practice Lab starts with one heart, 1 HP and unlimited continues. It keeps its own settings and saves in `PracticeLab/Run`.

**Windows 11 check** · Alt+Tab and keyboard volume controls worked on the test PC with launcher 1.6.0.

## Build from source

On 64-bit Windows with .NET Framework 4.8, run the following in PowerShell from the repository root.

```powershell
.\src\build.ps1
```

The script renders the icon from [Emblem.cs](src/Emblem.cs), downloads [dgVoodoo 2.87.8](https://github.com/dege-diosg/dgVoodoo2/releases/tag/v2.87.8), verifies the archive's SHA-256 and compiles **dist/TMNTLauncher.exe** with the .NET Framework C# compiler. Building requires no game files.

Dege’s `MS/x86/D3D9.dll` is included unchanged as part of the mod. See [dgVoodoo documentation and redistribution terms](https://dgvoodoo2.dege.freeweb.hu/dgVoodoo2/ReadmeGeneral_page/). This project is independent of Konami and the TMNT rights holders.
