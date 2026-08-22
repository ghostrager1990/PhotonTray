# PhotonTray

**PhotonTray** is a lightweight, Windows 11-native system tray utility for instant monitor Brightness and Contrast control via DDC/CI.

Developed by **Stanorius** ([@ghostrager1990](https://github.com/ghostrager1990)).

---

## Features

- **Windows 11 Fluent Design:** Immersive dark theme with native DWM Acrylic backdrop blur and rounded corners.
- **Hardware DDC/CI Control:** Directly controls monitor internal hardware brightness and contrast without software dimming overlays.
- **Single & Multi-Monitor Support:**
  - Auto-detects connected displays.
  - Multi-monitor dropdown selector + **"Sync all"** mode to adjust all displays simultaneously.
- **Smooth Mouse Wheel Support:** Hover over sliders and scroll to incrementally tweak settings by 2%.
- **Global Customizable Hotkeys:**
  - In-app key recording for Brightness/Contrast (+ / -).
  - Multi-monitor broadcast hotkeys ("ALL").
  - Adjustable step size (1% – 50%).
- **Start with Windows:** Simple one-click startup toggle via options menu.
- **Portable & Single-File:** Zero external dependencies or installation required.

---

## Controls & Shortcuts

| Action | Control |
| :--- | :--- |
| **Open Flyout** | Left-click tray icon |
| **Options & Settings** | Right-click tray icon $\rightarrow$ Options |
| **Exit Application** | Right-click tray icon $\rightarrow$ Exit PhotonTray |
| **Fine Tuning** | Hover over slider + Mouse Wheel Scroll |

---

## Credits & Attributions

- **Iconography:** Application starburst icon sourced via [Pixabay](https://pixabay.com/).
- **DDC/CI Hardware Communication:** Built on the Windows **Low-Level Monitor Configuration API** via `dxva2.dll` (`GetMonitorBrightness`, `SetMonitorBrightness`, `GetMonitorContrast`, `SetMonitorContrast`).
- **Windows 11 Visual Styling:** Powered by the Windows **Desktop Window Manager (DWM)** API via `dwmapi.dll` (`DwmSetWindowAttribute`) for native dark mode, transient acrylic backdrops, and rounded window geometry.
- **Input & Display Management:** Built with standard Windows Forms Win32 P/Invoke layers (`user32.dll` for `RegisterHotKey` and `EnumDisplayMonitors`).

---

## License

MIT License © 2026 Stanorius