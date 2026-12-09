# Toolbox

Everything started with a simple Toolbox.

A lightweight, ad-free, open-source Windows CLI suite built with **.NET 8 (`net8.0-windows`)** to simplify daily tasks.

## Requirements

- **Operating System:** Windows 10 / 11 (Windows-only; uses Win32 APIs and targets `net8.0-windows`)
- **SDK / Runtime:** [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer .NET SDK)
- **Optional:** `ffmpeg.exe` on `PATH` (for converting downloaded YouTube audio to `.mp3`; otherwise native audio is saved)


## Quick Start

Run the unified launcher:

```powershell
.\run.ps1
```

Or double-click `run.bat` / run via `dotnet`:

```powershell
dotnet build Toolbox.sln
dotnet run --project src\Toolbox.Cli\Toolbox.Cli.csproj
```

You can also launch a specific tool directly:

```powershell
dotnet run --project src\Toolbox.Cli\Toolbox.Cli.csproj -- autoclicker
dotnet run --project src\Toolbox.Cli\Toolbox.Cli.csproj -- spotify
dotnet run --project src\Toolbox.Cli\Toolbox.Cli.csproj -- todo
dotnet run --project src\Toolbox.Cli\Toolbox.Cli.csproj -- youtube
```

Or run any tool project standalone:

```powershell
dotnet run --project src\Toolbox.Autoclicker\Toolbox.Autoclicker.csproj
dotnet run --project src\Toolbox.SpotifyManager\Toolbox.SpotifyManager.csproj
dotnet run --project src\Toolbox.TodoList\Toolbox.TodoList.csproj
dotnet run --project src\Toolbox.YouTubeDownloader\Toolbox.YouTubeDownloader.csproj
```

## Tools

### 1. Autoclicker (`Toolbox.Autoclicker`)
Windows-only autoclicker powered by Win32 `SendInput` and `GetAsyncKeyState`.
- Enter the click interval in milliseconds (defaults to `100` ms if invalid or empty).
- Press **F6** to start/stop clicking.
- Press **ESC** to exit back to the menu.

### 2. Spotify Manager (`Toolbox.SpotifyManager`)
Pure C# Spotify Web API integration with local HTTP OAuth 2.0 callback (no Python required).
1. Open the [Spotify Developer Dashboard](https://developer.spotify.com/dashboard) and create an app.
2. Add your Redirect URI (default: `http://127.0.0.1:8888/callback`).
3. Enter your credentials when prompted (saved locally under `%LOCALAPPDATA%\Toolbox\spotify_client.json`).
4. Choose an action:
   - **Download Album Covers** — saves playlist album covers to `%USERPROFILE%\Downloads\Toolbox\album_covers`
   - **Play Song** — starts playback on an active Spotify device (Spotify Premium required)
   - **Export Playlist to `.txt`** — writes `Song - Artist` lines to `%USERPROFILE%\Downloads\Toolbox\playlist_songs.txt`

### 3. To-Do List (`Toolbox.TodoList`)
Manage tasks stored in `%LOCALAPPDATA%\Toolbox\todo.txt`.
- `add` — Add a new task
- `list` — List all tasks
- `delete` — Delete a task by number
- `clear` — Clear all tasks
- `save` — Save tasks to file
- `load` — Reload tasks from file
- `exit` — Exit to menu

### 4. YouTube Downloader (`Toolbox.YouTubeDownloader`)
Downloads YouTube videos and audio to `%USERPROFILE%\Downloads\Toolbox` (or a custom directory).
1. **Download video** (`.mp4`)
2. **Download audio** (`.mp3` if `ffmpeg.exe` is on `PATH`, otherwise native audio format)
3. **Download both**

## Running Tests

```powershell
dotnet run --project tests\Toolbox.Tests\Toolbox.Tests.csproj
```

## Contact

- ohSystemmm@gmail.com
- tafernersamuel@gmail.com

Made by **ohSystemmm** and **WeizenMehl**