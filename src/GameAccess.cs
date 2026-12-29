using System;
using System.Collections;
using System.Reflection;
using MGSC;
using TMPro;

namespace QM_SaveSystem
{
  /// <summary>
  /// Private game members. Those needed for quickload are looked up by the constructor, which throws
  /// if a game update changed any of them, so a mismatch is found at startup and not halfway through
  /// a load. The static methods serve other features and do not affect quickload.
  /// </summary>
  internal sealed class GameAccess
  {
    private readonly MethodInfo _killDungeon = Coroutine("KillDungeon");
    private readonly MethodInfo _killSpaceMode = Coroutine("KillSpaceMode");
    private readonly MethodInfo _goToMainMenu = Coroutine("GoToMainMenu");
    private readonly MethodInfo _processStartGame = Coroutine(
      "ProcessStartGame", typeof(bool), typeof(int), typeof(DifficultyPreset), typeof(bool));

    private readonly FieldInfo _dungeonFinished = FinishedField(typeof(DungeonGameMode));
    private readonly FieldInfo _spaceFinished = FinishedField(typeof(SpaceGameMode));

    public IEnumerator KillDungeon(GameModeStateMachine machine)
    {
      return (IEnumerator)_killDungeon.Invoke(machine, null);
    }

    public IEnumerator KillSpaceMode(GameModeStateMachine machine)
    {
      return (IEnumerator)_killSpaceMode.Invoke(machine, null);
    }

    public IEnumerator GoToMainMenu(GameModeStateMachine machine)
    {
      return (IEnumerator)_goToMainMenu.Invoke(machine, null);
    }

    public IEnumerator LoadSlot(GameModeStateMachine machine, int slot)
    {
      return (IEnumerator)_processStartGame.Invoke(machine, new object[] { false, slot, null, false });
    }

    /// <summary>Stops the mode from processing turns or ending the raid.</summary>
    public void MarkFinished(DungeonGameMode dungeon)
    {
      _dungeonFinished.SetValue(dungeon, true);
    }

    /// <summary>Stops the mode from updating or starting a mission.</summary>
    public void MarkFinished(SpaceGameMode space)
    {
      _spaceFinished.SetValue(space, true);
    }

    /// <summary>The handler that opens the confirmation dialog for deleting a campaign slot.</summary>
    public static MethodInfo AskToDeleteSlot()
    {
      return SlotMethod(typeof(ManageSavesScreen), "SlotOnRemoveSlot", BindingFlags.NonPublic);
    }

    public static MethodInfo DeleteSlot()
    {
      return SlotMethod(typeof(SaveManager), nameof(SaveManager.RemoveSlotSave), BindingFlags.Public);
    }

    public static FieldInfo ConfirmDialogCaption()
    {
      var field = typeof(ConfirmDialogWindow).GetField("_caption", BindingFlags.Instance | BindingFlags.NonPublic);
      if (field == null || field.FieldType != typeof(TextMeshProUGUI))
      {
        throw new MissingFieldException(nameof(ConfirmDialogWindow), "_caption");
      }
      return field;
    }

    private static MethodInfo SlotMethod(Type type, string name, BindingFlags visibility)
    {
      return type.GetMethod(name, BindingFlags.Instance | visibility, null, new[] { typeof(int) }, null)
        ?? throw new MissingMethodException(type.Name, name);
    }

    private static MethodInfo Coroutine(string name, params Type[] parameters)
    {
      var method = typeof(GameModeStateMachine).GetMethod(
        name, BindingFlags.Instance | BindingFlags.NonPublic, null, parameters, null);
      if (method == null || method.ReturnType != typeof(IEnumerator))
      {
        throw new MissingMethodException(nameof(GameModeStateMachine), name);
      }
      return method;
    }

    private static FieldInfo FinishedField(Type type)
    {
      var field = type.GetField("_finished", BindingFlags.Instance | BindingFlags.NonPublic);
      if (field == null || field.FieldType != typeof(bool))
      {
        throw new MissingFieldException(type.Name, "_finished");
      }
      return field;
    }
  }
}
