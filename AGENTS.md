# AGENTS.md

QM_SaveSystem, a C# mod for the game Quasimorph that adds player-controlled saves: quicksave and quickload, a menu with multiple stored saves, autosaves, a settings page, and a rule in the campaign difficulty.

- [SPEC.md](SPEC.md): behavior and architecture. Read it before any functional change.
- [ISSUES.md](ISSUES.md): known and potential problems. Keep it current.
- [GLOSSARY.md](GLOSSARY.md): use these terms in code, docs and commits.

## Layout

```
src/                         project with the build, deploy, package and Workshop rules; manifest,
                             entry point, and code used by several features
src/Snapshots/               snapshot files, saving and loading them, deleting them with their campaign
src/QuickSave/               the keys
src/AutoSaves/               autosaves before events
src/Menu/                    save and load screens in the pause menu
src/Settings/                settings page
src/Difficulty/              save system rule
tests/QM_SaveSystem.Tests/   unit tests for the code without game types; need no game install
workshop/                    Steam Workshop page: item file template and picture
.editorconfig                code style and lint rules
Directory.Build.props        machine-specific paths and lint settings
```

## Build and deploy

Create `Directory.Build.local.props` first, see [README.md](README.md#build).

```
dotnet test tests/QM_SaveSystem.Tests
dotnet build src
dotnet format src --verify-no-changes
dotnet build src -t:Deploy
dotnet build src -c Release -t:Package
dotnet build src -c Release -t:Workshop
```

Builds also lint, with the rules in `.editorconfig`. Keep them free of warnings. `dotnet format src` without the option fixes formatting, except lines over 120 characters, which must be wrapped by hand. Do the same for `tests/QM_SaveSystem.Tests`.

For a release, attach the zip that `Package` writes, `src/bin/QM_SaveSystem-<version>.zip`, to a new release on GitHub. The version is from the project file; to use another, add `-p:Version=1.2.3`.

Close the game before deploying: it locks the loaded DLL. The game loads mods only at startup.

The game log is `Player.log` in the game's persistent data folder. The mod prefixes its lines with `[QM_SaveSystem]`.

## Rules

- Keep the `QM_SaveSystem/` snapshot folder and the key IDs unchanged: players' saves and keys depend on them. The same goes for the `PlayerPrefs` names in `SaveSettings.cs`.
- `SnapshotStore.cs`, `SnapshotManifest.cs`, `SnapshotInfo.cs`, `SaveNames.cs`, `CampaignRules.cs` and `Texts.cs` must not use game or Unity types: the tests compile them alone.
- Texts that players see belong in `Texts.cs`, in every language there. Show them with `GameTexts.cs`. Log messages stay in the code, in English.
- Private game members are accessed only through `GameAccess.cs`, `GameTexts.cs`, `MenuAccess.cs`, `SettingsMenu.cs`, `AutoSaves.cs` and `DifficultyRule.cs`.
- Never commit game DLLs, decompiled game code or machine-specific paths.
- Never delete or overwrite a player's save files outside the flows in [SPEC.md](SPEC.md). Back up the save folder before testing save or load code.
- `UniqueModName` in `modmanifest.json` and the assembly name must not change: the game stores mod order and enabled state by the first, and loads the second by name.

## Game modding notes

Observed in game version 1.1.625s (Unity 6000.6, Mono). Recheck after game updates.

- Entry points are `public static` methods marked `[Hook(ModHookType.X)]` that take an `IModContext`. The `Before*Loaded` hooks are invoked with other arguments; check the call site.
- Use at most one method per hook type. `UserModSystem.GrabMethods` registers the second and later ones twice.
- To add a key to the game's keybindings menu, add a record to `Data.Keybinding` in the `AfterConfigsLoaded` hook. The game builds its key list right after. See `KeyBindings.cs`.
- Exceptions thrown in a hook are caught by the game and only logged.
- Local mods load from `LocalUserPresets/<mod>/` in the persistent data folder, without the Steam Workshop.
- Harmony ships with the game as `0Harmony.dll`. Reference that copy; do not bundle another.
- Give each feature its own Harmony ID. If patching fails, `UnpatchAll(id)` would otherwise also remove the patches of another feature.
- Inspect game code one type at a time, which takes seconds: `ilspycmd -r <ManagedDir> -t MGSC.<Type> <ManagedDir>/Assembly-CSharp.dll`. To search for callers, decompile the whole assembly, which takes about 10 seconds: `ilspycmd -p -r <ManagedDir> -o <dir> <ManagedDir>/Assembly-CSharp.dll`. The output directory must be outside the repository.

### Startup and hooks

- Order: mods load, configs load, `AfterConfigsLoaded`, the game creates `InputController` and its other modules, `AfterBootstrap`, main menu.
- The dungeon and space update hooks run only while the mode is initialized and not finished. The dungeon one also needs a living player. Both keep running while a screen is open.
- If the same mod is installed from the Workshop and in `LocalUserPresets/`, the Workshop copy loads first and the local one is disabled as a duplicate.

### Game modes and loading

- `DungeonGameMode` and `SpaceGameMode` are created for each load and removed with the private `KillDungeon` and `KillSpaceMode` of `GameModeStateMachine`. Both do nothing if there is no such mode.
- Set the mode's private `_finished` before a fade that ends it. Otherwise it keeps processing turns and can end the raid during the fade.
- Hide the HUD with `UI.HideAll` before a dungeon is removed, as `DungeonGameMode.FinishGame` does. The slots of its vest panel come from `UI.Pools.ItemSlots`, which all containers share. If they are on screen when the HUD is destroyed, they return to the pool broken and later appear as dead squares in any container.
- Dungeon scenarios stay `IsRunning` for the whole mission, so the flag does not show that a cutscene is playing. Check for open screens instead.
- Unity silently abandons a coroutine when a nested one throws. Run load code through `SafeCoroutine`, which catches exceptions.
- A `NullReferenceException` in `Spaceship.Update` after loading into space is a bug of the game and appears without this mod.
- `SaveManager.SaveGame` writes its files before it returns, which takes 0.35 to 0.5 seconds on a mission. Only the thumbnail comes later, and not while a fade is on.
- When a mission or station visit starts, the game saves in space mode, removes the dungeon files, and overwrites the save once the dungeon exists. A copy of the state before the mission must be made right after the first save. See `AutoSaves.cs`.
- `SaveManager.RemoveSlotSave` has two callers: the delete button in `ManageSavesScreen`, and `GameModeStateMachine.DungeonFinished` on game over, while the `DungeonGameMode` still exists.

### Screens

- A mod adds a screen with a `MonoBehaviour` class marked `[UIView]`. The game finds it in the mod's assembly and creates it with the other screens.
- The `ResourcesLoad` hook must return its prefab for `UI/Global/<class name>`, or `UI/<group>/<class name>` if the attribute names a `GameLoopGroup`. Without a prefab, `UI.LoadViews` throws. The path has the separator of the operating system.
- Build a prefab from a game prefab by copying it under an inactive parent, so that none of its code runs. See `ScreenPrefab.cs`.
- `GameSettingsScreen` shows the page in `_settingsPages` whose `Page` matches. A page added to that array works like the game's own, including reset, which needs the text key `ui.settings.<page>.confirmReset`. Rows and buttons are in layout groups and position themselves.
- The game's prefabs can be inspected without starting it, by reading `resources.assets` with the Python package UnityPy. It cannot read the fields of the game's own components, only their class names and raw data.
- The game keeps its settings in `PlayerPrefs`, and so does QM_SaveSystem. See `SaveSettings.cs`.
- Set the text of a copied button with a text key, not `SetRawCaption`. See `GameTexts.cs`.

### Difficulty

- The preset IDs differ from the names players see: `Easy` is Normal, `Normal` is Hard, and `Hard` is Unfair.
- `CustomDifficultyScreen` shows every record in `Data.DifficultySettings` and reads its value from the property of `DifficultyPreset` with the same name. A rule without a property needs patches, see `DifficultyRule.cs`. On the page `general`, shown as Start, it also has to be hidden from `SetPreset` during a campaign, which copies the properties of that page's rules and fails if one is missing.
- `Customizable` is whether a rule can be changed during a campaign. `ImmutableDifficulty`, on by default for Unfair, locks all of them.
- Unavailable commands are red (`Colors.Red`) and not interactable, see `CommonContextMenu.SetupCommand`. Yellow marks first letters and selection.

### Publishing to the Steam Workshop

QM_SaveSystem is uploaded with SteamCMD from the files that the `Workshop` target prepares, which needs `rsvg-convert` for the picture. The page is defined in `workshop/`, and each upload overwrites it. Keep `publishedfileid` in `item.vdf`: without it, an upload creates a second item. `visibility` is also set by each upload: `2` is only the author, `0` is everyone. SteamCMD has no key for tags. Before each upload, write the changes of the version into `changenote`, without double quotes: without it, the entry in the change notes is empty.

The game also has console commands for it. Not tried yet; described here from its code. The console must be enabled, for example by the Workshop mod DeveloperConsoleMod.

- `mod_createworkshopitem <contentPath>` creates a new item each time it runs and prints its ID. Keep the ID.
- `mod_updateworkshopitem <item_id> <contentPath> [update_thumbnail]` uploads the folder, the tags from the manifest, and `thumbnail.png` if present.
- Run them in the main menu. A console command in a loaded campaign disables its achievements.
- Neither sets a description. Write it on the Steam page.
- The whole folder is uploaded, so it must hold only the DLL, `modmanifest.json` and `thumbnail.png`.
