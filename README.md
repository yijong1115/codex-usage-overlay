# Codex Usage Overlay for Windows

A small, unofficial Windows companion showing your remaining **five-hour** and **weekly** Codex allowance above the profile area. Includes a sleeping cat, custom images, automatic ring colours, reset details and light/dark appearance.

This project is independent of OpenAI and does not modify the Codex application.

**Quick setup:** [Install with Codex](#option-1-install-with-codex-quick) · [Download manually](#option-2-download-and-run-manually)

## What's new in v1.1.0

- Frosted glass styling across the card, usage details and Settings, with native Windows blur where supported and readable solid fallbacks.
- A cleaner details popup: compact status badge, prominent reset countdown, available-reset count and aligned expiry dates/times.
- Click outside the popup to close it. Clicking the same ring or pressing Esc still closes it; hovering opens nothing.
- The latest default position sits higher in the left rail. Fresh installs and both position-reset controls use the same placement. Existing preferences are retained.
- The shared download contains the default cat and sample screenshots, with no account data, personal images or saved preferences.

## Screenshots

| Slim widget | Image settings | Click for usage details |
| --- | --- | --- |
| <img src="docs/preview.png" width="88" alt="Slim cat widget with five-hour and weekly usage rings"> | <img src="docs/settings.png" width="330" alt="Image settings with cat preview, recommended image dimensions, chooser and Save button"> | <img src="docs/usage-details.png" width="250" alt="Usage details showing sample remaining allowance, reset time and available reset expiry dates"> |

All pictures use **sample usage and reset information**. Your own percentages, reset counts and dates will differ. Click a picture to view it at full size.

## Installation options

### Option 1: Install with Codex (quick)

Let Codex handle the download and setup on your Windows computer:

1. Open a **local Codex chat** on the Windows computer where you want the widget.
2. Copy the request below, paste it into Codex, and send it.
3. Let Codex check the requirements, verify the release checksum, extract the portable folder and launch the widget. Approve download/file/launch access if your permission settings ask for it.

```text
Install and launch this Windows widget for me:
https://github.com/yijong1115/codex-usage-overlay
Follow its README and keep Windows startup disabled.
```

You can also paste the repository link and say **“Install this widget for me.”** The installation request gives Codex a clear task; a link by itself may only prompt a repository review. This needs a local agent with file, command and internet access, not a cloud-only chat. Your own Codex desktop sign-in is used, and Windows x64/.NET requirements still apply. No API key is needed, and startup stays off unless you explicitly enable it.

Codex may ask for approvals according to the user's current settings; this option does not bypass them. See the [official OpenAI documentation on permissions](https://learn.chatgpt.com/docs/permission-modes).

### Option 2: Download and run manually

**[Download the Windows x64 portable ZIP](https://github.com/yijong1115/codex-usage-overlay/releases/latest)**

1. Install the official **Codex desktop app for Windows** and sign in with your own ChatGPT account.
2. Download `CodexUsageOverlay-1.1.0-windows-x64.zip` from Releases. Extract the whole folder somewhere writable and permanent, such as a folder under your Documents. Do not run it inside the ZIP.
3. Double-click **Start.cmd**, or open `out\CodexUsageOverlay.exe`.
4. Bring the Codex main window to the front. The card appears near the bottom-left profile area. The first account/usage check may take a few seconds.

Requires Windows x64 and the .NET Framework 4.8.1 desktop runtime. Tested on Windows 11 x64. No Python, Node, SDK, API key or administrator access is needed to run the portable build. ARM and older Windows versions are not tested. Executables are unsigned; source is provided so you can inspect and build them yourself.

Keep `out` and `assets` together in the extracted folder. Each person uses their **own** Codex account; this download contains no account or sign-in details. Startup is **off by default**.

### Update an existing installation

1. Right-click the widget or its notification-area icon and choose **Quit**.
2. Keep a backup of your existing folder, then extract the new release and copy its contents into that same installation folder, replacing the supplied files.
3. Keep your existing `data` folder to preserve your image, appearance and position. The release does not contain a `data` folder.
4. Run **Start.cmd** again. Keeping the same folder also keeps an existing startup shortcut valid.

Saved positions are not automatically moved. To adopt the new default, use the notification-area menu → **Restore default position**, or Settings → Position → **Reset position**, then **Save**.

## Controls

| Action | What it does |
| --- | --- |
| Click a percentage | Opens its reset time, last-check status and available usage-limit resets with expiry dates |
| Click the same percentage again | Closes those details |
| Click outside the details | Closes the details while the click continues to its destination |
| Press Esc | Closes usage details or cancels Settings |
| Click the cat or your custom image | Opens Settings on the Image tab |
| Right-click the card | Settings, Refresh now, Reposition card, Pause / resume or Quit |
| Right-click its icon near the Windows clock | The same controls, default-position reset, startup and uninstall |

Hovering does not open details. The widget hides when Codex is minimized or another app is active. Mouse clicks do not leave a blue selection outline; keyboard navigation retains a focus cue.

**To close:** right-click → Quit. **To reopen:** run Start.cmd again. **To hide temporarily:** Pause display; use the notification-area icon to Resume display.

## Make it yours

Settings has **Appearance**, **Image** and **Position** tabs. Preview on card tries your changes; Save keeps them and Cancel restores the previous appearance.

The default appearance uses soft glass tints, reflective edges and rounded content surfaces. On supported Windows 11 versions (build 22621 or later), usage details and Settings use the Windows Desktop Acrylic backdrop for real background blur. Windows can make inactive windows, including the non-activating slim card, more opaque. High contrast, disabled Windows transparency or unavailable compositor effects use a solid, readable fallback. Blur is composed by Windows; the widget does not capture the screen or run a software blur loop.

- Choose System, Light or Dark and a Slim, Readable or Custom size.
- Rings follow the displayed percentage **remaining**: **70–100% green**, **30–69% yellow**, **below 30% red**. Threshold colours can be customised. Turn off Automatic ring colours for fixed per-ring colours.
- Choose a PNG, JPEG or ICO image. **300 × 200 px with a transparent PNG background is recommended**; other sizes resize to fit. Maximum 4096 × 4096 px and 10 MB. A local copy is kept; your original stays untouched.
- Save & move card lets you drag it. Release to save. Reset position returns it above the profile. Fine-tune position gives exact offsets.
- Selecting None hides the image; right-click the card to reopen Settings.

The card is positioned relative to the Codex window. Different app layouts, zoom settings or larger custom sizes may need repositioning. If it disappears after a position change, use the notification-area icon → Restore default position.

The v1.1.0 default uses a left offset of **6.4** and a bottom gap of **146.4** logical pixels, measured from the Codex window's client area. These distances scale with Windows display scaling. Reset position changes only these offsets; your image, theme and card size are preserved.

## What the numbers mean

Both rings show **remaining allowance**, not tokens used. Reset times use your local timezone. While active, usage normally refreshes every 60 seconds, on supported notifications, on resume and near a reported reset. You can also choose Refresh now.

An unavailable value appears as `—`, not zero. A successful read older than 150 seconds becomes stale. Reaching a reset time does not automatically fill a ring; the next successful read confirms the allowance.

The widget starts a hidden copy of the **official installed Codex app-server**, communicating through private stdin/stdout. It reads account and rate-limit metadata. It makes no model requests and does not spend model tokens or reset credits. The official Codex process handles sign-in and contacts OpenAI normally. The separate helper adds some RAM usage; its memory footprint depends on the local environment. After about a minute inactive the helper closes; Quit closes the companion and its helper.

### Available usage-limit resets

Usage details show the available reset count and the expiry dates provided by Codex, in your local timezone. Dates are ordered soonest first. An explicit non-expiring reset says **No expiry**; missing expiry information says **Expiry unavailable**. A missing reset count says **Unavailable**, not zero. The widget only displays this information; use Codex's own usage settings to redeem a reset.

Older Codex versions or count-only responses may omit expiry dates. Expired or stale metadata is not presented as a current count; use Refresh now to check again. The backend may provide fewer detail rows than the total count, and the compact popup displays up to five expiry rows.

The widget checks stable account/workspace identifiers around each quota read but cannot independently confirm which account is selected inside the desktop UI. Usage and resets come from the local Codex sign-in. Account labels are kept out of the popup; this does not add independent verification of the selected desktop account.

This integration depends on the installed Codex app-server protocol. A future Codex update may require a widget update. Missing or unverifiable source identity hides the readings rather than presenting an old account's allowance.

## Optional startup and removal

Enable **Start at Windows sign-in** in Settings or the notification-area menu. This creates one per-user Windows Startup shortcut and applies immediately. It starts the widget silently at your next sign-in and waits for Codex; it does not start Codex itself. Keep the folder in place. If you move it, enable startup again to repair its target.

To remove it, choose **Uninstall…** from the notification-area menu. This removes only its own startup shortcut, exits, and lets you keep or remove local preferences and copied images. Then delete the extracted folder if you no longer need it. Codex and unrelated startup entries are untouched.

## Build from source

Download this repository through **Code → Download ZIP**, or:

```powershell
git clone https://github.com/yijong1115/codex-usage-overlay.git
cd codex-usage-overlay
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\run-tests.ps1
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\build.ps1
```

The scripts use the installed .NET Framework compiler and WPF; there are no NuGet dependencies. `RemoteSigned` applies only to that PowerShell process. Downloaded scripts may require review and file unblocking under your Windows policy. Do not change machine-wide security settings for this widget. Quit the overlay before rebuilding its executable.

To create a portable ZIP from a clean source checkout:

```powershell
powershell -NoProfile -ExecutionPolicy RemoteSigned -File .\package.ps1 -Version 1.1.0
```

Packaging copies an explicit file list, including default art but **no `data` directory, settings, imported images, logs or test fixtures**. SHA-256 checksums are supplied with releases. See [PRIVACY.md](PRIVACY.md) for the data flow and publication exclusions and [docs/TESTING.md](docs/TESTING.md) for verification limits.

## Copy this to your AI assistant

```text
Help me set up this Windows widget:
https://github.com/yijong1115/codex-usage-overlay

Read README.md and PRIVACY.md first. Check that this is a suitable Windows
x64 machine with the official Codex desktop app and .NET Framework 4.8.1.
Review the source, then download the portable ZIP from this repository's
Releases and verify its published SHA-256, or build from source with the
included scripts. Extract the complete folder before launching it.
Use my own existing Codex sign-in; do not ask for API keys or copy anyone
else's credentials. Do not change machine-wide security settings, modify
Codex, or enable Windows startup unless I ask. Explain how to launch,
customise, quit and remove it.
```

Repository link to share: **https://github.com/yijong1115/codex-usage-overlay**

## Licence

[MIT](LICENSE). Code may be used, modified and redistributed under that licence. The bundled cat is AI-generated. Codex and OpenAI names belong to their respective owners.

