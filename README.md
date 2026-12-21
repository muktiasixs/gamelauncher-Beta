<div align="center">
  <h1><img src="src/GameLauncher.App/Assets/launcher.png" width="32" height="32" alt=""> Eksora</h1>
  <p><b>A Windows launcher for games you keep in local folders</b></p>
  <p>
    <img src="https://img.shields.io/badge/Version-1.1-blue.svg" alt="Version 1.1">
    <img src="https://img.shields.io/badge/.NET-10-512BD4.svg?logo=dotnet" alt=".NET 10">
    <img src="https://img.shields.io/badge/Platform-Windows_x64-0078D6.svg" alt="Windows x64">
  </p>
  <p><a href="#getting-started">Getting started</a> · <a href="#all">All</a> · <a href="#favorites">Favorites</a> · <a href="#wishlist">Wishlist</a> · <a href="#archives">Archives</a> · <a href="#troubleshooting">Troubleshooting</a></p>
</div>

Eksora brings your **visual novels (VNs), RPGs, indie games, horror games, and simulators** into one searchable library. If you collect standalone Windows games from different developers, you can launch them without opening each folder to find the right executable.

Keep a screenshot as a visual reminder of each game, star the ones you are playing, and save game or developer pages in **Wishlist** for later. Eksora does not include games. Some titles still require their original store client.

**[Download Eksora v1.1 for Windows x64](https://github.com/muktiasixs/gamelauncher-Beta/releases/download/v1.1/Eksora.exe)** · [Release notes](https://github.com/muktiasixs/gamelauncher-Beta/releases/tag/v1.1)

![Favorites with AliceInCradle selected and a custom background](library.png)

*Favorites showing AliceInCradle. The library path is an example.*

## Getting started

### 1. Pick a library folder

Use a folder that contains your games. If they already share a parent folder, leave them where they are. For a new collection, create a folder such as `D:\Games` and keep each game's executable and supporting files together.

```text
D:\Games
├── Moonlit Letters
│   ├── Moonlit Letters.exe
│   └── game
├── Forest Quest
│   ├── Game.exe
│   └── www
├── Night Shift
│   ├── Night Shift.exe
│   └── Night Shift_Data
└── Harbor Simulator.zip
```

For this example, choose **`D:\Games`** in the next step. Choosing `D:\Games\Forest Quest` would leave the other games out of the scan. The ZIP belongs in [Archives](#archives) until you unpack it.

### 2. Set Folder and scan

1. Save **Eksora.exe** outside the games folder and run it. The Windows x64 download includes the .NET runtime.
2. Click **Set Folder** in the top bar. In **Choose a library folder**, select `D:\Games` or your equivalent folder and confirm.
3. Wait for the scan to finish. Open **All** and check the library path at the bottom of the window. You should see the extracted games there.
4. Eksora remembers the last folder you opened. Using **Set Folder** again switches libraries. It does not merge two folders or move your games.

### 3. Launch a game

Select a title in **All**. The right panel shows its folder, size, last played date and preview. Use **Open folder** to inspect the files if needed. If the wrong executable is selected, click **Change EXE** and pick the game's main `.exe` inside the library. Then press **Play**.

For example, several RPGs might each use a file called `Game.exe`. Keeping them in separate, clearly named folders makes them easier to distinguish. For games with a separate configuration tool, choose the file you normally use to start playing.

### 4. Add another game later

Put the complete game folder inside your library, then click **Refresh** next to the search bar or press **F5**. You do not need to use **Set Folder** again. For a ZIP, RAR or 7Z file, follow [Archives](#archives) instead.

## Pages

### All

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

### Archives

1. Place a trusted, single-volume ZIP, RAR or 7Z file directly in the library folder and open **Archives**. Alternatively, use **Browse** to pick an archive elsewhere.
2. Select the archive and review **Extract to**. For example, `Harbor Simulator.zip` will create a new folder named `Harbor Simulator` in the library. Selecting the archive alone does not extract it.
3. If it requires a password, enter it. **Source site or label** identifies a saved password profile. You can leave the label blank for a one-time password. To reuse it, check the label and select **Remember for this source**.
4. Click **Unpack**. After extraction, Eksora refreshes the library and keeps the original archive. Open **All** to review the new entry before playing.

Eksora will not overwrite an existing destination folder or launch extracted files automatically. It rejects archive links and limits extraction to 100,000 entries and 128 GiB. Saved passwords use Windows account encryption after successful extraction. Select **Forget saved password** to remove a profile.

## Troubleshooting

| What you see | What to try |
| --- | --- |
| **All** is empty | Check the folder path at the bottom. Clear search with **Esc**, select **Filter → All games**, then press **F5**. |
| A downloaded game is missing | Check whether it is still archived. If it is extracted, confirm that the folder contains a Windows executable. A data-only add-on may have no standalone entry. |
| **Play** opens a setup tool or the wrong program | Select the game and use **Change EXE**. Choose the executable you normally run, keeping its supporting files in place. |
| An archive destination already exists | Check the existing folder before continuing. To keep both versions, give the archive a different name before unpacking. |
| No screenshot appears | Select the game and use **Choose image**, or try the capture shortcut in windowed mode. |

## Screenshots and layout

Use **Capture popup** to bring back the screenshot prompt while a game is running. Choose **Replace screenshot** to update an existing preview. You can also use **Choose image** or paste an image with **Ctrl+V** while the game is selected and the search box is unfocused.

The default shortcut is **Ctrl+Alt+F12**. The details panel shows the active shortcut. Try windowed mode or choose an image manually if a game uses a separate startup process or exclusive fullscreen.

Use **Background** to choose and dim a wallpaper behind the list. Drag the boundary beside the details panel to resize it. Window size and panel width are saved per library.

## Upgrading to 1.1

Back up your library before upgrading. Keep the existing `mygamelauncher` folder in place so Eksora can find compatible library data. If the launcher opens without a library, use **Set Folder** to select the same root.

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
