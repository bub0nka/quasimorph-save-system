using System;
using System.Reflection;
using HarmonyLib;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>
  /// Makes an autosave before the events in <see cref="AutoSaveEvent"/>. The game has no hooks for them,
  /// so its methods are patched. An error here must never stop the event itself.
  /// </summary>
  internal static class AutoSaves
  {
    private const BindingFlags AnyVisibility = BindingFlags.Public | BindingFlags.NonPublic;

    private static State _state;
    private static SnapshotActions _actions;

    // Set while the game starts a mission or a visit: when it last saved before that.
    private static DateTime? _previousSave;

    /// <summary>Throws if the game does not have the expected members. No autosaves are then made.</summary>
    public static void Enable(State state, SnapshotActions actions)
    {
      _state = state;
      _actions = actions;
      var startMission = Method(typeof(SpaceGameMode), "StartMission", BindingFlags.Instance);
      var visitStation = Method(typeof(SpaceGameMode), "VisitStation", BindingFlags.Instance);
      var saveGame = Method(typeof(SaveManager), nameof(SaveManager.SaveGame), BindingFlags.Instance);
      var startTravel = Method(typeof(TravelSystem), nameof(TravelSystem.StartSpaceshipTravel), BindingFlags.Static);
      var jump = Method(
        typeof(BramEngineDepartment), nameof(BramEngineDepartment.InvokeRequestAction), BindingFlags.Instance);

      // Not the ID of CampaignDeletion, whose patches would otherwise be removed below as well.
      var harmony = new Harmony("QM_SaveSystem.AutoSaves");
      try
      {
        harmony.Patch(startMission, prefix: Patch(nameof(BeforeMission)), finalizer: Patch(nameof(AfterStart)));
        harmony.Patch(visitStation, prefix: Patch(nameof(BeforeVisit)), finalizer: Patch(nameof(AfterStart)));
        harmony.Patch(saveGame, postfix: Patch(nameof(AfterGameSave)));
        harmony.Patch(startTravel, prefix: Patch(nameof(BeforeTravel)));
        harmony.Patch(jump, prefix: Patch(nameof(BeforeJump)));
      }
      catch
      {
        harmony.UnpatchAll(harmony.Id);
        throw;
      }
    }

    private static void BeforeMission() => ExpectGameSave(AutoSaveEvent.Mission);

    private static void BeforeVisit() => ExpectGameSave(AutoSaveEvent.StationVisit);

    private static void AfterStart() => _previousSave = null;

    private static void BeforeTravel() => Save(AutoSaveEvent.Travel);

    private static void BeforeJump(BramEngineDepartment __instance)
    {
      Try(() =>
      {
        // The method also handles the way back, and does nothing if a jump is not possible.
        var travel = _state.Get<TravelMetadata>();
        if (__instance.CanJump && !travel.IsInTravel && !travel.IsInBramfatura)
        {
          Save(AutoSaveEvent.BramfaturaJump);
        }
      });
    }

    // The game saves by itself when it starts a mission or a visit, but not if a mission is blocked or
    // the tutorial starts it. Copying that save avoids saving twice, which takes about half a second.
    private static void ExpectGameSave(AutoSaveEvent autoSaveEvent)
    {
      Try(() =>
      {
        if (CanSave(autoSaveEvent))
        {
          _previousSave = SnapshotActions.LastGameSave(_state);
        }
      });
    }

    // Must finish before this returns: the game soon replaces the save with that of the dungeon.
    private static void AfterGameSave()
    {
      if (_previousSave == null)
      {
        return;
      }
      var previousSave = _previousSave.Value;
      _previousSave = null;
      Try(() => _actions.StoreGameSaveAsAuto(_state, previousSave, SaveSettings.AutoLimit));
    }

    private static void Save(AutoSaveEvent autoSaveEvent)
    {
      Try(() =>
      {
        if (CanSave(autoSaveEvent))
        {
          _actions.SaveAuto(_state, SaveSettings.AutoLimit, onFailed: NotifyFailed);
        }
      });
    }

    private static bool CanSave(AutoSaveEvent autoSaveEvent)
    {
      if (!SaveSettings.IsEnabled(autoSaveEvent) || GameStatus.Slot(_state) < 0
        || !DifficultyRule.AreSavesAllowed(_state))
      {
        return false;
      }
      if (_actions.IsBusy)
      {
        Log.Info($"No autosave before {autoSaveEvent}: another save or load is running.");
        return false;
      }
      return true;
    }

    private static void Try(Action action)
    {
      try
      {
        action();
      }
      catch (Exception e)
      {
        Log.Error($"Autosave failed: {e}");
        NotifyFailed();
      }
    }

    private static void NotifyFailed()
    {
      try
      {
        GameTexts.Notify(Texts.AutosaveFailed);
      }
      catch (Exception e)
      {
        Log.Error($"Could not show a notification: {e.Message}");
      }
    }

    private static HarmonyMethod Patch(string name) => new HarmonyMethod(typeof(AutoSaves), name);

    private static MethodInfo Method(Type type, string name, BindingFlags kind)
    {
      return type.GetMethod(name, kind | AnyVisibility) ?? throw new MissingMethodException(type.Name, name);
    }
  }
}
