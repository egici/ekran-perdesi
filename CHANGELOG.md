# Changelog

All notable changes to this project are documented here. Dates are YYYY-MM-DD.

## [1.2.1] - 2026-11-11
### Changed
- `Ctrl+Alt+Arrow` moves the window to the neighbouring monitor when there is no zone in that direction (also on monitors without a grid). A maximized window stays maximized on the target monitor.
- The shortcut now moves the current foreground window first (previously the most recently snapped window had priority).

### Known issue
- A maximized window that changed monitors restores to 80% of the target monitor instead of its previous size.

## [1.2.0] - 2026-11-11
Source recovered from the 1.1.0 executable (ILSpy) and fixed. Details (Turkish): [docs/INCELEME.md](docs/INCELEME.md).
### Fixed
- AltGr characters (e.g. `|` on Turkish Q) were swallowed by the `Ctrl+Alt+Minus` hotkey.
- `Ctrl`+click snapped windows into zones without dragging.
- After a crash/kill the screen could stay permanently dimmed (dimmed gamma ramp taken as "original").
- Brightness lost after sleep, lock, RDP or display changes.
- Curtain flashed briefly at every start.
- PerMonitorV2 DPI awareness was never active.
- Corrupt settings file was silently replaced; saves were not atomic; errors were swallowed.
- Hotkey registration failures were silent.
- No log; error dialog storms; possible crash on second-instance signal.
- `Alt+F4` on the curtain quit the whole app (now hides the curtain).
- Mouse hook called Explorer on every wheel event.
- Curtain appeared in `Alt+Tab`.
- Grid polling ran for disconnected monitors.
- Hooks / AppBar registration lost after sleep or Explorer restart.
- A hung window could block the UI thread; cloaked windows were moved.
- "Start with Windows" kept pointing at a moved exe.
- Zone overlay redrawn every 90 ms during drag.
### Changed
- Executable size 129 MB → ~49 MB (no composite R2R, compressed single file, English-only satellite resources).
### Added
- Log file, "Open log file" and version entries in the menu, `EKRANPERDESI_AYAR_DIZINI` override for testing.

## [1.1.0]
- Last release built from the original (now lost) source.
