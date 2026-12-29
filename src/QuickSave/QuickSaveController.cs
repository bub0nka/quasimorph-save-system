using System;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>The quicksave and quickload keys, and their messages to the player.</summary>
  internal sealed class QuickSaveController
  {
    private readonly SnapshotStore _store;
    private readonly SnapshotActions _actions;
    private readonly Func<int> _limit;
    private readonly Func<State, bool> _isAllowed;

    /// <param name="limit">How many quicksaves to keep.</param>
    /// <param name="isAllowed">Whether the running campaign allows saves.</param>
    public QuickSaveController(
      SnapshotStore store, SnapshotActions actions, Func<int> limit, Func<State, bool> isAllowed)
    {
      _store = store;
      _actions = actions;
      _limit = limit;
      _isAllowed = isAllowed;
    }

    public void PollKeys(State state)
    {
      // The player may press the current keys while choosing new ones.
      if (_actions.IsBusy || UI.IsShowing<BindGameKeyWindow>())
      {
        return;
      }
      var isSave = KeyBindings.IsQuickSaveDown;
      if (!isSave && !KeyBindings.IsQuickLoadDown)
      {
        return;
      }
      if (!_isAllowed(state))
      {
        GameTexts.Notify(Texts.BlockedByDifficulty);
      }
      else if (isSave)
      {
        TryQuickSave(state);
      }
      else
      {
        TryQuickLoad(state);
      }
    }

    private void TryQuickSave(State state)
    {
      if (!GameStatus.IsIdle(state, allowInventory: GameStatus.CanSaveFromInventory(state)))
      {
        GameTexts.Notify(Texts.CannotQuicksaveNow);
        return;
      }
      _actions.SaveQuick(
        state,
        _limit(),
        onSaved: () => GameTexts.Notify(Texts.Quicksaved),
        onFailed: () => GameTexts.Notify(Texts.QuicksaveFailed));
    }

    private void TryQuickLoad(State state)
    {
      if (!_actions.CanLoad)
      {
        GameTexts.Notify(Texts.QuickloadUnsupported);
        return;
      }
      if (!GameStatus.IsIdle(state, allowInventory: true))
      {
        GameTexts.Notify(Texts.CannotQuickloadNow);
        return;
      }

      var slot = GameStatus.Slot(state);
      if (!_store.Exists(slot, SnapshotStore.Quick))
      {
        GameTexts.Notify(Texts.NoQuicksave);
        return;
      }
      var problem = _store.FindProblem(slot, SnapshotStore.Quick, Data.Global.SaveVersion);
      if (problem != null)
      {
        Log.Error($"Quicksave of slot {slot} cannot be loaded: {problem}.");
        GameTexts.Notify(Texts.QuicksaveUnusable);
        return;
      }

      _actions.Load(state, SnapshotStore.Quick);
    }
  }
}
