# Ekran Perdesi

**Ekran Perdesi** ("screen curtain" in Turkish) is a small, portable Windows tray utility that:

- **Dims part of a screen with a "curtain"** – a black strip on the left edge of the chosen monitor. Toggle it with `Ctrl+Alt+P`, a double-click on the tray icon, or by launching the exe again (handy when pinned to the taskbar). Drag the handle to resize, `Esc` hides it. Optionally it reserves that area like a taskbar (AppBar) and keeps other windows out of it.
- **Software brightness and colour themes per monitor** – via gamma ramps (with a click-through overlay fallback). `Ctrl+Alt+Plus/Minus`, mouse wheel over the tray icon, or the menu.
- **FancyZones-style window snapping** – a 1–6 × 1–6 grid per monitor. Hold `Ctrl` while dragging a window to show zones; `Ctrl+Alt+Arrow` moves the foreground window to the neighbouring zone (or the neighbouring monitor); `Ctrl+Alt+G` or a double `Ctrl` while dragging arranges windows automatically.
- **Extras** – 20-20-20 eye-break reminder, "Start with Windows", settings stored in `%APPDATA%\EkranPerdesi\settings.json`.

The user interface is in Turkish. No installer, no .NET installation required, no network access.

[Türkçe README](README.tr.md)

## Screenshots

| Curtain on the left edge (desktop blurred) | Tray menu | Widened curtain |
|---|---|---|
| ![Curtain](docs/ekran-goruntuleri/01-perde-acik-ve-kapali-ust-ekran-sol-kenar.png) | ![Menu](docs/ekran-goruntuleri/02-menu-ve-davranis-alt-menusu.png) | ![Widened](docs/ekran-goruntuleri/03-tutamacla-genisletilmis-perde.png) |

## Download and run

1. Download `EkranPerdesi-<version>-win-x64.exe` from the **Releases** page and compare its SHA-256 with the value published next to it:
   ```powershell
   Get-FileHash .\EkranPerdesi-1.2.1-win-x64.exe -Algorithm SHA256
   ```
2. Double-click it. There is no window: the app lives in the system tray (click `^` next to the clock if you don't see the icon). Right-click the icon for all settings.
3. To quit, choose **Uygulamadan çık** in the tray menu. Closing restores the original gamma ramps.

**SmartScreen:** the exe is not code-signed, so Windows may show "Windows protected your PC". Click **More info → Run anyway** only if the SHA-256 matches the published value. If you prefer, build it yourself from source (below).

Requirements: Windows 10 version 2004 or later / Windows 11, 64-bit.

### Keyboard shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl+Alt+P` | Toggle the curtain |
| `Ctrl+Alt+Plus/Minus` | Brightness up/down (target monitor). On layouts where AltGr = Ctrl+Alt, only **left** Alt triggers it, so AltGr characters keep working. |
| `Ctrl+Alt+Arrow` | Move the foreground window to the neighbouring zone / monitor |
| `Ctrl+Alt+G` | Auto-arrange windows on that monitor |
| Hold `Ctrl` while dragging | Show zones; drop to snap |
| Double `Ctrl` while dragging | Auto-arrange windows on that monitor |

## Build from source

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) (a per-user install without admin rights works: `dotnet-install.ps1 -Channel 10.0 -InstallDir <folder>`, then set `DOTNET_ROOT=<folder>`).

```bat
yayinla.cmd
```

or directly:

```bat
dotnet publish EkranPerdesi.csproj -c Release -o publish\release
dotnet build-server shutdown
```

The result is a single self-contained `publish\release\EkranPerdesi.exe` (~49 MB, compressed, ReadyToRun). Trimming is intentionally off because Windows Forms does not support it. For quick development builds use `dotnet build`.

To test without touching your real settings, point the app to another folder with the environment variable `EKRANPERDESI_AYAR_DIZINI`. The log file is `EkranPerdesi.log` in the settings folder.

## Where the source code came from (honest note)

The original source code of this tool was lost; only the author's own published 1.1.0 executable remained. The code in this repository was **recovered by decompiling that executable with ILSpy**, made buildable again, and then fixed and improved (1.2.0, 1.2.1). Because of that, some names and structure look machine-generated and original comments are missing. The work was done with AI coding assistants at the author's request. A detailed (Turkish) review of the recovery, the 18 bugs fixed and what was and wasn't verified is in [docs/INCELEME.md](docs/INCELEME.md).

## macOS port (experimental)

[`mac/`](mac/) contains an **experimental, untested** Swift (SwiftPM) MVP of the curtain + brightness features for macOS 13+. It has never been compiled or run on a Mac. See [mac/README_MAC.md](mac/README_MAC.md).

## Contributing, security, license

- [CONTRIBUTING.md](CONTRIBUTING.md) · [SECURITY.md](SECURITY.md) · [CHANGELOG.md](CHANGELOG.md)
- License: [MIT](LICENSE) © 2026 Yunus Emre Ekinci
