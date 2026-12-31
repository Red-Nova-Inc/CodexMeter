<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/banner-dark.gif">
    <source media="(prefers-color-scheme: light)" srcset="docs/banner-light.gif">
    <img alt="CodexMeter" src="docs/banner-light.gif" width="740">
  </picture>
</p>

---

[简体中文](README.md) · [Changelog](CHANGELOG.md) · [Downloads](https://github.com/Red-Nova-Inc/CodexMeter/releases)

**A Windows Codex quota meter that docks beside your ChatGPT window. Built around the 5-hour allowance that Plus users care about, it helps you make the most of your quota before it resets and automatically keeps an eye on Tibo’s reset news.** A personal third-party tool that doesn’t store your data remotely or modify the ChatGPT client.

![CodexMeter English dock panel](docs/dock-en.png)

## Features
- **Focuses on the 5-hour allowance that Plus users care about, helps you make the most of it before the reset, and automatically keeps an eye on Tibo’s reset news.**

The rest is AI-written nitty-gritty you probably don’t care about.

- Local authenticated Codex allowance reads: 5-hour and weekly windows, including weekly-only plans, with honest cached/unknown states.
- Countdown, 1/7/30-day trend, projected weekly remainder and full short-quota equivalents (adjustable empirical exchange ratio, default 6.5; not an official rate).
- Nonactivating dock follows a recognized foreground ChatGPT desktop window; click to open dashboard. Light, dark and automatic appearance, 12 separately customizable colors in each theme.
- Blinks, glances and little tilts of the icon mascot; respects Windows animation settings, optional.
- Optional Launch with ChatGPT, off by default; at Windows login it waits until ChatGPT appears. Both views list each known upcoming Tibo reset and the latest past entry. “Last Tibo reset” records a public report (with third-party confirmations labeled). “Last actual reset” records the first corroborated device observation of a weekly quota refill; hover for the interval. A 5-hour refill alone never counts. Date-only announcements retain their original time zone.
- English and Simplified Chinese, DPI-aware layout, tray alerts and explicit local history import.

![Dashboard with synthetic readings](docs/dashboard-en.png)

<details><summary>View light and dark settings</summary>

![Light](docs/light.png)
![Dark](docs/dark.png)

</details>

## Install
1. Windows 10/11 with .NET Framework 4.7.2+ and the official authenticated Codex CLI (PATH or OpenAI/Codex/bin). Download a portable ZIP from Releases, verify its SHA-256, and extract to a lasting folder. The EXE is unsigned. Treat Windows security prompts with care.
2. Exit older running instances from the tray. Start `CodexMeter.exe`, or run `Preview-English.cmd` / `Preview-Chinese.cmd` for an offline synthetic demo.
3. Forecast & alerts: choose history lookback, alert threshold, refresh every 30/60/90/180 seconds (default 180), with progressive failure backoff. If the sample is too small, try importing App quota history. Preview and confirm it belongs to the same account first.
4. Dock settings: placement, light/dark/auto, two sets of individual colors and mascot option. Closing the dashboard hides it; use Exit to stop.
5. Startup settings → Launch with ChatGPT → Save is opt-in, per Windows user. At logon only an offline watcher runs; the meter begins when a recognized desktop host appears. Exiting the meter manually suppresses restart in that window session. Closing GPT leaves the meter running.
6. The icons and usernames in the dashboard footer link to this repository and the [Bilibili profile](https://space.bilibili.com/79623209). You can also copy the links from About.

## Uninstall
Disable Launch with ChatGPT first, exit, then remove the extracted folder. If the executable was already removed, open Win+R → `shell:startup` and remove only `CodexMeter - Launch with ChatGPT.lnk`. Move/upgrades require re-linking from the new location. Remove `%LOCALAPPDATA%\CodexMeter-0613` manually only if no longer needed. Existing old state is migrated read-only; older folders aren't changed.

## Privacy
- Live quota uses the installed official Codex CLI subprocess in app-server mode and `account/rateLimits/read`. To guard against account switches, it also uses account/read in memory to derive a per-install salted account marker (using an account ID, or email if no ID is available). Neither raw value is saved or sent to public feeds. The meter does not read credentials or conversations. The authenticated CLI can use the network under OpenAI's terms.
- Optional import reads local Codex event files on explicit request and only retains quota timestamps, remaining quotas, window duration/reset and recognized plan labels for token_count events. Other records are skipped as bytes; no conversation text is retained or transmitted. Preview and same-account confirmation are required because these records lack a reliable account identifier. Up to 32 recent days are stored locally; conflicting timestamps are excluded.
- [NextReset](https://nextreset.org/developers/) distinguishes announcements, rollouts and completed resets. The dashboard and dock show an ongoing rollout with its source post time; an ETA is optional and never counts as confirmation, even after it passes. Revisions and withdrawals update the same event. Without further evidence the rollout row ages out after 24 hours.
- If the primary API still considers a rollout unconfirmed, CodexMeter cross-checks both trackers' latest confirmed-reset web cards against the rollout post and its UTC timestamp. Explicit retractions take precedence; predictions alone never become confirmed resets.
- Public feeds refresh at launch and about every five minutes, with the same minimum interval for manual refresh. [codex-reset.com](https://codex-reset.com/) is the backup. If neither source responds, cached results remain marked. Only normal IP/user-agent metadata is sent; no quotas, identifiers or credentials.
- Automatic appearance checks at most three verified draggable title-bar pixels of a recognized foreground desktop window, no screen capture or conversation reading, then explicit DWM caption and Windows appearance fallback. No keyboard hook or pointer capture.
- External links open only on click. Watcher is offline while waiting. Settings and quota history stay local.

## Limitations
Separate overlay, not a native ChatGPT plugin; browser tabs are not recognized. Customized title bars can differ from chat appearance. Weekly-only UI exercised with test data, not a real Pro account. Cached data is not live; trends are estimates with coverage disclosed. Backup-feed text classification can miss or misclassify posts; published time is not reset time, estimated deadline requires an explicit supported timezone. Public announcement does not establish a reset for your account. Startup depends on Windows Startup settings and a stable executable path; physical reboot has not been tested.

## Build from source
Open Windows PowerShell in src and run `powershell -NoProfile -ExecutionPolicy Bypass -File .\Build.ps1` (process-scoped, no permanent policy change). Uses installed .NET Framework compiler and generates `src\CodexMeter.exe` and `src\assets\CodexMeter.ico`. No NuGet dependencies. Byte-for-byte reproducibility is not promised because PE timestamps, compiler and GDI versions can differ.

Offline QA: run `& .\CodexMeter.exe --self-test | Out-Host`; one at a time repeat with `--lifecycle-tests --reset-observation-tests --provider-tests --footer-tests --about-tests --startup-tests --mascot-tests --theme-tests --refresh-tests --habit-tests --window-tests --import-tests --dock-tests --zorder-tests --portrait-tests --timeline-tests --dpi-tests --alpha-tests`. Startup QA uses isolated desktop and temporary shortcuts; does not register actual startup. Screenshots in docs are synthetic demo data, not captured conversations.

## Disclaimer
Independent personal project. Rights to third-party images and trademarks remain with their respective owners; use them with appropriate permissions. No code license has been selected; public visibility alone does not grant permission to copy, modify or redistribute.
