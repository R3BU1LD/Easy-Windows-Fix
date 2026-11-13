# Easy Windows Fix // ROG-Styled System Repair & Diagnostics Utility

![Platform](https://shields.io)
![Framework](https://shields.io)
![Theme](https://shields.io)

A sleek, Republic of Gamers (ROG)-inspired C# WPF utility for Windows that streamlines essential system diagnostics, image repair, and network troubleshooting into a single, customizable dark-mode terminal.

---

## Key Features

* **1-Click System Repair Actions:**
  * **System File Checker (`sfc /scannow`):** Scans and repairs corrupted or missing Windows system files with live streaming console output.
  * **DISM Image Health (`dism /online /cleanup-image /checkhealth`):** Quickly checks the Windows component store for corruption without typing long command-line flags.
  * **Network Diagnostics (`ipconfig /all`):** Instantly inspects active network adapters, IP configurations, DNS servers, and MAC addresses.
* **Custom Command Runner & Cancellation:** Execute any custom shell command with optional arguments, complete with real-time `stdout`/`stderr` streaming, exit code tracking, and an instant **Cancel** trigger (`CancellationToken`).
* **Smart Auto-Elevation:** Automatically detects whether the app is running with Administrator rights and prompts to seamlessly relaunch elevated (`runas`) when running privileged commands like `SFC` or `DISM`.
* **Built-In Log Viewer & Error Filter:** Automatically saves timestamped execution logs to `%AppData%\EasyWindowsFix\logs`. Includes a dedicated **Logs** tab with a one-click **Errors only** filter that highlights errors and failures in accent colors.
* **Dynamic ROG Theme & Custom Backgrounds:** Features an animated accent color engine, borderless draggable window design, and persistent background image customization (`Themes/Backgroundimage.*` saved via `settings.json`).

---

## Project Structure

```text
Easy_Windows_Fix/
├── Themes/
│   └── Backgroundimage.*       # Custom or bundled theme background artwork
├── MainWindow.xaml             # Borderless ROG-themed dual-pane UI (Output & Logs)
├── MainWindow.xaml.cs          # Async shell runner, auto-elevation & log parser
└── UserSettings.cs             # JSON configuration persistence for custom themes
```

---

## Prerequisites & Setup

1. **Operating System:** Windows 10 or Windows 11 (64-bit).
2. **Runtime / SDK:** [.NET 8.0 Desktop Runtime](https://microsoft.com) (or Visual Studio 2022 with **.NET Desktop Development** workload to compile from source).
3. **Privileges:** Standard user rights work for general commands and log viewing; **Administrator privileges** are required for `SFC` and `DISM` actions (handled automatically by the app's elevation prompt).

---

## Usage Guide

1. **Launch Application:** Open **Easy Windows Fix**.
2. **Run Diagnostics:** Click **Run SFC /scannow**, **Run DISM**, or **Run ipconfig /all** on the left panel (confirm the UAC elevation prompt if prompted).
3. **Monitor & Export:** Watch real-time output in the **Output** tab and click **Save Output** to export a `.txt` report anywhere on your PC.
4. **Inspect Historical Logs:** Switch to the **Logs** tab, select any previous session from the dropdown, and toggle **Errors only** to isolate system warnings or failures.
5. **Customize Appearance:** Click **Choose Background...** to apply your own wallpaper overlay (automatically stored in `%AppData%\EasyWindowsFix\settings.json`).

---

## License

Released under the **GNU General Public License v3.0 (GPL-3.0)**.
