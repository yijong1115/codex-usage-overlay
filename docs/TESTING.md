# Verification and limitations

## v1.2.0 · 12 December 2026

The Windows 11 x64 build passed **96 tests** with .NET Framework 4.8.1. Settings checks cover the sample preview, colour validation, layout-specific controls, paging and Save access at minimum window size. The title-bar test checks that the expanded and compact widget retain a transparent window and clear corner pixels in light and dark mode. Native acrylic remains available for details and Settings. Other coverage includes title-bar clearance, automatic resizing, per-monitor scaling calculations, compact mascot clicks, native WPF hit testing, both allowances in one panel, settings preview and cancellation, and loading an older settings file without changing it. The layouts use estimated menu widths for the current desktop design. The tests do not certify every Codex zoom level or monitor combination.

The portable ZIP includes the executable, its configuration, the launcher, the bundled cat, licence, README, privacy notes, this document and eight sample images. Each release receives a separate source and archive privacy check and a SHA-256 checksum.

### Previous release · v1.1.0

Version 1.1.0 passed **84 dependency-free tests** on Windows 11 x64 with .NET Framework 4.8.1. Coverage includes the quota/account identity boundary, reset availability and expiry dates, structured popup states, outside-click cleanup, native glass eligibility/fallback, text contrast, settings/startup ownership, fresh default placement and preservation of saved custom positions. That version used a vertical layout with defaults of 6.4 logical pixels from the left and a 146.4 logical-pixel bottom gap. Tests do not change the user's saved settings or Windows startup entry.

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

To reproduce the documentation images, run these commands after the tests. Output goes to `out`. The examples use the bundled image, sample percentages and synthetic reset dates. The visual checks cover the widget content, excluding the native Windows title bar and desktop blur.

```powershell
.\out\OverlayTests.exe --render-card Light
.\out\OverlayTests.exe --render-card Dark
.\out\OverlayTests.exe --render-card Light Compact
.\out\OverlayTests.exe --render-card Light Floating
.\out\OverlayTests.exe --render-settings Appearance Dark
.\out\OverlayTests.exe --render-settings Image Light
.\out\OverlayTests.exe --render-settings Position Light
.\out\OverlayTests.exe --render-details Light
```

The tests use synthetic accounts and project-local fixtures. They do not sign in, log out, make model requests or alter real Windows startup entries. Native probes are opt-in commands, separate from the normal test suite.

