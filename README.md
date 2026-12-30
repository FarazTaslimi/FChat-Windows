# FChat Windows

Native Windows app for FChat, built with WinUI 3 and .NET 8. No Electron, no WebView.

This first version has the sign-in screen only:

- Dark and light themes.
- English and Persian with right-to-left layout.
- Real FChat backend login: email -> 6-digit code -> display name for new accounts.
- Session token saved on the PC and checked with `GET /api/auth/me` on start.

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

- `src/FChat.Windows/MainWindow.xaml` (screen layout)
- `src/FChat.Windows/MainWindow.xaml.cs` (state, events, theme)
- `src/FChat.Windows/Services/Api.cs` (HttpClient for the FChat API)
- `src/FChat.Windows/Services/AppStore.cs` (session, language, theme storage)
- `src/FChat.Windows/Services/Loc.cs` (English and Persian text)
- `scripts/fetch_fonts.py` (downloads and cuts the bundled Inter and Vazirmatn fonts)

## Fonts and icons

The app does not use system fonts or system icon fonts.
The build script `scripts/fetch_fonts.py` gets Inter (English) and Vazirmatn
(Persian) from their official releases and cuts the same subsets as the
Android app. Icons are drawn from Lucide SVG paths, the same paths the Android
app uses. See `THIRD_PARTY_NOTICES.md`.
