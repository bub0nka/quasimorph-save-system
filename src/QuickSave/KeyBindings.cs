using System.Collections.Generic;
using MGSC;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>
  /// Actions in the game's own keybindings menu, which also stores the player's choices.
  /// </summary>
  internal static class KeyBindings
  {
    // The game stores the player's keys under these IDs, so they must not change.
    private const string QuickSaveId = "QM_SaveSystem_QuickSave";
    private const string QuickLoadId = "QM_SaveSystem_QuickLoad";

    // A separate layout keeps the game's keys from blocking these. Within one layout, only one
    // action per key is triggered.
    private const string Layout = "QM_SaveSystem";

    public static bool IsQuickSaveDown => IsDown(QuickSaveId);

    public static bool IsQuickLoadDown => IsDown(QuickLoadId);

    public static bool AreRegistered =>
      SingletonMonoBehaviour<InputController>.Instance.GetKey(QuickSaveId) != null
      && SingletonMonoBehaviour<InputController>.Instance.GetKey(QuickLoadId) != null;

    /// <summary>Must run after the configs are loaded and before the game creates InputController.</summary>
    public static void Register()
    {
      Data.Keybinding.AddRecord(QuickSaveId, new KeyRecord(QuickSaveId, KeyCode.F5));
      Data.Keybinding.AddRecord(QuickLoadId, new KeyRecord(QuickLoadId, KeyCode.F9));
    }

    public static void AddLabels()
    {
      GameTexts.Add($"gamekey.{QuickSaveId}.desc", Texts.Quicksave);
      GameTexts.Add($"gamekey.{QuickLoadId}.desc", Texts.Quickload);
    }

    private static bool IsDown(string id)
    {
      return SingletonMonoBehaviour<InputController>.Instance.IsKeyDown(id, Layout);
    }

    // The setter of Id is protected.
    private sealed class KeyRecord : GameKeyRecord
    {
      public KeyRecord(string id, KeyCode key)
      {
        Id = id;
        Layout = KeyBindings.Layout;
        OtherKeyIdToPress = string.Empty;
        AxisName = string.Empty;
        Bind1 = new List<KeyCode> { key };
        Bind2 = new List<KeyCode> { KeyCode.None };
        ControllerBind1 = new List<ControllerAction> { ControllerAction.None };
        ControllerBind2 = new List<ControllerAction> { ControllerAction.None };
        ExclusiveInputMode = new List<InputController.InputMode>();
        ForbiddenKeysToBind = new List<KeyCode>();
      }
    }
  }
}
