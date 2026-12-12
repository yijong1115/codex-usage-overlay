# Codex Usage Overlay for Windows

See your **five-hour and weekly allowance remaining** in the Codex title bar. The widget follows the window as you resize it. When space gets tight, it shrinks to the cat or your own image. Click a ring or the compact icon to see both reset times.

**[Download v1.2.0 for Windows x64](https://github.com/yijong1115/codex-usage-overlay/releases/download/v1.2.0/CodexUsageOverlay-1.2.0-windows-x64.zip)** · [Install with Codex](#install-with-codex) · [Update an existing installation](#update-an-existing-installation) · [Release notes and checksum](https://github.com/yijong1115/codex-usage-overlay/releases/tag/v1.2.0)

| Light | Dark | Compact |
| :---: | :---: | :---: |
| <img src="docs/preview.png" width="246" alt="Light title bar with the sleeping cat, 83% remaining for five hours and 40% for the week"> | <img src="docs/preview-dark.png" width="246" alt="Dark title bar with both usage rings"> | <img src="docs/compact.png" width="48" alt="Compact sleeping cat button"> |

This is an unofficial Windows companion. It runs separately from Codex and leaves the app unchanged. All screenshots use sample data.

## Install with Codex

Open a **local Codex chat on your Windows PC**, copy the following request and send it. The chat needs permission to download files and run local commands. Review any approval prompts.

```text
Install and launch the Windows widget from https://github.com/yijong1115/codex-usage-overlay
Read README.md and PRIVACY.md first. Check Windows x64, .NET Framework 4.8.1
and the official Codex desktop app. Download the latest stable portable ZIP
and its .sha256 file from this repository's GitHub Releases. Verify the hash
before extracting the whole folder. Stop if it does not match.
Use my existing Codex sign-in. Keep any existing preferences and images,
and leave Windows startup unchanged. Show me where you installed it.
```

To share the project, send **[the repository link](https://github.com/yijong1115/codex-usage-overlay)** and ask your friend to paste it into Codex with “Install this widget for me.” A link alone may open a repository review.

## Install manually

You need Windows x64, .NET Framework 4.8.1 and the official Codex desktop app signed in with your own ChatGPT account. Tested on Windows 11 x64. The portable app is unsigned and runs without administrator privileges, an API key or a developer SDK.

1. Download **[CodexUsageOverlay-1.2.0-windows-x64.zip](https://github.com/yijong1115/codex-usage-overlay/releases/download/v1.2.0/CodexUsageOverlay-1.2.0-windows-x64.zip)**. GitHub’s automatic source archives require a separate build.
2. Compare the ZIP’s SHA-256 with the [published checksum](https://github.com/yijong1115/codex-usage-overlay/releases/download/v1.2.0/CodexUsageOverlay-1.2.0-windows-x64.zip.sha256). In PowerShell, run `Get-FileHash .\CodexUsageOverlay-1.2.0-windows-x64.zip -Algorithm SHA256` in the download folder. Stop if the hashes differ.
3. Extract the whole **CodexUsageOverlay** folder to a writable location, such as Documents. Keep `assets` and `out` together. Double-click **Start.cmd** or run `out\CodexUsageOverlay.exe`.
4. Bring the Codex main window to the front. Look at the **top centre** of the title bar. The first check can take a few seconds. Startup at Windows sign-in is off by default.

### Update an existing installation

1. Right-click the widget or its icon near the Windows clock and choose **Quit**. Back up your installation folder.
2. Download and verify the new ZIP as above. Extract it separately, then copy the **contents** of its `CodexUsageOverlay` folder into your existing folder. Replace the supplied files and **keep your existing `data` folder**. It holds your preferences, custom image copies and startup ownership marker.
3. Run **Start.cmd** again. Keeping the same folder preserves an existing startup shortcut.

**Upgrading from v1.1.0 or earlier?** Your widget now starts in the title bar. To use the vertical layout again, choose **Settings → Position → Floating card → Save**. Your previous size and offsets are still available.

## Usage and resets

| Usage details | How to read the widget |
| :---: | --- |
| <img src="docs/usage-details.png" width="300" alt="Both allowances with countdowns, local reset times and three available reset expiry dates"> | **5h** and **Week** show the percentage remaining. By default, green means 70–100%, yellow means 30–69% and red means below 30%.<br><br>**Resets in** counts down to the next scheduled refresh of that allowance. Times use your local timezone.<br><br>**Usage resets** lists available reset credits and up to five expiry dates, soonest first. Redeem them in Codex. The widget cannot spend them. |

Click a ring to highlight its row in the combined panel. Click the same ring again, click outside, use the close button or press **Esc** to dismiss it. Hovering never opens the panel.

A dash (—) means the current amount is unavailable. A missing reset count shows **Unavailable**. **No expiry** means Codex explicitly reported a non-expiring credit. **Expiry unavailable** means the date was missing. Some versions of Codex provide only the count.

## Customise your widget

Click the **cat or your image** when both rings are visible. In compact mode, click the icon to open usage details, then click the **gear**. You can also right-click the widget and choose **Settings**.

| Appearance | Image | Position |
| :---: | :---: | :---: |
| <img src="docs/appearance.png" width="280" alt="Dark appearance settings with the ring colour thresholds and Windows startup switch"> | <img src="docs/settings.png" width="280" alt="Image settings with a preview of the sleeping cat and recommended dimensions"> | <img src="docs/position.png" width="280" alt="Position settings with automatic title-bar display selected"> |

The miniature **Preview** updates as you edit and uses sample percentages. **Preview on card** tries the changes on your actual widget. Choose **Save** to keep them or **Cancel** to restore your previous appearance. The Windows sign-in switch applies immediately.

- **Appearance** follows Windows by default. Choose Light or Dark to override it. Edit the threshold colours or turn off **Automatic ring colours** to pick a fixed colour for each ring.
- **Image** accepts PNG, JPEG or ICO up to 4096 × 4096 px and 10 MB. A **300 × 200 px transparent PNG** works best. The widget scales a local copy to fit. Choose **None** to hide the image when expanded. Compact mode keeps a built-in icon for access to details.
- **Position** lets you switch layouts and adjust the display mode. The widget uses a translucent fill, transparent corners and no drop shadow. Settings and details can use Windows 11 Desktop Acrylic. High contrast and disabled transparency use solid fills.

### Layouts

| Mode | Behaviour |
| --- | --- |
| **Title bar → Automatic** | Centres the rings and switches to the compact icon as the window narrows. This is the default. |
| **Title bar → Always expanded** | Keeps the rings visible while they fit. The widget can shift off-centre or collapse to avoid the menus and window controls. |
| **Title bar → Always compact** | Shows only the mascot or built-in icon. Click once for both allowances and again to close. |
| **Floating card**<br><img src="docs/floating.png" width="44" alt="Vertical floating card"> | Choose Slim, Readable or Custom size. Enter exact offsets, or select **Save & move card** and drag the widget. Release to save the position. Choose **Reset position** and **Save** to return to the title bar. |

## Pause, quit or reopen

- **Pause** via the right-click menu. To resume, right-click **Codex Usage Overlay** near the Windows clock and choose **Resume display**.
- **Quit** from either menu. Reopen the widget by running **Start.cmd** in the extracted folder.
- **Start at Windows sign-in** is optional. Enable it in Settings or the notification-area menu. It creates one per-user shortcut and waits for Codex to open. If you move the folder, enable startup again to repair the shortcut.
- **Uninstall…** in the notification-area menu removes the widget’s own startup shortcut and offers to remove local settings and copied images. You can then delete the extracted folder. Original images and Codex stay on your computer.

### If the widget is missing

Bring the main Codex window to the front and widen it. The overlay hides when Codex is minimised, another app is active or the title bar is too narrow. Check the hidden icons near the Windows clock for **Codex Usage Overlay**. Try **Resume display**, **Refresh now** or **Restore default position** as appropriate. If the icon is absent, run **Start.cmd**.

The widget estimates available space from window dimensions and display scaling. Unusual zoom levels or a new Codex layout may require a different display mode or the floating card.

## Data and privacy

The companion uses the official installed Codex app-server through private standard input and output. It reads account and rate-limit metadata using the existing local sign-in. It makes no model requests, spends no model tokens and never redeems resets. The official process handles sign-in and its normal network requests.

- While active, usage normally refreshes every 60 seconds, on supported notifications, on resume and near a reset. Use **Refresh now** to check manually. After 150 seconds, old data is marked stale. The next successful read confirms replenishment.
- The widget checks account and workspace identity around each read. It cannot independently verify the account selected in the desktop interface. Account labels stay out of the popup. Missing or unverifiable identity hides the readings.
- The helper uses additional memory and closes after about a minute of inactivity. Quitting the widget also closes its helper. A future change to the Codex app-server protocol may require a widget update.

See [Privacy and local data](PRIVACY.md) for storage, mouse handling and distribution details.

## Build from source

Quit the widget before rebuilding its executable. From PowerShell on Windows, run these commands with Git and the .NET Framework compiler available.

```powershell
git clone https://github.com/yijong1115/codex-usage-overlay.git
cd codex-usage-overlay
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\run-tests.ps1
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
```

The scripts use WPF and the installed .NET Framework compiler with no NuGet dependencies. `RemoteSigned` applies only to that PowerShell process. Review downloaded scripts under your Windows policy. Leave machine-wide security settings unchanged.

To test, build and package the portable ZIP with its SHA-256 file, run the following from a clean checkout of v1.2.0.

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\package.ps1 -Version 1.2.0
```

Packaging copies an explicit list of files and excludes local data, imported images, diagnostics and test fixtures. See [Verification and limitations](docs/TESTING.md).

## Licence

[MIT](LICENSE). The bundled cat is AI-generated. Codex and OpenAI names belong to their respective owners.

