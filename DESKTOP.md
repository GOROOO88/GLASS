# GLASS desktop workspace

## What the desktop layout adds

- Persistent left navigation for Home, Tabs, Bookmarks, History, Library, Workspaces, and Settings.
- A browser-style tab strip, address/search field, back/forward controls, refresh, and quick access.
- Wide-screen workspace cards and recent activity, with the mobile bottom dock retained on smaller screens.
- Local tab metadata, bookmarks, and history remain in the browser's local storage.

## Keyboard

| Shortcut | Action |
| --- | --- |
| Ctrl/Cmd + L | Focus and select the address/search field |
| Ctrl/Cmd + T | Start a new search tab |
| Ctrl/Cmd + Shift + T | Open the saved tab manager |

## Important platform boundary

This is a responsive web/PWA browser workspace. On desktop, opening a website launches it in a separate tab in the host browser. The PWA cannot reliably render arbitrary third-party sites inside its own content area because many sites block iframe embedding. A standalone Windows browser with its own Chromium engine is a separate native desktop application and is not represented as finished here.
