<div align="center">

<img src="PhotonTray/PhotonTray.ico" alt="PhotonTray Icon" width="72">

# PhotonTray

**Instant hardware brightness & contrast right from your taskbar.**

A lightweight, Windows 11-native system tray utility for DDC/CI monitor control with customizable global hotkeys.

[![Release](https://img.shields.io/github/v/release/ghostrager1990/PhotonTray?color=0078D4&style=flat-square&logo=github)](https://github.com/ghostrager1990/PhotonTray/releases)
[![CI](https://img.shields.io/github/actions/workflow/status/ghostrager1990/PhotonTray/build.yml?branch=main&style=flat-square&label=build)](https://github.com/ghostrager1990/PhotonTray/actions)
[![Platform](https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=flat-square&logo=windows)](https://microsoft.com)
[![.NET](https://img.shields.io/badge/.NET-8.0%20WinForms-512BD4?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue?style=flat-square)](LICENSE)

</div>

---

## ✨ Highlights

| Feature | What It Gives You |
| :--- | :--- |
| **🪟 Windows 11 Fluent Flyout** | Native DWM Acrylic backdrop blur, rounded corners, and dark styling right above your tray. |
| **🖥️ Hardware DDC/CI + Auto HDR** | Adjusts real backlight **Brightness** & **Contrast** when HDR is off—and automatically switches to Windows **SDR Content Brightness** (`DwmpSDRToHDRBoost`) when HDR is on! |
| **🖱️ Smooth Wheel & OSD Toast** | Hover sliders to tweak by `2%`, live `B: XX% | C: XX%` tray tooltip, and non-activating translucent **OSD pill** on hotkey/preset changes. |
| **🌅 Presets & Auto-Schedule** | One-click tray presets (**Gaming 100%**, **Day 80%**, **Evening 50%**, **Night 20%**) plus optional Day/Night time-based brightness scheduling. |
| **🔀 Multi-Monitor & Sync All** | Auto-detects connected displays, updates live on plug/unplug (`DisplaySettingsChanged`), per-monitor hotkey target selector, and **Sync all**. |
| **🔒 Built-In Safety** | Single-instance `Mutex`, proper `DestroyPhysicalMonitors` / `DestroyIcon` cleanup, and safe min/max capability clamping. |

---

## 🚀 Download & Run

Grab the latest build from **[Releases](https://github.com/ghostrager1990/PhotonTray/releases)**:

| Package | Best For |
| :--- | :--- |
| **`PhotonTray-v1.3.0-win-x64-slim.zip`** | Recommended if you already have **.NET 8 Desktop Runtime** |
| **`PhotonTray-v1.3.0-win-x64.zip`** | Standalone — **no `.NET 8` runtime required** |

1. Extract the zip anywhere on your PC.
2. Launch **`PhotonTray.exe`** (left-click the tray sunburst icon to open the flyout).

> [!NOTE]
> **Windows SmartScreen warning?** Because this is a free, open-source solo project without a paid Authenticode certificate, Windows may show *"Windows protected your PC"* on first launch. Click **More info → Run anyway**—all release zips are built transparently from this source code by GitHub Actions, and you can scan any file on [VirusTotal](https://www.virustotal.com/) or build from source yourself.

---

## 🎮 Controls & Shortcuts

| Action | Control |
| :--- | :--- |
| **Open Flyout** | Left-click tray icon |
| **Options & Hotkeys** | Right-click tray icon → **Options** |
| **Re-detect Displays** | Right-click tray icon → **Refresh Monitors** |
| **Fine Tuning** | Hover over slider + Mouse Wheel Scroll |
| **Exit Application** | Right-click tray icon → **Exit PhotonTray** |

---

## 📄 License & Credits

* Licensed under the **[MIT License](LICENSE)**.
* Uses Windows Low-Level Monitor Configuration (`dxva2.dll`), Desktop Window Manager (`dwmapi.dll`), and Win32 hotkey/display APIs (`user32.dll`).
* Iconography sourced via [Pixabay](https://pixabay.com/).
* Developed by **Stanorius**.
