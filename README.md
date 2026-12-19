<div align="center">
  <h1><img src="src/GameLauncher.App/Assets/launcher.png" width="32" height="32" alt=""> Eksora</h1>
  <p><b>A compact Windows launcher for local games and saved links</b></p>
  <p>
    <img src="https://img.shields.io/badge/Version-1.1-blue.svg" alt="Version 1.1">
    <img src="https://img.shields.io/badge/.NET-10-512BD4.svg?logo=dotnet" alt=".NET 10">
    <img src="https://img.shields.io/badge/Platform-Windows_x64-0078D6.svg" alt="Windows x64">
  </p>
  <p><a href="#getting-started">Getting started</a> · <a href="#archives">Archives</a> · <a href="#all">All</a> · <a href="#favorites">Favorites</a> · <a href="#wishlist">Wishlist</a></p>
</div>

![Favorites with AliceInCradle selected and a custom background](library.png)

*Favorites showing AliceInCradle. The library path is an example.*

## Getting started

1. Check [GitHub Releases](https://github.com/muktiasixs/gamelauncher-Beta/releases/tag/v1.1) for the Windows x64 build. Download **Eksora.exe** from the release assets.
2. Run the self-contained **Eksora.exe**. No separate .NET installation is required. Keep the launcher outside your game library.
3. Click **Set Folder** and select the parent folder containing your games. For best results, keep each game in its own folder.

## Pages

### Archives

Open **Archives** to review files in the library root, or use **Browse** to choose another file. Select **Unpack** to extract a trusted single-volume ZIP, RAR or 7Z into a new folder named after the archive. The library refreshes after extraction. The launcher keeps the original archive and never starts the extracted program automatically. Existing folders and links are rejected. For a supported encrypted archive, enter its password and optionally choose **Remember for this source**. The launcher saves the password after successful extraction using Windows user encryption in LocalAppData. Check the source label, or enter one manually if missing. Use **Forget saved password** to remove it. Limits are 100,000 entries and 128 GiB unpacked.

### All

Select a game to see its preview, folder, size and last played date. Check the selected executable before pressing **Play**. If the scanner picked the wrong file, use **Change EXE** to save your choice.

- Press **Ctrl+F** to search titles or folders. Press **Esc** in the search box to clear it.
- Use **Filter** to find unplayed games, missing screenshots or games of at least 1 GB. Use **Sort** for title, last played, size or date added.
- Press **F5** or click **Refresh** after adding, moving or removing games. The launcher scans on opening and on request.

### Favorites

Click **Favorite** in the details panel. A gold star marks the game in the list, and **Favorites** shows only starred games. Click **Favorited** to remove the star. The game stays in **All**.

### Wishlist

Save links for games you want to check later. Each library has its own wishlist.

1. Paste URLs separated by spaces or new lines or paste OneTab entries in the form `https://example.org/game | Game title`.
2. Click **+ Add**. In **Import order**, new links appear at the top in paste order. The launcher skips duplicate URLs and leaves invalid lines in the input box for review.
3. Choose a folder under **Site folders** to narrow the list by website. Use **All sites** to search across sources.
4. Select a row and click **Open** to visit it. **Edit** lets you update the URL and title. Use **×** to remove one entry and **Undo** to restore recent removals during the current session.

**Import order** preserves the list order. Newly pasted batches appear first. Use **Title A–Z** to sort alphabetically or **Grouped** for related sources. **Related** filters to groups with multiple links. Gold **Possible match** labels are suggestions based on title or product code. **Go to game** selects the candidate in **All** without launching it. **Random** picks another group from the current results.

**Auto preview** contacts supported sites after a selection pause. Turn it off to avoid automatic requests. **Reload** retries a public preview. Online previews use memory only and do not use your browser cookies. Some pages require sign-in or consent. If no public preview is available, the site icon appears when available.

## Screenshots and layout

Use **Capture popup** to bring back the screenshot prompt while a game is running. Choose **Replace screenshot** to update an existing preview. You can also use **Choose image** or paste an image with **Ctrl+V** while the game is selected and the search box is unfocused.

The default shortcut is **Ctrl+Alt+F12**. The details panel shows the active shortcut. Try windowed mode or choose an image manually if a game uses a separate startup process or exclusive fullscreen.

Use **Background** to choose and dim a wallpaper behind the list. Drag the boundary beside the details panel to resize it. Window size and panel width are saved per library.

## Upgrading to 1.1

Back up your library before upgrading. Keep the existing `mygamelauncher` folder in place so Eksora can find compatible library data. If the launcher opens without a library, use **Set Folder** to select the same root.

## Release notes

Only launch executables and open links you trust. This project does not include any games.

## Local files

The launcher stores its library index, metadata, icon cache, preferences, layout and wishlist in the selected folder under `mygamelauncher`. The size column totals files in the top-level game folder, skipping filesystem links. Standalone files at the library root show their own size.

Capture popup, clipboard and Choose image save `screenshot.webp` inside the game folder (quality 85, longest side up to 1280 px). The launcher preserves aspect ratio and never enlarges smaller images. If the game has no writable folder, the launcher uses its own screenshots directory. Back up existing files before replacing them.

Windows stores the last library location under `%LOCALAPPDATA%\GameLauncher`. If the selected library is read-only, the launcher uses a local fallback data directory. Keep personal library data out of public releases.

## Build from source

Use the .NET 10 SDK on Windows. Run these commands in the source directory.

```powershell
dotnet test GameLauncher.sln -c Release
dotnet publish src/GameLauncher.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o publish
```

The standalone build is written to `publish/Eksora.exe`. The games and wallpaper in the screenshot are not bundled.
