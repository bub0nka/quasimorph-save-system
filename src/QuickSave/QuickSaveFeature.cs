using System;
using MGSC;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>
  /// Quicksave, quickload and the deletion of snapshots. <see cref="ModEntry"/> forwards its hooks to
  /// the methods of the same name.
  /// </summary>
  internal sealed class QuickSaveFeature
  {
    private readonly Func<int> _limit;
    private readonly Func<bool> _compress;
    private readonly Func<State, bool> _isAllowed;

    private QuickSaveController _controller;

    /// <param name="limit">How many quicksaves to keep.</param>
    /// <param name="compress">Whether to compress new saves.</param>
    /// <param name="isAllowed">Whether the running campaign allows saves.</param>
    public QuickSaveFeature(Func<int> limit, Func<bool> compress, Func<State, bool> isAllowed)
    {
      _isAllowed = isAllowed;
      _compress = compress;
      _limit = limit;
    }

    /// <summary>Available after <see cref="AfterBootstrap"/>.</summary>
    public SnapshotStore Store { get; private set; }

    /// <summary>Available after <see cref="AfterBootstrap"/>.</summary>
    public SnapshotActions Actions { get; private set; }

    public static void AfterConfigsLoaded()
    {
      KeyBindings.Register();
      try
      {
        KeyBindings.AddLabels();
      }
      catch (Exception e)
      {
        Log.Error($"The keybindings menu will show raw names for the keys: {e.Message}");
      }
    }

    public void AfterBootstrap(State state)
    {
      var version = typeof(QuickSaveFeature).Assembly.GetName().Version.ToString(3);
      Log.Info($"Version {version} loaded.");

      if (!KeyBindings.AreRegistered)
      {
        Log.Error("The game did not accept the quicksave and quickload keys. They will not work.");
      }

      GameAccess game = null;
      try
      {
        game = new GameAccess();
        Log.Info("Quicksave and quickload are ready.");
      }
      catch (Exception e)
      {
        Log.Error($"Quickload is disabled, this game version is not supported: {e.Message}");
      }

      Store = new SnapshotStore(Application.persistentDataPath);
      Actions = new SnapshotActions(Store, game, _compress);
      _controller = new QuickSaveController(Store, Actions, _limit, _isAllowed);

      try
      {
        CampaignDeletion.Enable(Store, state);
      }
      catch (Exception e)
      {
        Log.Error($"Snapshots will be kept when a campaign is deleted, this game version is not supported: {e}");
      }
    }

    public void Update(State state)
    {
      _controller.PollKeys(state);
    }
  }
}
