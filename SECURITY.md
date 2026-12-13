# Security Policy

## Supported versions

Only the latest release receives fixes.

## Reporting a vulnerability

Please **do not open a public issue** for security problems. Use GitHub's
[private vulnerability reporting](https://github.com/egici/ekran-perdesi/security/advisories/new) ("Report a vulnerability" on the Security tab) for this repository.
You can expect a first reply within 7 days.

## Notes

- Ekran Perdesi makes no network connections. It installs low-level keyboard and mouse hooks (for hotkeys and the tray-icon mouse wheel) and changes display gamma ramps; it only writes to `%APPDATA%\EkranPerdesi` and, if you enable "Start with Windows", to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.
- Release executables are not code-signed. Always verify the SHA-256 published with the release.
