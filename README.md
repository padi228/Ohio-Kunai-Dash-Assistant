# Ohio Kunai Dash Assistant

A small Windows AutoHotkey v2 utility with a simple settings window for a user-triggered keyboard/mouse sequence in Roblox Ohio.

## Features
- Configurable hotkey (default: Q)
- Configurable Kunai inventory slot (1–9)
- Adjustable delay before the click (0–2000 ms)
- Tracks the last slot selected with number keys while Roblox is focused, then returns to it
- Enable/disable toggle
- Settings saved locally in `settings.ini`

## Requirements
- Windows
- [AutoHotkey v2](https://www.autohotkey.com/)

## Run
1. Install AutoHotkey v2.
2. Download `src/OhioKunaiDash.ahk` from this repository.
3. Double-click the script.
4. Choose the Kunai slot and delay, then save.
5. Focus the Roblox client and press the configured hotkey.

## Notes and limitations
- The script only sends ordinary keyboard and mouse input while the Roblox client window is active.
- Previous-slot tracking observes number-key presses 1–9. If you change slots using another method (for example, clicking the hotbar), the tracked previous slot may not match.
- Until the first number-key press is detected after launch, the fallback previous slot is 1. Select your current hotbar slot once with its number key before using the macro for reliable restoration.
- This project does not read or modify Roblox memory, inject code, or interact with game internals.
- Use only where macros are permitted by the game and platform rules. This is a convenience utility, not a game exploit.

## Configuration
The first run creates `settings.ini` beside the script after you save settings.

## License
MIT. See [LICENSE](LICENSE).
