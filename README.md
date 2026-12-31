# FChat Windows

Native Windows app for FChat, built with WinUI 3 and .NET 8. No Electron, no WebView.

The app has the sign-in screen and the chats page:

- Dark and light themes on sign-in.
- English and Persian with right-to-left layout.
- Real FChat backend login: email -> 6-digit code -> display name for new accounts.
- Session token saved on the PC and checked with `GET /api/auth/me` on start.
- Chats page with real backend data: chats, stories, folders, account info, search, read state, realtime updates and refresh every 25 seconds.
- Glass account menu under the FChat name, top-right 3-dot menu with real actions, notifications panel with scale animation, story viewer and glass chat cards.
- Long press (touch) or right click on a chat or folder opens a glass popup to modify it.
- Responsive layout: phone-like single column in a narrow window, a centered glass frame in a medium window, and a two-pane desktop view with chat details on the right in a wide window.

The app sends `X-Client-Source: windows` and the shared FChat API key to the backend.
The backend accepts `windows` as a client source since commit `ce6ff0a`.

## Build

Needs Windows 10 (1809 or newer), the .NET 8 SDK and the Windows App SDK (restored by NuGet).

First, get the bundled fonts. They are the same files the Android app uses:

```powershell
pip install fonttools==4.69.1
python scripts/fetch_fonts.py --out src/FChat.Windows/Assets/Fonts
```

Then publish:

```powershell
dotnet publish src\FChat.Windows\FChat.Windows.csproj -c Release -r win-x64 --self-contained true -p:WindowsPackageType=None -p:WindowsAppSDKSelfContained=true -o publish
```

The output folder `publish` holds `FChat.exe` and its libraries. Run `FChat.exe`.

The API key is read at build time from the `FCHAT_API_KEY` environment variable
and embedded as assembly metadata. It is never stored in the source.

GitHub Actions builds and zips the app on every push to `main` and uploads it
as the `fchat-windows-x64` artifact. Add the `FCHAT_API_KEY` secret in this
repository (same value as in `FChat-Android`) before you use the artifact.

## Layout

- `src/FChat.Windows/MainWindow.xaml` (window root)
- `src/FChat.Windows/MainWindow.xaml.cs` (sign-in state, events, theme, session switch)
- `src/FChat.Windows/Views/ChatsView.cs` (chats state, actions, responsive layout)
- `src/FChat.Windows/Views/ChatsView.Parts.cs` (header, stories, filters, chat cards, nav, menus, long-press popup)
- `src/FChat.Windows/Views/ChatsView.Overlays.cs` (notifications panel, story viewer, dialogs)
- `src/FChat.Windows/Services/Api.cs` (HttpClient for the FChat API)
- `src/FChat.Windows/Services/ChatApi.cs` (chat, story and folder API calls)
- `src/FChat.Windows/Services/RealtimeClient.cs` (WebSocket updates)
- `src/FChat.Windows/Services/AppStore.cs` (session, language, theme storage)
- `src/FChat.Windows/Services/Loc.cs` (English and Persian text for sign-in)
- `src/FChat.Windows/Services/ChatLoc.cs` (English and Persian text for chats)
- `scripts/fetch_fonts.py` (downloads and cuts the bundled Inter and Vazirmatn fonts)

## Fonts and icons

The app does not use system fonts or system icon fonts.
The build script `scripts/fetch_fonts.py` gets Inter (English) and Vazirmatn
(Persian) from their official releases and cuts the same subsets as the
Android app. Icons are drawn from Lucide SVG paths, the same paths the Android
app uses. See `THIRD_PARTY_NOTICES.md`.
