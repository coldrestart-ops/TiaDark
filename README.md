# TiaDark

A dark theme for Siemens TIA Portal V21 on Windows.

TiaDark is a small overlay program. It reads the TIA Portal window, recolors it dark and shows the result on top. Old-style icons are replaced by one modern icon set. TIA Portal itself, its installed files, settings and projects are not changed.

**With TiaDark:**

![TIA Portal V21 with TiaDark](docs/after.png)

**The same view without TiaDark:**

![TIA Portal V21 without TiaDark](docs/before.png)

## Features

- Dark editors, trees, tables, menus and dialogs, with pure white text
- One modern icon design in all states (normal, hovered, pressed, selected, disabled)
- HMI screens, color samples and device pictures keep their original colors
- The Portal view start screen is left as it is
- Display scaling 100, 125, 150, 175 and 200 %, also when the scale changes while TIA runs or TIA sits on a monitor with another scale
- Win+F12 switches the theme on and off; a moon button in the TIA title bar does the same
- Optional start with Windows

## How it works

1. TiaDark finds the TIA Portal windows and takes a picture of them about every 10 to 30 ms, more often right after mouse or keyboard input.
2. Each picture is recolored: light panels become navy, text becomes white, lines and selections get calm dark colors. Things whose colors carry meaning (HMI screens, color samples, device pictures, status colors) are left as they are.
3. Old icons are recognized by a few sample points of color and shape and redrawn in one modern style. The new icons are drawn in code; no Siemens images are stored.
4. The result is shown in a click-through window exactly over TIA. Only the parts that changed are redrawn, usually within 10 to 30 ms.

## What it does on your PC

- Reads the picture of the TIA Portal windows (like a screenshot) and draws the dark version in its own window on top. Mouse and keyboard go straight to TIA.
- Does not change TIA Portal, its installed files, its settings or your projects, and does not need administrator rights.
- No network access: nothing is downloaded or sent anywhere.
- Writes only: its own files in the install folder, a Start menu shortcut (and a desktop one if you ask), an error log `TiaDark.log` next to the program, and the value `TiaDark` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` if you turn on "Start with Windows".
- Uninstall from Windows Settings > Apps, or run `Uninstall.exe /U`; it removes all of the above.

The full source is in `src\`; you can build the program yourself (see Build).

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

## Tested on

- TIA Portal V21 with English user interface, Windows 11 (24H2) in a Hyper-V virtual machine, one monitor.
- Display scaling 100, 125, 150, 175 and 200 %, including changing the scale while TIA runs.
- Offline and online with S7-PLCSIM Advanced: LAD, FBD, SCL, STL, GRAPH and CEM blocks, data blocks, watch and force tables, device and network view, diagnostics, traces, HMI editors, Safety pages, most menus and dialogs.

## Not tested and known weak spots

- Other TIA Portal versions, other TIA user interface languages, Windows 10.
- A real PLC and real hardware; Safety online functions, firmware update, factory reset, executed forcing.
- Two physical monitors with different scales (only simulated by changing the scale while TIA runs); scales other than the five above.
- Icons TiaDark does not know stay in their original style. The same goes for icons cut off at the left or right edge of a list.
- Scroll bars and the zoom box inside an HMI screen editor stay light (that part is drawn by a browser).
- It costs some PC power: about 10 % of one CPU core at rest and 300 to 450 MB of memory.
- Screen recorders and screen sharing see the dark picture; TIA itself is unchanged underneath.

If something looks wrong, Win+F12 shows the original TIA at once. Bug reports with a screenshot are welcome as GitHub issues.

## Disclaimer

TiaDark is an independent project and is not affiliated with, endorsed by or supported by Siemens AG. SIMATIC and TIA Portal are trademarks of Siemens AG. Use at your own risk.
