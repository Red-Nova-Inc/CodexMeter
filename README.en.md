# CodexMeter

[简体中文](README.md) · [Changelog](CHANGELOG.md) · [Downloads](https://github.com/Red-Nova-Inc/CodexMeter/releases)

An independent personal Windows quota meter that sits beside the ChatGPT desktop window.

![Animated dock mascot, synthetic readings](docs/mascot.gif)

## Features
- Local authenticated Codex allowance reads: 5-hour and weekly windows, including weekly-only plans, with honest cached/unknown states.
- Countdown, 1/7/30-day trend, projected weekly remainder and full short-quota equivalents (adjustable empirical exchange ratio, default 6.5; not an official rate).
- Nonactivating dock follows a recognized foreground ChatGPT desktop window; click to open dashboard. Light, dark and automatic appearance, separate customizable palettes.
- Blinks, glances and little tilts of the icon mascot; respects Windows animation settings, optional.
- Optional Launch with ChatGPT, off by default. Tibo public reset heads-ups/notices distinguished from account observations.
- English and Simplified Chinese, DPI-aware layout, tray alerts and explicit local history import.

![Dashboard with synthetic readings](docs/dashboard.png)

## Install
1. Windows 10/11 with .NET Framework 4.7.2+ and the official authenticated Codex CLI (PATH or OpenAI/Codex/bin). Download a portable ZIP from Releases, verify its SHA-256, and extract to a lasting folder. The EXE is unsigned. Treat Windows security prompts with care.
2. Exit older running instances from the tray. Start `CodexMeter.exe`, or run `Preview-English.cmd` / `Preview-Chinese.cmd` for an offline synthetic demo.
3. Forecast & alerts: choose history lookback, alert threshold, refresh every 30/60/90/180 seconds (default 180), with progressive failure backoff. Confirm same account before importing historical quota events.
4. Dock settings: placement, light/dark/auto, two sets of individual colors and mascot option. Closing the dashboard hides it; use Exit to stop.
5. Startup settings → Launch with ChatGPT → Save is opt-in, per Windows user. At logon only an offline watcher runs; the meter begins when a recognized desktop host appears. Exiting the meter manually suppresses restart in that window session. Closing GPT leaves the meter running.
6. The dashboard footer links to this repository and the [Bilibili profile](https://space.bilibili.com/79623209).

## Uninstall
Disable Launch with ChatGPT first, exit, then remove the extracted folder. If the executable was already removed, open Win+R → `shell:startup` and remove only `CodexMeter - Launch with ChatGPT.lnk`. Move/upgrades require re-linking from the new location. Remove `%LOCALAPPDATA%\CodexMeter-Alpha069` manually only if no longer needed. Existing old state is migrated read-only; older folders aren't changed.

## Privacy
- Live quota uses the installed official Codex CLI subprocess in app-server mode and `account/rateLimits/read`. The meter does not directly read credentials, email, or ChatGPT conversations. The authenticated CLI can use the network under OpenAI's terms.
- Optional import reads local Codex event files on explicit request and only retains quota timestamps, remaining quotas, window duration/reset and recognized plan labels for token_count events. Other records are skipped as bytes; no conversation text is retained or transmitted. Preview and same-account confirmation are required because these records lack a reliable account identifier. Up to 32 recent days are stored locally; conflicting timestamps are excluded.
- Public announcements poll the third-party `https://codex-reset.com/api/feed` about every 15 minutes, sending an ordinary request but not account data or credentials. The provider receives regular connection metadata (IP, User-Agent). It is not an official source. Public posts aren't individually verified against X on each poll.
- Automatic appearance checks at most three verified draggable title-bar pixels of a recognized foreground desktop window, no screen capture or conversation reading, then explicit DWM caption and Windows appearance fallback. No keyboard hook or pointer capture.
- External links open only on click. Watcher is offline while waiting. Settings and quota history stay local.

## Limitations
Separate overlay, not a native ChatGPT plugin; browser tabs are not recognized. Customized title bars can differ from chat appearance. Weekly-only UI exercised with test data, not a real Pro account. Cached data is not live; trends are estimates with coverage disclosed. Reset keyword classification can miss or misclassify posts; published time is not reset time, estimated deadline requires an explicit supported timezone. Public announcement does not establish a reset for your account. Startup depends on Windows Startup settings and a stable executable path; physical reboot has not been tested.

## Build from source
Open Windows PowerShell in src and run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1` (process-scoped, no permanent policy change). Uses installed .NET Framework compiler and generates `src\CodexMeter.exe` and `src\assets\CodexMeter.ico`. No NuGet dependencies. Byte-for-byte reproducibility is not promised because PE timestamps, compiler and GDI versions can differ.

Offline QA: run `& .\CodexMeter.exe --self-test | Out-Host`; one at a time repeat with `--footer-tests --about-tests --startup-tests --mascot-tests --theme-tests --refresh-tests --habit-tests --window-tests --import-tests --dock-tests --zorder-tests --portrait-tests --dpi-tests --alpha-tests`. Startup QA uses isolated desktop and temporary shortcuts; does not register actual startup. Screenshots in docs are synthetic demo data, not captured conversations.

## Disclaimer
Independent personal project. Rights to third-party images and trademarks remain with their respective owners; use them with appropriate permissions. No code license has been selected; public visibility alone does not grant permission to copy, modify or redistribute.
