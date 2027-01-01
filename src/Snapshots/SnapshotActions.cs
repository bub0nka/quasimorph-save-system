using System;
using System.Collections;
using System.IO;
using MGSC;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>
  /// Saves the running campaign to a snapshot and loads one into it. The caller first checks that
  /// <see cref="GameStatus"/> allows it, and tells the player about the result.
  /// </summary>
  internal sealed class SnapshotActions
  {
    private readonly SnapshotStore _store;
    private readonly GameAccess _game;
    private readonly Func<bool> _compress;

    /// <param name="game">Null if this game version is not supported; loading is then disabled.</param>
    /// <param name="compress">Whether to compress new saves.</param>
    public SnapshotActions(SnapshotStore store, GameAccess game, Func<bool> compress)
    {
      _compress = compress;
      _store = store;
      _game = game;
    }

    public bool IsBusy { get; private set; }

    public bool CanLoad => _game != null;

    /// <param name="name">The stored save to replace, or null to create a new one.</param>
    /// <param name="onFailed">Called after the error is logged. The previous save was kept.</param>
    public void SaveStored(State state, string name, string displayName, Action onSaved, Action onFailed)
    {
      Save(
        state,
        name ?? "a new stored save",
        slot => Store(compress =>
        {
          if (name == null)
          {
            _store.CreateStored(
              slot, Data.Global.SaveVersion, Application.version, displayName, compress);
          }
          else
          {
            _store.Capture(
              slot, name, Data.Global.SaveVersion, Application.version, displayName, compress);
          }
        }),
        onSaved,
        onFailed);
    }

    /// <param name="limit">How many quicksaves to keep.</param>
    /// <param name="onFailed">Called after the error is logged. All previous quicksaves were kept.</param>
    public void SaveQuick(State state, int limit, Action onSaved, Action onFailed)
    {
      var displayName = SnapshotNames.AutoName(state);
      Save(
        state,
        "the quicksave",
        slot =>
        {
          Store(compress => _store.CaptureQuick(
            slot, Data.Global.SaveVersion, Application.version, displayName, compress));
          Trim(() => _store.TrimQuick(slot, limit));
        },
        onSaved,
        onFailed);
    }

    /// <summary>Saves the game before this returns, and stores the autosave when the thumbnail is there.</summary>
    /// <param name="limit">How many autosaves to keep.</param>
    /// <param name="onFailed">Called after the error is logged.</param>
    public void SaveAuto(State state, int limit, Action onFailed)
    {
      Save(state, "an autosave", slot => StoreAuto(slot, limit), onSaved: () => { }, onFailed);
    }

    /// <summary>Stores the save that the game has just written as an autosave, before this returns.</summary>
    /// <param name="previousSave"><see cref="LastGameSave"/> from before the game saved.</param>
    /// <param name="limit">How many autosaves to keep.</param>
    public void StoreGameSaveAsAuto(State state, DateTime previousSave, int limit)
    {
      RequireNewGameSave(state, previousSave);
      var slot = GameStatus.Slot(state);
      StoreAuto(slot, limit);
      Log.Info($"Saved an autosave of slot {slot}.");
    }

    /// <summary>When the game last saved the active slot.</summary>
    public static DateTime LastGameSave(State state)
    {
      // The game writes this file last.
      return File.GetLastWriteTimeUtc(
        Path.Combine(Application.persistentDataPath, $"slot_{GameStatus.Slot(state)}_session.dat"));
    }

    /// <summary>
    /// Loads a snapshot of the active slot, which must have no problem. If that fails, the slot's files
    /// are put back and the game returns to the main menu.
    /// </summary>
    public void Load(State state, string name)
    {
      var slot = GameStatus.Slot(state);
      var restored = false;
      Start(LoadSteps(state, slot, name, () => restored = true), e =>
      {
        Log.Error($"Loading {name} of slot {slot} failed: {e}");
        if (restored)
        {
          RollBack(slot);
        }
        var machine = state.Get<GameModeStateMachine>();
        machine.StartCoroutine(_game.GoToMainMenu(machine));
      });
    }

    // SaveGame hides its errors, so an old file is the only sign that it failed.
    private static void RequireNewGameSave(State state, DateTime previousSave)
    {
      if (LastGameSave(state) == previousSave)
      {
        throw new IOException("The game did not write its save.");
      }
    }

    private void StoreAuto(int slot, int limit)
    {
      Store(compress => _store.CreateAuto(slot, Data.Global.SaveVersion, Application.version, compress));
      Trim(() => _store.TrimAuto(slot, limit));
    }

    // Compression needs a native library of the game's runtime. A save must not fail because of it.
    private void Store(Action<bool> store)
    {
      if (!_compress())
      {
        store(false);
        return;
      }
      try
      {
        store(true);
      }
      catch (Exception e)
      {
        Log.Error($"Could not write a compressed save. Trying without compression: {e}");
        store(false);
      }
    }

    // The new save is complete, so an error here must not make it look failed.
    private static void Trim(Action trim)
    {
      try
      {
        trim();
      }
      catch (Exception e)
      {
        Log.Error($"Could not delete old saves: {e}");
      }
    }

    private void Save(State state, string what, Action<int> store, Action onSaved, Action onFailed)
    {
      Start(SaveSteps(state, what, store, onSaved), e =>
      {
        Log.Error($"Saving {what} failed: {e}");
        onFailed();
      });
    }

    private static IEnumerator SaveSteps(State state, string what, Action<int> store, Action onSaved)
    {
      var slot = GameStatus.Slot(state);
      var previousSave = LastGameSave(state);
      state.Get<SaveManager>().SaveGame(takeScreenShot: true);
      RequireNewGameSave(state, previousSave);

      // The game writes the thumbnail at the end of the frame.
      yield return new WaitForEndOfFrame();
      yield return new WaitForEndOfFrame();

      store(slot);
      Log.Info($"Saved {what} of slot {slot}.");
      onSaved();
    }

    private IEnumerator LoadSteps(State state, int slot, string name, Action onRestored)
    {
      Log.Info($"Loading {name} of slot {slot}.");

      // An open inventory cleans up when it closes, which needs the running mission.
      UI.BackToDefault();

      var machine = state.Get<GameModeStateMachine>();
      var dungeon = state.Get<DungeonGameMode>();
      var space = state.Get<SpaceGameMode>();
      if (dungeon != null)
      {
        // The HUD shows the vest in slots from a pool that all containers share. Slots that are on screen
        // when the HUD is destroyed still return to the pool, but no longer work.
        UI.HideAll();
        _game.MarkFinished(dungeon);
      }
      if (space != null)
      {
        _game.MarkFinished(space);
      }

      yield return UI.Fade.ProcessFadeIn();

      if (dungeon != null)
      {
        // The game does this whenever a dungeon ends.
        var mercenaries = state.Get<Mercenaries>();
        mercenaries.MercenaryInRaid?.ClearDependencies();
        mercenaries.MutatedQuasimorph?.ClearDependencies();
      }
      yield return _game.KillDungeon(machine);
      yield return _game.KillSpaceMode(machine);

      _store.Restore(slot, name, Data.Global.SaveVersion, Application.version);
      onRestored();

      // The first step is a fade from clear. The screen is already black, so it would flash.
      var load = _game.LoadSlot(machine, slot);
      load.MoveNext();
      while (load.MoveNext())
      {
        yield return load.Current;
      }

      if (state.Get<DungeonGameMode>() == null && state.Get<SpaceGameMode>() == null)
      {
        // The game has already returned to the main menu and shown its error.
        Log.Error($"The game could not load {name} of slot {slot}.");
        RollBack(slot);
        yield break;
      }
      Log.Info($"Loaded {name} of slot {slot}.");
      DeleteLoadBackup(slot);
    }

    // The load succeeded, so an error here must not undo it.
    private void DeleteLoadBackup(int slot)
    {
      try
      {
        _store.DeleteLoadBackup(slot);
      }
      catch (Exception e)
      {
        Log.Error($"Could not delete the load backup of slot {slot}: {e}");
      }
    }

    private void RollBack(int slot)
    {
      try
      {
        _store.RollBack(slot);
        Log.Info($"Slot {slot} was put back to its state before the load.");
      }
      catch (Exception e)
      {
        Log.Error($"Could not put slot {slot} back; its files are in the {SnapshotStore.LoadBackup} folder: {e}");
      }
    }

    private void Start(IEnumerator operation, Action<Exception> onError)
    {
      IsBusy = true;
      SafeCoroutine.Start(operation, () => IsBusy = false, onError);
    }
  }
}
