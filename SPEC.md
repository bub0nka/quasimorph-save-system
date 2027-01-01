# Specification

Terms are defined in [GLOSSARY.md](GLOSSARY.md). Game behavior described here was observed in version 1.1.625s.

## Contents

- [Goal](#goal)
- [Background: how the game saves](#background-how-the-game-saves)
- [Snapshots](#snapshots)
- [Quicksave and quickload](#quicksave-and-quickload)
- [Autosaves](#autosaves)
- [Stored saves menu](#stored-saves-menu)
- [Settings](#settings)
- [Save system rule](#save-system-rule)
- [Languages](#languages)
- [Design decisions](#design-decisions)
- [Future work](#future-work)
- [Non-goals](#non-goals)
- [Findings for the menu](#findings-for-the-menu)

## Goal

Let the player save and load when they choose. The game keeps one game save per campaign slot and overwrites it on its own.

QM_SaveSystem adds quicksave and quickload, stored saves in the pause menu, older quicksaves, autosaves, a settings page, and a rule in the campaign difficulty that decides whether they can be used. It is a single DLL.

Untested cases are listed in [ISSUES.md](ISSUES.md).

## Background: how the game saves

All files are in the root of the persistent data folder:

| File | Content |
|------|---------|
| `slot_N_header.dat` | Playtime, date, difficulty |
| `slot_N_session.dat` | Global campaign state, and whether the player is in a dungeon |
| `slot_N_space.dat` | Space mode state |
| `slot_N_dung_<location>.dat` | One dungeon floor |
| `slot_N_dung_<location>_decals.dat` | Decals of that floor |
| `slot_N_thumbnail.png` | Screenshot |
| `slot_N_error.dat` | Last load error; absent if none |
| `autosave_slot_N_*` | The [game autosave](GLOSSARY.md): variants of the above, without a thumbnail |

- `SaveManager.SaveGame` writes the game save. It catches its own exceptions, so returning does not mean success. A coroutine writes the thumbnail later.
- `GameModeStateMachine.ProcessStartGame` (private) loads a campaign slot. The game's `LoadLastSave` first removes the running mode with `KillDungeon`.
- `SaveManager.RemoveAllDungeonSaves` deletes root `*.dat` files whose path contains `slot_N_dung_`.

## Snapshots

- A snapshot contains every `slot_N_*` and `autosave_slot_N_*` file of one campaign slot, with unchanged content.
- A snapshot can be compressed. Each `.dat` file except the header is then stored as `<name>.gz` in gzip format. The header and the thumbnail stay as they are, because the list of saves reads them directly.
- New snapshots are compressed unless the player turns this off in the [settings](#settings). Compressed and uncompressed snapshots both load. If compressing fails, the snapshot is written uncompressed.
- Snapshots are stored under `QM_SaveSystem/slot_N/` in the persistent data folder. They must not be in its root, where the game would delete their dungeon files. The folder must not be renamed, because players' saves are there.
- Each snapshot has a `manifest.json` with the game's save version, the game version, the creation time, and the name and original size of every file. `Compressed` lists the compressed files with their compressed size, and is absent if there are none.
- Writing is all-or-nothing: copy to a temporary directory, then swap. A failure keeps the previous snapshot. A swap interrupted by a crash is completed on next use.
- A snapshot without the slot's header, session and space files is not written.
- Before restoring, the slot's current files are stored as the load backup in `QM_SaveSystem/slot_N/before_load/`. It may be incomplete, so that a damaged slot can still be restored, and is never compressed. It is deleted once the load has succeeded, so a successful load cannot be undone. After a failed load it is kept until the next load, or until the campaign is deleted.
- A snapshot belongs to its campaign slot and is only restored to that slot.

### Deleting a campaign

The game deletes a campaign slot in two cases:

- **The player deletes it in the main menu.** All its snapshots are deleted too: quicksaves, autosaves, stored saves and the load backup. If there are stored saves, the game's confirmation dialog also says how many will be deleted.
- **Game over.** Its snapshots are kept, so that the player can go back to an earlier one.

If the mod cannot extend the dialog or detect the deletion in this game version, it deletes no snapshots. Quicksaves, autosaves and the load backup are deleted without being mentioned.

## Quicksave and quickload

F5 writes the quicksave of the campaign slot and F9 loads it. These are the default keys. [Older quicksaves](#older-quicksaves) are kept up to a limit.

The player changes the keys in the game's own keybindings menu, which also stores them. They are in a separate key layout, `QM_SaveSystem`, so that a game action on the same key does not block them. Their IDs must not change, or players lose their choice. The keys are ignored while the menu waits for a new key.

### When allowed

- Dungeon mode: only when `TurnSystem.CanProcessPlayerTurn` is true.
- Space mode: not while `TravelMetadata.IsInTravel`, the game's own rule for save and quit.
- Dungeon mode: no queued player commands, such as walking a path.
- Never during a fade, or while any screen other than the HUD is open. This covers dialogs, menus and text input.
- Exception: during a mission the inventory may be open, including with a corpse, creature or container.
- Quicksave with the inventory open is refused while an item is being dragged, because the item is then in no storage and would be lost. It is also refused on station visits, because quest items in the station's stash are handed back only when the inventory closes.
- The campaign's [save system rule](#save-system-rule) must allow it.
- Otherwise nothing is saved or loaded, and the player is notified.

### Quicksave

1. Save the active slot with `SaveManager.SaveGame`.
2. Verify that the game save was written: the session file, which the game writes last, must have a new write time. If not, stop and notify.
3. Wait for the thumbnail, then move the previous quicksave to `quick_older/` and write the snapshot to `QM_SaveSystem/slot_N/quick/`.
4. Notify the player.

Quicksaving also updates the game save, just as save and quit does.

### Quickload

If there is no `quick/` but there are older quicksaves, the newest of them becomes the quicksave. This happens after the quicksave was deleted, or after a crash while one was written.

1. Validate the active slot's quicksave: it exists, matches its manifest, and its save version matches the game. If not, notify and leave the running game untouched.
2. Close the inventory if it is open, and on a mission or station visit also hide the HUD. Stop the running mode from acting, fade to black and remove it.
3. Store the load backup, then replace the active slot's files with the snapshot's. Files not in the snapshot are removed.
4. Load the campaign slot through the game's own load path, as a game save and not as a game autosave.

If step 3 or 4 fails, the slot's files are put back from the load backup and the game returns to the main menu.

Quickload needs private game members. They are looked up at startup; if any is missing, quickload is disabled and quicksave still works.

Progress since the quicksave is lost without a confirmation prompt.

### Older quicksaves

- A new quicksave keeps the previous one as an older quicksave. The newest is always in `quick/`, and is the one that F9 loads.
- When there are more than the limit, the oldest are deleted, after the new one is complete.

## Autosaves

An autosave is made just before each of these events that is switched on in the [settings](#settings). By default only missions are:

| Event | Patched method | How |
|-------|----------------|-----|
| Mission start | `SpaceGameMode.StartMission` | Copies the save that the game writes there itself |
| Station visit | `SpaceGameMode.VisitStation` | Same |
| Travel to a planet or moon | `TravelSystem.StartSpaceshipTravel` | Same steps as a [quicksave](#quicksave) |
| Jump into a Bramfatura | `BramEngineDepartment.InvokeRequestAction` | Same steps as a quicksave. Not for the jump back |

- Loading one leads to the ship, just before the event.
- There is none before the tutorial mission, which the game starts without saving.
- There is none if the [save system rule](#save-system-rule) forbids it.
- If an autosave fails, the player is notified and the event goes on.
- Autosaves have their own limit. The oldest are deleted after the new one is complete.

## Stored saves menu

### Entry points

- The pause menu (`EscScreen`) has two new items below the settings, "Save game" and "Load game". Each opens a list for the active slot. Going back leads to the pause menu.
- Second step: loading and deleting are also possible from the main menu, where the player first chooses a campaign slot. This includes a slot that is empty after a game over.
- If the screens cannot be built in this game version, the items are not added. Quicksave and quickload still work.

### The lists

- Each entry shows its name, thumbnail, date, playtime and difficulty. The newest is first, by the date shown.
- The load screen lists stored saves, quicksaves and autosaves. The save screen lists only the stored saves, because the others are deleted when there are too many.
- Quicksaves are named Quicksave, Quicksave (2) and so on, and autosaves Autosave, Autosave (2) and so on, newest first. The number is only the position in this order, so it changes when a save is added or deleted.
- An entry that cannot be loaded stays in the list, with loading disabled. It can still be deleted.
- The load screen shows the total size of the slot's snapshots. There is no limit on the number of stored saves.

### Actions

| Action | Screen | Confirmation | Behavior |
|--------|--------|--------------|----------|
| Create | Save | No | Same steps as a [quicksave](#quicksave), into a new stored save |
| Overwrite | Save | Yes | Same steps, replacing the stored save and its name |
| Load | Load | Yes | Same steps as a [quickload](#quickload), including the load backup and the rollback |
| Delete | Load | Yes | Removes the save for good. After the quicksave, the newest older one takes its place |

- The save screen has a name field, filled with the automatic name. If that is taken, a number is added, such as "Orbit of Phobos (2)".
- If a stored save has the entered name, ignoring case, it is highlighted and saving overwrites it. Clicking an entry enters its name. An empty name cannot be saved.
- Creating and overwriting also update the game save, as a quicksave does.
- Creating, overwriting and loading are allowed [when quicksave and quickload are](#when-allowed), except that the list may be open. Otherwise their buttons are disabled.
- The menu closes before saving, so that the thumbnail shows the game.

### Names

The automatic name says where the player was, in the game's language at the time of saving. Quicksaves get one too, but the list does not show it.

- Mission: the station and the floor, such as "Rebus Sky City, Floor 1". A part without a text in the game is left out. If both are missing, the name is "Mission".
- Station visit: the station.
- Space mode: the orbit, such as "Orbit of Phobos", or in a Bramfatura its name. These are the texts that the game shows above its list of stations. If the game has no text, the name is "Ship".

The player can replace it when saving, with up to 40 characters. Angle brackets are removed, because the game's dialogs read them as formatting. A name can only be changed by overwriting the save.

### Storage

- All saves use the snapshot format and rules of the [snapshots](#snapshots).
- They are in these folders of `QM_SaveSystem/slot_N/`: `stored/<id>/` for stored saves, `quick/` for the quicksave, `quick_older/<id>/` for older quicksaves and `auto/<id>/` for autosaves. The ID is the UTC creation time, with a suffix if it is taken, and never changes.
- The name is the optional field `DisplayName` in `manifest.json`. Playtime and difficulty are read from the snapshot's `slot_N_header.dat`.
- They are [deleted with their campaign](#deleting-a-campaign).

## Settings

The game's settings screen has an additional page, "Saves", also in the main menu:

| Setting | Values | Default |
|---------|--------|---------|
| Quicksaves to keep | 1-20 | 5 |
| Autosaves to keep | 1-20 | 5 |
| Compress saves | On or off | On |
| Autosave before missions | On or off | On |
| Autosave before station visits, space travel, Bramfatura jumps | On or off, each | Off |
| [Cheat] Enable saves on any difficulty | On or off | Off |

- They apply to all campaign slots and are stored in Unity's `PlayerPrefs`, like the game's own settings.
- Compression applies to new saves, including overwritten ones. Existing saves are never converted, and both kinds load.
- Lowering a limit deletes nothing at once. Extra saves are deleted after the next save of that kind, so that moving a slider by mistake loses nothing.
- If the page cannot be built in this game version, the stored or default values still apply.

## Save system rule

The campaign's difficulty has an additional rule, "Save system", on the "Start" page of its settings, below the tutorial. It decides whether the campaign can be saved and loaded with this mod.

| Difficulty shown in the game | ID | Default |
|---|---|---|
| Normal | `Easy` | On |
| Hard | `Normal` | Off |
| Unfair | `Hard` | Off |
| Custom | `Custom` | That of the preset it was made from |
| Saved preset | `Custom_saved` | As when it was saved, else on |

- The player chooses it when creating the campaign. Like any other rule, changing it makes the difficulty Custom. Changing other rules does not change it.
- During the campaign it is shown but cannot be changed, not even by choosing another preset.
- When it is off, quicksave, quickload, the save and load screens and autosaves are disabled. The keys notify the player, and autosaves are skipped silently. The two pause menu items stay, disabled and in the red that the game uses for unavailable commands, with the reason as a tooltip.
- Existing saves are kept.
- The cheat [setting](#settings) overrides the rule in all campaigns where it is off, also custom ones. It takes effect at once.
- The rule is stored in `QM_SaveSystem/slot_N/campaign.json` when the campaign is created. A campaign without this file gets the default of its current difficulty when it is next loaded.
- If the rule cannot be added in this game version, saves are allowed in every campaign.

## Languages

The mod's texts are in English and Russian, following the game's language setting. Every other language shows English.

- A change of the language takes effect without a restart.
- Russian texts use the game's own terms.
- Automatic names of stored saves keep the language they were saved in. The names of quicksaves and autosaves in the list follow the current language.
- Messages in the game log are always in English.

## Design decisions

- **Keys are in the game's own keybindings menu, not in Mod Configuration Menu.** The game then handles choosing, storing and resetting them, including combinations and controller buttons. Mod Configuration Menu has no key input, only a dropdown of key names, and would be a dependency.
- **Snapshots are copies of the game's files, compressed one by one at most.** The game writes and reads its own format, so the mod does not depend on what is in it. A player can also restore a snapshot by hand, after unpacking any `.gz` files.
- **Snapshots are deleted with the campaign, but not on game over.** Otherwise a new campaign in the same slot would share its snapshots with the deleted one. A game over is different: going back to an earlier save is a main reason to use this mod.
- **Deletion is detected with a Harmony postfix on `SaveManager.RemoveSlotSave`.** No hook covers it. The method has two callers, the main menu and game over. A `DungeonGameMode` exists only in the second case, which tells them apart. The dialog text is extended in a postfix on `ManageSavesScreen.SlotOnRemoveSlot`.
- **No limit on stored saves.** The total size in the list tells the player when to clean up.
- **Compressed by default.** Mission snapshots of 7 to 11 MB became 15 to 23 times smaller, in well under 0.1 s outside the game. Players who want plain files can turn it off.
- **Load asks for confirmation, quickload does not.** A misclick in a list is easier than a deliberate key press.
- **The screen is added the way the game supports for mods, without an asset bundle.** It is a class marked `[UIView]`, and the `ResourcesLoad` hook supplies its prefab, which is assembled from the game's own UI parts. This keeps the mod a single DLL.
- **The save system rule is not in the game's save.** Unknown data there could make it unreadable once the mod is removed. It would also change the preset, which the game compares with the original for an achievement on Unfair.

## Future work

- Save and load screens from the main menu, see [Entry points](#entry-points).
- Quickload from the death screen.

## Non-goals

- Changing the game's save format.
- Adding campaign slots.

## Findings for the menu

Game version 1.1.625s.

Confirmed in the game with a prototype, in space mode and on a mission:

- `UI.LoadViews` creates a screen for every `[UIView]` class, including those in mods. For `GameLoopGroup.None` it asks for the prefab at `UI/Global/<class name>`, and throws if there is none. `CustomResources.Load` asks the mods' `ResourcesLoad` hooks first.
- The game's slot list (`ManageSavesScreen` with `SavedSlotPanel` rows) belongs to the main menu's view group, so it is not created during play. Its prefab, `UI/MainMenu/ManageSavesScreen`, still loads from `Resources`, and a copy of it works as the screen.
- The copied list does not scroll by itself: its content keeps a height of 0 and its scrollbar is inactive. Both can be switched on.
- That list is fixed to slots 0-2, and `ScreenshotMaker.LoadThumbnailScreenshot` finds images by slot number in the save folder. Stored saves need their own thumbnail loading.
- The `EscScreen` buttons are `CommonButton` objects set in its prefab. A copy of one works as a new item. Its text must be set with `ChangeLabel` and a text key: `LocalizableLabel` restores the text of its key when it first appears, which undoes `SetRawCaption`.
- A row is 332x40 units. A long name runs into the playtime next to it.

Read from the game code:

- `ConfirmDialogWindow` and `AlertDialogWindow` are loaded in every mode and can be reused.
- `InputFieldWrapper` handles text input, including controllers and the Steam keyboard. `BugReportScreen` uses it, and also shows how to hide a menu for a screenshot: it sets the alpha of its `CanvasGroup` to 0.
- From the main menu, the game loads a slot through the `GameStarted` event of `MainMenuGameMode`, which leads to the same `ProcessStartGame` that quickload uses. No game mode has to be removed first.
