# GLASS for Windows

Native Windows browser shell using WPF and Microsoft Edge WebView2 (Chromium/Blink).

## Current MVP

- Real web-page rendering inside the desktop app.
- Multiple independent WebView2 tabs, including pop-up links routed into new tabs and session restore after restart.
- Address/search bar, back, forward, reload, keyboard shortcuts.
- Local bookmarks, browsing history, recently closed tabs and session restore stored under %LOCALAPPDATA%\GLASS.
- A native downloads manager with progress, saved download history, collision-safe filenames and quick open-file / open-folder actions. Files are stored under %LOCALAPPDATA%\GLASS\Downloads.
- A redesigned GLASS workspace with a persistent navigation rail, tab strip, address controls, favorites bar and a slide-out settings drawer.
- User settings persisted locally: Midnight / Obsidian / Frost themes, five preset accent colors or a custom HEX color, adjustable panel transparency, comfortable / compact density, optional sidebar and favorites bar, and startup session restore.
- Configurable default search provider: DuckDuckGo, Google, Bing or Brave Search. The new-tab search and address-bar search use the selected provider.
- Ctrl+Shift+T tab restore and a custom GLASS new-tab page.
- HTTP(S)-only navigation; unsupported protocols are blocked in this first MVP.

## Keyboard

- Ctrl+L: focus the address bar.
- Ctrl+T: open a new tab.
- Ctrl+W: close the current tab.
- Ctrl+R: reload.
- Ctrl+J: open downloads.
- Ctrl+,: open GLASS settings.
- Ctrl+Shift+T: restore the most recently closed tab.
- Ctrl+Shift+N: open a private window.
- Ctrl+Tab / Ctrl+Shift+Tab: cycle tabs.
- Ctrl+1…9: select a tab.
- Alt+Left / Alt+Right: back / forward.

## Requirements

- Windows 10 version 2004 or later; Windows 10 22H2 is supported by the selected target.
- Microsoft Edge WebView2 Evergreen Runtime. Edge itself may already have installed it; if WebView2 is missing, install the Evergreen Runtime from Microsoft's official WebView2 page.
- The published build is x64.

## Build

    dotnet restore GLASS-Windows/GLASS.Windows.csproj
    dotnet build GLASS-Windows/GLASS.Windows.csproj -c Release
    dotnet publish GLASS-Windows/GLASS.Windows.csproj -c Release -r win-x64 --self-contained true -o artifacts/windows

The regular browser profile, cookies, history and bookmarks stay on the local PC. A private window uses WebView2 InPrivate mode and does not restore or write browsing history, session tabs, recently closed tabs or download history. Cookies and other site data are discarded after all private windows close. Favorites added in a private window last only for that window. Downloaded files remain on the device, and websites, the selected search provider and network operators can still observe activity. This MVP does not sync browser data to the cloud. Per-site permission UI, password management, extensions and cloud sync are not claimed as implemented yet.

