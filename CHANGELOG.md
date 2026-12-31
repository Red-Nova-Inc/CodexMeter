# Changelog

## 0.6.14

- Cross-check the latest completed reset shown by both trackers with the primary API's rollout post ID and UTC timestamp. Recover confirmed resets missing from the structured feed.
- Preserve previously cross-checked records across temporary page failures and expiry; explicit retractions or conflicting corrected evidence still take precedence.
- Do not treat announced deadlines or forecasts as confirmed resets. Account-specific reset observations remain separate.

## 0.6.13

- Show verified Tibo announcements, rollouts, and confirmations as distinct states in both panels and both languages. Keep the local account observation separate.
- Apply event revisions, suppress withdrawn posts and stale rollouts, and only show sourced deadlines. Poll public reset news every five minutes.

## 0.6.12-alpha

- Separate **Last Tibo reset** (public reporting) from **Last actual reset** (the first corroborated local observation of a weekly refill). Hover to see the observation interval. A normal 5-hour refresh does not count.
- Recognize NextReset’s own dated confirmation when backed by the original Tibo announcement. Retain a later, independently announced reset even when the tracker grouped both into one event. Day-only promises stay in their source timezone.
- Startup immediately rechecks public reports even when upgrading from a recently refreshed older build. Manual refresh also checks the feeds, with a short debounce. Offline reports are retained.
- Verified local observations stay separate from announcements and optional imported history. When old device readings are shown, their account is explicitly unverified.

## 0.6.11-alpha

- Read verified NextReset events first and use codex-reset.com for fallback. Preserve the last readings if both sources fail.
- Track revisions and withdrawals. Distinguish upcoming deadlines from completed resets, including when a post announces both. Show the source and label Plus-only reports.

## 0.6.10-alpha

- Both panels now list dated upcoming Tibo resets, plus the latest past record, in local time. Deadlines are not treated as confirmed account resets.
- Keep the portrait and its single caption in both languages.

## 0.6.9-alpha
- Added GitHub and Bilibili profile links to the dashboard footer, with copyable URLs in the bilingual About dialog.
- Public-ready source layout, privacy and build documentation.

## Previous highlights
- 0.6.8-alpha: optional per-user startup watcher, disabled by default.
- 0.6.7-alpha: animated mascot (respects system motion settings).
- 0.6.6-alpha: light/dark/auto themes, independent dock colors.
- 0.6.5-alpha: adjustable refresh intervals, history hint and countdown copy.
- 0.6.4-alpha: improved dock z-order for external overlapping windows.
- 0.6.x: bilingual UI, icon and public notice card.
- 0.5.x: opt-in history import and independent rate window shapes.
- 0.4.x: native window-follow overlay and DPI fixes.
