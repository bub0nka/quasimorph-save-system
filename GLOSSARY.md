# Glossary

| Term | Meaning |
|------|---------|
| Campaign slot | One of the game's 3 playthroughs, numbered 0-2. `SavedGameMetadata.Slot` in game code. |
| Active slot | The campaign slot currently being played. |
| Game save | The files the game itself writes for a campaign slot (`slot_N_*`). |
| Game autosave | The game's second set of files for a campaign slot (`autosave_slot_N_*`), written on entering a dungeon and at checkpoints. Not created by this mod. |
| Snapshot | A copy of a campaign slot's game save and game autosave, stored by this mod. |
| Quicksave | The snapshot that the quicksave key writes, F5 by default. Also the act of writing it. Without "older", the newest one of a campaign slot. |
| Older quicksave | A previous quicksave that the mod keeps, up to a limit. |
| Autosave | A snapshot the mod makes by itself before an event, such as a mission. Not the game autosave. |
| Quickload | Restoring the quicksave of the active slot with the quickload key, F9 by default. |
| Load backup | The active slot's files from just before a load of a snapshot, stored in `before_load/` and deleted once the load has succeeded. |
| Game over | The end of a campaign when the Boss dies or aborts a mission. The Boss is the last character, given to the player after all mercenaries are permanently lost, which only happens if the difficulty makes their deaths permanent (`RevivePenalty.PermanentDeath`). The game then deletes the campaign slot. Losing a single mercenary is not a game over. `GameFinishedReason.GameOver` in game code. |
| Manifest | `manifest.json` in a snapshot, listing its files and versions. |
| Stored save | A snapshot the player creates and manages in the mod's menu. |
| Save system rule | The rule "Save system" that the mod adds to the campaign's difficulty. It decides whether the campaign can be saved and loaded with it. |
| Dungeon mode | Turn-based play on a mission or station. `DungeonGameMode` in game code. |
| Space mode | Play on the ship and star map. `SpaceGameMode` in game code. |
| Hook | A mod method the game calls at a fixed point. `ModHookType` in game code. |
| Persistent data folder | Unity's `Application.persistentDataPath`, where the game keeps its saves and log. |
