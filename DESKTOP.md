# GLASS desktop workspace

## What the desktop layout adds

- Persistent left navigation for Home, Tabs, Bookmarks, History, Library, Workspaces, and Settings.
- A live tab strip with one-click reopen and independent close controls.
- Address/search field, back/forward controls, refresh, and quick access.
- Recently closed tabs on the home screen, with one-click restore.
- Workspace cards and local tab metadata grouped by space.
- Bookmarks and history remain in the browser's local storage.
- Private mode keeps its tab list in memory and clears it when the mode exits.

## Keyboard

| Shortcut | Action |
| --- | --- |
| Ctrl/Cmd + L | Focus and select the address/search field |
| Ctrl/Cmd + T | Focus a fresh address/search field |
| Ctrl/Cmd + Shift + E | Open the saved tab manager |
| Ctrl/Cmd + Shift + T | Restore the most recently closed tab |
| Ctrl/Cmd + 1…9 | Open the corresponding saved tab |

## Privacy boundary

Private mode prevents GLASS from adding those visits to its own saved tabs and history. It does **not** make the external host browser, websites, network, DNS provider, or internet service provider forget the visit. This is a local workspace privacy feature, not a network anonymity tool.

## Important platform boundary

This is a responsive web/PWA browser workspace. On desktop, opening a website launches it in a separate tab in the host browser. The PWA cannot reliably render arbitrary third-party sites inside its own content area because many sites block iframe embedding. A standalone Windows browser with its own WebView2/Chromium engine, native tab strip, downloads, permissions, and profiles is a separate native desktop application and is not represented as finished here.
