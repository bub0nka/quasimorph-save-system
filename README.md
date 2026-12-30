# Quasimorph Save System

A mod for [Quasimorph](https://store.steampowered.com/app/2059170/) that lets you save and load when you choose: quicksave and quickload, any number of named saves, and autosaves.

Back up your save folder before using it. It is developed with game version 1.1.625s, and its texts are in English and Russian.

On Hard and Unfair it is off by default, see [Difficulty](#difficulty).

## Install without Steam

1. Download the latest QM_SaveSystem zip from [GitHub releases](https://github.com/bub0nka/quasimorph-save-system/releases).
2. Close the game.
3. Open the game's persistent data folder, which on Windows is usually `%USERPROFILE%\AppData\LocalLow\Magnum Scriptum Ltd\Quasimorph`.
4. Create a folder named `LocalUserPresets` there, if there is none.
5. Extract the zip into it, so that you get `LocalUserPresets/QM_SaveSystem/modmanifest.json`.
6. Start the game.

To update, replace the files with those from a newer zip. To uninstall, delete `LocalUserPresets/QM_SaveSystem/`. Do not delete the `QM_SaveSystem/` folder directly in the persistent data folder: it holds your saves.

## Quicksave and quickload

- **F5** (default) quicksaves. The last 5 are kept.
- **F9** (default) quickloads the current campaign's quicksave. There is no confirmation, and progress since then is lost.

Both work on your turn in a dungeon, or in space when not travelling, with no menu or dialog open. During a mission they also work with the inventory open, but F5 not while you are dragging an item or visiting a station.

To change the keys, open the game's keybindings settings. "Quicksave" and "Quickload" are at the bottom of the list. Combinations such as Ctrl+F5 and controller buttons work too.

The mod QM_LockItemTransfer also uses F9 by default, so one press could both lock an item and quickload. Change the quickload key, or `LockItemKey` in `Quasimorph_ModConfigs/QM_LockItemTransfer/config.json`.

## Save and load menus

The pause menu has two new items, "Save game" and "Load game". Both work with the current campaign only. They are not in the main menu.

- **Save game** creates a stored save. It suggests a name, such as "Orbit of Phobos" or the station and floor, which you can change (up to 40 characters). To overwrite a stored save, click it or enter its name, then confirm. There is no limit on the number of stored saves.
- **Load game** lists stored saves, quicksaves and autosaves, newest first, and shows their total size. You can load or delete each of them, after a confirmation.

Quicksaves are listed as Quicksave, Quicksave (2) and so on, and autosaves as Autosave, Autosave (2) and so on. The one without a number is the newest.

You can save and load at the same moments as with the keys. Otherwise the buttons are disabled.

## Autosaves and settings

QM_SaveSystem makes an autosave before you start a mission. In the settings you can also turn on autosaves before you visit a station, travel to another planet or moon, or jump into a Bramfatura. Loading an autosave takes you back to the ship, just before the event.

The page "Saves" in the game's settings sets how many quicksaves and autosaves to keep, from 1 to 20 each, and which events make an autosave. The default is 5 of each, and only missions. If you lower a limit, extra saves are deleted after the next quicksave or autosave.

New saves are compressed: a save made on a mission takes about 0.5 MB instead of 10 MB. You can turn this off on the same page. Compressed and uncompressed saves both load, and existing saves are not changed.

## Difficulty

Each campaign has a rule "Save system", on the "Start" page when you customize the difficulty of a new campaign. It is on for Normal and off for Hard and Unfair. If you customize Hard or Unfair, it stays off until you turn it on. Like the game's own rules, turning it on makes the difficulty Custom. It cannot be changed after the campaign has started.

When it is off, F5, F9 and autosaves do nothing, and "Save game" and "Load game" are red and disabled. To use saves anyway, turn on "[Cheat] Enable saves on any difficulty" on the "Saves" page of the settings. Existing saves are never deleted by this.

Campaigns started before this rule was added get the default of their difficulty.

## Your save files

The mod keeps its saves in `QM_SaveSystem/` in the game's persistent data folder, which on Windows is usually `%USERPROFILE%\AppData\LocalLow\Magnum Scriptum Ltd\Quasimorph`.

- **Failed load:** the files from just before it are kept in `QM_SaveSystem/slot_N/before_load/` until the next load.
- **Deleting a campaign** in the main menu also deletes all saves this mod made for it.
- **Game over:** the saves are kept. To load one, first start a new campaign in the same slot, which the load then replaces.
- **Restoring by hand:** first unpack the `.gz` files of a compressed save, for example with [7-Zip](https://www.7-zip.org/).
- **Not restored by loading:** the bestiary and achievements, which all campaigns share.

See [SPEC.md](SPEC.md) for details and [ISSUES.md](ISSUES.md) for known problems.

## Build

Requires the .NET SDK and an installed copy of the game.

Create `Directory.Build.local.props` in the repository root with your paths:

```xml
<Project>
  <PropertyGroup>
    <GameDir>/path/to/steamapps/common/Quasimorph</GameDir>
    <PersistentDataDir>/path/to/AppData/LocalLow/Magnum Scriptum Ltd/Quasimorph</PersistentDataDir>
  </PropertyGroup>
</Project>
```

Then build the mod:

```
dotnet build src
```

Run the tests, which do not need the game:

```
dotnet test tests/QM_SaveSystem.Tests
```

## Install locally

Close the game, then run:

```
dotnet build src -t:Deploy
```

This copies the mod to `LocalUserPresets/QM_SaveSystem/` in the game's persistent data folder. Start the game and look for `[QM_SaveSystem]` in `Player.log`.

To uninstall, delete that folder. Your saves are kept.
