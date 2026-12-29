using System;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>What the running game is doing.</summary>
  internal static class GameStatus
  {
    /// <summary>The active slot, or -1 if no campaign is running.</summary>
    public static int Slot(State state)
    {
      return state.Get<SavedGameMetadata>()?.Slot ?? -1;
    }

    /// <summary>Whether a snapshot can be saved or loaded without breaking the running game.</summary>
    /// <param name="openMenu">A screen that may be open, because it closes before saving or loading.</param>
    public static bool IsIdle(State state, bool allowInventory, Type openMenu = null)
    {
      if (Slot(state) < 0 || UI.Fade.FadeEnabled)
      {
        return false;
      }
      if (state.Get<DungeonGameMode>() != null)
      {
        return (!UI.IsAnyShowing(typeof(DungeonHudScreen), openMenu) || (allowInventory && IsOnlyInventoryOpen()))
          && state.Get<PlayerCommandQueue>().Empty
          && TurnSystem.CanProcessPlayerTurn(
            state.Get<TurnController>(), state.Get<TurnMetadata>(), state.Get<Creatures>());
      }
      return state.Get<SpaceGameMode>() != null
        && !UI.IsAnyShowing(typeof(SpaceHudScreen), openMenu)
        && !state.Get<TravelMetadata>().IsInTravel;
    }

    // A dragged item is in no storage, so a save would lose it. On station visits, quest items left
    // in the station's stash are handed back only when the inventory closes.
    public static bool CanSaveFromInventory(State state)
    {
      return !UI.Drag.IsDragging && !state.Get<RaidMetadata>().StationVisit;
    }

    private static bool IsOnlyInventoryOpen()
    {
      return UI.IsShowing<InventoryScreen>()
        && !UI.IsAnyShowing(
          typeof(DungeonHudScreen), typeof(InventoryScreen), typeof(CorpseInspectWindow), typeof(MonsterInspectWindow));
    }
  }
}
