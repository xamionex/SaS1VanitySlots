# SaS1VanitySlots

Superseded by SaSTogether. SaSTogether provides vanity in singleplayer and multiplayer, so
SaS1VanitySlots is not needed. It is not in the active build set, final builds or release notes.
Do not do further code work on it. The project files are kept for reference only.

Note: AI was used for writing some of the code in this mod

Changes the visible armor appearance without changing stats, inventory or save data. Supports
helm, armor, gloves and boots for both local players. The notes below describe the legacy mod.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## Superseded

SaSTogether includes its own appearance editor. When SaSTogether is installed, SaS1VanitySlots
disables itself so only one appearance editor is active. Use SaSTogether for vanity instead.
Do not install SaS1VanitySlots as part of the active set.

## Legacy in-game Vanity menu

- "Vanity" is added to the Main menu and the Pause menu.
- The Main menu edits the global set for the current player.
- The Pause menu edits the current save. It overrides the global set without changing it.
- The item picker lists armor of the matching slot type. When Show All Items is off, only armor
  the player owns or has equipped is listed. It falls back to the full list when no character
  inventory is loaded, such as the main menu.
- Backspace or X resets a slot to Default. Cancel goes back. The naked keybind toggles naked.
- Toggling Naked off restores the item that was visible before.
- Both local players can use the keyboard bind; the gamepad bind uses each player's own pad.
- Wrap Up, Wrap Down, Menu Width, Menu Height and Show All Items control the menu.

Settings are in Mod Options under the Vanity Slots tab, or in the BepInEx config file.

## Storage

Vanity is stored in the BepInEx config, never in the save file. Each player has a set of entries
per armor slot. The Main menu edits the global `_global` entry and the Pause menu edits
`p<player>:<saveIndex>` entries. Values are `-2` for no vanity, `-1` for naked, or the armor
catalog index.

SaS1 has no per-item discovery flag, so Show All Items off means currently owned in the inventory
or equipment.

## Legacy install (not needed)

This path is kept for reference. Do not install SaS1VanitySlots when SaSTogether is used.

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1VanitySlots.dll` into `BepInEx/plugins/SaS1VanitySlots/`.
3. Start the game and open Vanity from the main or pause menu.

## Limits

- Only helm, armor, gloves and boots are supported. Weapons, shields and ranged weapons use
  separate draw paths.
- The vanity item must match the real slot type.
- Hide Helmet remains a separate global preference.

## Build

The `lib/` folder must contain the game and BepInEx assemblies and is ignored by git.

    mkdir -p lib
    GAME="/path/to/Salt and Sanctuary"
    cp "$GAME/Salt.exe" "$GAME/FNA.dll" "$GAME/Steamworks.NET.dll" lib/
    cp "$GAME/BepInEx/core/"*.dll lib/
    cp ../SaS1ModOptions/SaS1ModOptions/plugins/amione.SaS1ModOptions.dll lib/
    dotnet build -c Release

The release is written to `SaS1VanitySlots.zip`.
