# GLASS

GLASS is a personal, mobile-first browser experience with a Liquid Glass-inspired interface.

## Current foundation
- Responsive iPhone home screen and floating navigation dock
- Desktop workspace with persistent sidebar, tab strip, address/search bar, navigation controls, and wide-screen layout
- Unified web search entry point
- Workspace cards for Gaming, Work, and Shopping
- Accent presets and adjustable glass opacity, blur, and radius
- Shortcut creation and speech-recognition hook
- Installable PWA shell with a versioned offline cache and reduced-motion support
- Desktop tab strip mirrors saved tabs and supports open, close, and restore actions\n- Recently closed tabs can be restored with `Ctrl/Cmd + Shift + T`; `Ctrl/Cmd + 1…9` opens saved tabs\n- Private mode keeps GLASS tab metadata in memory only and clears it when the mode exits\n- Desktop searches open in separate browser tabs; the GLASS workspace stays available for tab groups, bookmarks, and history

## Next implementation stages
1. Match the supplied home-screen and theme-settings references precisely.
2. Build real tab, group, bookmark, history, and session management.
3. Add secure cloud sync across devices.
4. Implement native browser shells for iOS, Android, and desktop.

## Platform scope
The desktop interface is a browser workspace/PWA, not a standalone Chromium-based browser. It manages GLASS workspaces and saved tab metadata, then opens websites in the desktop browser in separate tabs. A web app cannot embed every external website reliably because many sites block framing. A true standalone Windows browser with its own Chromium engine, native tab strip, downloads, permissions, and profiles remains a separate desktop-client stage. iOS continues to use the platform WebKit engine.

Desktop keyboard shortcuts: `Ctrl/Cmd + L` focuses the address/search field, `Ctrl/Cmd + T` starts a new search, `Ctrl/Cmd + Shift + E` opens the saved tab manager, `Ctrl/Cmd + Shift + T` restores a closed tab, and `Ctrl/Cmd + 1…9` opens a saved tab. See [DESKTOP.md](DESKTOP.md) for the desktop workflow.

## Run locally
Serve this directory over HTTPS or localhost. The service worker is registered automatically where supported.


## Native browser development

The native architecture and current platform choices are documented in [ARCHITECTURE.md](ARCHITECTURE.md). The first iOS SwiftUI + WebKit source scaffold is in [GLASS-iOS](GLASS-iOS/README.md).

The native iOS project uses XcodeGen. On a Mac with Xcode and XcodeGen installed:

```sh
cd GLASS-iOS
xcodegen generate
open GLASS-iOS.xcodeproj
```

This generates the Xcode project from `GLASS-iOS/project.yml`. The iOS app is not yet signed, built, or distributed.
