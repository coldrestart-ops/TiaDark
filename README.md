# TiaDark

A dark theme for Siemens TIA Portal V21 on Windows.

TiaDark is a small overlay program. It reads the TIA Portal window, recolors it dark and shows the result on top. Old-style icons are replaced by one modern icon set. TIA Portal itself, its installed files, settings and projects are not changed.

## Features

- Dark editors, trees, tables, menus and dialogs, with pure white text
- One modern icon design in all states (normal, hovered, pressed, selected, disabled)
- HMI screens, color samples and device pictures keep their original colors
- The Portal view start screen is left as it is
- Display scaling 100, 125, 150, 175 and 200 %, also when the scale changes while TIA runs or TIA sits on a monitor with another scale
- Win+F12 switches the theme on and off; a moon button in the TIA title bar does the same
- Optional start with Windows

## Install

Download `TiaDark_Setup.exe` from the Releases page and run it. It installs per user (no administrator rights) into `%LOCALAPPDATA%\Programs\TiaDark`.

Setup switches: `/S` silent, `/D=folder` install folder, `/A` start with Windows, `/K` desktop shortcut, `/U` uninstall.

The setup is not code-signed, so Windows SmartScreen may warn on first start.

## Build

Requires 64-bit Windows 10 or 11 with .NET Framework 4.x (built in). No Visual Studio needed.

```
build.cmd
```

The output goes to `bin\`.

## Limits

- Tested with TIA Portal V21 only.
- Scroll bars and the zoom box inside an HMI screen editor stay light.
- Safety online functions, real hardware and firmware updates were not tested.

## Disclaimer

TiaDark is an independent project and is not affiliated with, endorsed by or supported by Siemens AG. SIMATIC and TIA Portal are trademarks of Siemens AG. Use at your own risk.
