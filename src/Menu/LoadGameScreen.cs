using System;
using System.Collections.Generic;
using System.Linq;
using MGSC;
using TMPro;

namespace QM_SaveSystem
{
  /// <summary>Loads and deletes snapshots.</summary>
  [UIView]
  public sealed class LoadGameScreen : SnapshotListScreen
  {
    private TextMeshProUGUI _totalSize;

    protected override string TitleKey => MenuTexts.LoadGame;

    protected override void Initialize()
    {
      _totalSize = ScreenPrefab.FindTotalSize(transform);
    }

    protected override void OnOpening()
    {
      ShowTotalSize();
    }

    protected override void OnEnable()
    {
      base.OnEnable();
      if (Rows.Count > 0)
      {
        UI.Navigation.Select(Rows[0].Navigable);
      }
    }

    internal override IEnumerable<(SnapshotInfo Snapshot, string Title)> ListSnapshots()
    {
      return ListStored()
        .Concat(Number(Context.Store.ListQuick(Slot, Data.Global.SaveVersion), Texts.Quicksave))
        .Concat(Number(Context.Store.ListAuto(Slot, Data.Global.SaveVersion), Texts.Autosave));
    }

    private static IEnumerable<(SnapshotInfo Snapshot, string Title)> Number(
      List<SnapshotInfo> newestFirst, LocalizedText text)
    {
      var name = GameTexts.Get(text);
      return newestFirst.Select((snapshot, i) => (snapshot, i == 0 ? name : $"{name} ({i + 1})"));
    }

    internal override void PrepareRow(StoredSaveRow row)
    {
      row.Clicked += () => Confirm(MenuTexts.ConfirmLoad, row.Title, () => Load(row.Snapshot));
      row.DeleteClicked += () => Confirm(MenuTexts.ConfirmDelete, row.Title, () => Delete(row.Snapshot));
    }

    protected override void SetAllowed(bool isAllowed)
    {
      foreach (var row in Rows)
      {
        row.SetInteractable(isAllowed && Context.Actions.CanLoad && row.Snapshot.Problem == null);
      }
    }

    private void Load(SnapshotInfo snapshot)
    {
      if (!IsAllowed)
      {
        GameTexts.Notify(Texts.CannotLoadNow);
        return;
      }
      var problem = Context.Store.FindProblem(Slot, snapshot.Name, Data.Global.SaveVersion);
      if (problem != null)
      {
        Log.Error($"{snapshot.Name} of slot {Slot} cannot be loaded: {problem}.");
        GameTexts.Notify(Texts.SaveUnusable);
        return;
      }
      Context.Actions.Load(Context.State, snapshot.Name);
    }

    private void Delete(SnapshotInfo snapshot)
    {
      try
      {
        Context.Store.Delete(Slot, snapshot.Name);
        Log.Info($"Deleted {snapshot.Name} of slot {Slot}.");
      }
      catch (Exception e)
      {
        Log.Error($"Could not delete {snapshot.Name} of slot {Slot}: {e}");
        GameTexts.Notify(Texts.DeleteFailed);
      }
      Refresh();
      ShowTotalSize();
    }

    private void ShowTotalSize()
    {
      _totalSize.text = GameTexts.Get(Texts.TotalSize, Context.Store.SizeOf(Slot) / 1e6);
      Localization.ActualizeFontAndSize(_totalSize);
    }
  }
}
