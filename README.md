# SaS1VanitySlots

Note: AI was used for writing some of the code in this mod

Changes the visible armor appearance without changing stats, inventory or save data. Supports
helm, armor, gloves and boots for both local players.

This mod is part of the Salt and Sacrifice mod port for Salt and Sanctuary. It requires
[SaltedBepInEx](https://github.com/xamionex/SaltedBepInEx).

## In-game Vanity menu

- "Vanity" is added to the Main menu and the Pause menu.
- The Main menu edits the global set for the current player.
- The Pause menu edits the current save. It overrides the global set without changing it.
- The item picker lists armor of the matching slot type.
- Backspace or X resets a slot to Default. Cancel goes back. The naked keybind toggles naked.
- Wrap Up, Wrap Down and Menu Scale control the menu.

SaSTogether includes its own appearance editor. When SaSTogether is installed, SaS1VanitySlots
disables itself so only one appearance editor is active.

Settings are in Mod Options under the Vanity Slots tab, or in the BepInEx config file.

## Storage

Vanity is stored in the BepInEx config, never in the save file. Each player has one entry per
armor slot. Values are `-2` for no vanity, `-1` for naked, or the armor catalog index.

## Install

1. Install SaltedBepInEx and check that the game starts through `run_bepinex.sh`.
2. Copy `amione.SaS1VanitySlots.dll` into `BepInEx/plugins`.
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
