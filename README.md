# Ohio Kunai Dash Assistant

A lightweight Windows utility for a user-triggered keyboard/mouse sequence. The app has its own native C# / WinForms settings window and input engine; AutoHotkey is not required.

## Features
- Configurable global hotkey (default Q)
- Configurable inventory slot (1–9)
- Adjustable delay before the click (0–2000 ms)
- Tracks number-key slot selections while the Roblox client is focused
- Returns to the previously tracked slot
- Enable/disable control
- Local JSON settings file

## Download / build
A self-contained Windows x64 executable is built by GitHub Actions after changes to `app/` are pushed to `main`. Open the repository's **Actions** tab, select the latest successful **Build Windows app** run, and download the artifact named `Ohio-Kunai-Dash-Assistant-win-x64`.

To build locally, install the .NET 8 SDK on Windows and run:

```powershell
dotnet publish app/OhioKunaiDashAssistant.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o publish
```

## How to use
1. Run `OhioKunaiDashAssistant.exe`.
2. Select the Kunai slot and desired hotkey.
3. Set the delay and save.
4. After launching the app, select your current hotbar slot once using its number key.
5. Focus the Roblox client and press the configured hotkey.

## Notes
- The app sends ordinary Windows keyboard/mouse input only while the foreground process is `RobloxPlayerBeta`.
- Previous-slot tracking observes number-key presses 1–9. Clicking a hotbar slot with the mouse is not tracked.
- If the game loses focus during the sequence, the app stops sending further inputs.
- This project does not read or modify game memory, inject code into Roblox, or interact with game internals.
- Use only where macros are permitted by the game and platform rules. This is a convenience utility, not a game exploit.

## License
MIT. See [LICENSE](LICENSE).
