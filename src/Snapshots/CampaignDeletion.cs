using System;
using System.Reflection;
using HarmonyLib;
using MGSC;
using TMPro;

namespace QM_SaveSystem
{
  /// <summary>
  /// Deletes a campaign's snapshots when the player deletes the campaign in the main menu.
  /// The game has no hook for this, so two of its methods are patched.
  /// </summary>
  internal static class CampaignDeletion
  {
    private const int NoSlot = -1;

    private static SnapshotStore _store;
    private static State _state;
    private static FieldInfo _dialogCaption;

    // The slot whose confirmation dialog was last shown with the number of stored saves.
    private static int _announcedSlot = NoSlot;

    /// <summary>Throws if the game does not have the expected members. Snapshots are then never deleted.</summary>
    public static void Enable(SnapshotStore store, State state)
    {
      _store = store;
      _state = state;
      _dialogCaption = GameAccess.ConfirmDialogCaption();
      var askToDelete = GameAccess.AskToDeleteSlot();
      var deleteSlot = GameAccess.DeleteSlot();

      var harmony = new Harmony(typeof(CampaignDeletion).Assembly.GetName().Name);
      try
      {
        harmony.Patch(askToDelete, postfix: new HarmonyMethod(typeof(CampaignDeletion), nameof(AfterAsking)));
        harmony.Patch(deleteSlot, postfix: new HarmonyMethod(typeof(CampaignDeletion), nameof(AfterDeleting)));
      }
      catch
      {
        harmony.UnpatchAll(harmony.Id);
        throw;
      }
    }

    // __0 is Harmony's name for the first argument, the campaign slot.
    private static void AfterAsking(int __0)
    {
      _announcedSlot = NoSlot;
      try
      {
        var count = _store.CountStored(__0);
        if (count > 0)
        {
          var caption = (TextMeshProUGUI)_dialogCaption.GetValue(UI.Get<ConfirmDialogWindow>());
          var text = count == 1 ? Texts.AlsoDeletesOne : Texts.AlsoDeletesMany;
          caption.text += "\n" + GameTexts.Get(text, count);
        }
        _announcedSlot = __0;
      }
      catch (Exception e)
      {
        Log.Error($"Could not announce the stored saves of slot {__0}. They will be kept: {e}");
      }
    }

    private static void AfterDeleting(int __0)
    {
      var announced = _announcedSlot == __0;
      _announcedSlot = NoSlot;
      try
      {
        // The game also deletes the slot on game over, while the dungeon still exists.
        if (!announced || _state.Get<DungeonGameMode>() != null)
        {
          Log.Info($"The game deleted slot {__0}. Its snapshots are kept.");
          return;
        }
        _store.DeleteSlot(__0);
        Log.Info($"Deleted the snapshots of slot {__0} with its campaign.");
      }
      catch (Exception e)
      {
        Log.Error($"Could not delete the snapshots of slot {__0}: {e}");
      }
    }
  }
}
