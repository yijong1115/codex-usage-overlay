# Verification and limitations

## v1.1.0 release checks

The current release passes **84 dependency-free tests** on Windows 11 x64 with .NET Framework 4.8.1. Coverage includes the quota/account identity boundary, reset availability and expiry dates, structured popup states, outside-click cleanup, native glass eligibility/fallback, text contrast, settings/startup ownership, fresh default placement and preservation of saved custom positions. Fresh installs and both position-reset actions share defaults of 6.4 logical pixels from the left and a 146.4 logical-pixel bottom gap. Tests do not change the user's saved settings or Windows startup entry.

The portable download includes only the app, default art, licence and public documentation/screenshots. Each release receives a separate source/archive privacy check and a SHA-256 checksum. Earlier native and interaction checks below describe the evidence and its limits; the release does not claim physical testing on every Windows/display configuration.

## Earlier verification

The first public build was tested on Windows 11 x64 with .NET Framework 4.8.1 and the official Codex desktop app. Its 54 dependency-free tests cover quota normalization, reset/freshness behavior, account/workspace identity fencing, bounded JSON-RPC, local settings, startup ownership, image clicks, click-only details toggling, dark-mode error readability and retained mouse-focus outlines.

Native hit testing confirmed the card above Codex at 125% DPI. A temporary foreign-app test confirmed it hides and clears its topmost status, then returns. Light/dark WPF card/details/settings renderings were inspected using synthetic data.

The 5 November 2026 update passes 72 tests, including reset-credit parsing, zero/unknown/partial/expired metadata, removal of account labels from visual and accessible details, click-away dismissal, listener cleanup and ring-switch races. A live read confirmed reset counts and expiry dates through the existing account-identity checks. Real mouse input in a temporary native verification window confirmed that an outside click closes the production popup and also reaches its destination control. Light/dark popup renderings were inspected. This does not certify every mouse driver, monitor layout or desktop interaction.

The 7 November 2026 glass update passes 82 tests. Added coverage checks native backdrop eligibility, opaque fallback, callback cleanup, real DWM attribute read-back and transparent non-layered composition, plus text contrast over bright/dark underlays and during hover/press states. Real native light/dark windows and Settings were inspected; all three window types reported Desktop Acrylic type 3 with transparent composition. Windows can still make inactive acrylic windows solid. Native OS corner geometry is used on compositor-backed frameless windows; unsupported configurations retain the solid fallback. High-contrast and disabled-transparency policy paths were tested without changing the user's Windows settings. No cross-machine performance claim is made.

Pure placement tests cover negative monitor origins and 125/150/200% DPI calculations. Mixed-monitor hardware, Windows high contrast, ARM and older Windows were not physically tested. Live automated dropdown/mouse/keyboard traversal was unavailable in the original test environment; semantic WPF tests and static template review were used. Actual resource use varies; no cross-machine CPU/RAM benchmark is claimed.

Window layout/zoom changes may need recalibration. The selected desktop account is not independently verified; usage and resets come from the local Codex sign-in. An update received while a quota read is in flight may wait for the next normal poll. Future Codex protocol or package identity changes may require maintenance.

## Commands

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\run-tests.ps1
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
```

The tests use synthetic accounts and project-local fixtures. They do not sign in, log out, make model requests or alter real Windows startup entries. Native probes are opt-in commands, separate from the normal test suite.

