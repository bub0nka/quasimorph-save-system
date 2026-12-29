using System;
using System.Collections.Generic;
using System.Linq;
using MGSC;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>
  /// A list of the active slot's snapshots. The prefabs of the screens come from <see cref="ScreenPrefab"/>.
  /// </summary>
  public abstract class SnapshotListScreen : MonoBehaviour
  {
    private readonly List<StoredSaveRow> _rows = new List<StoredSaveRow>();

    /// <summary>Shows the screen for the active slot. Going back leads to the pause menu.</summary>
    internal static void Open<T>(MenuContext context) where T : SnapshotListScreen
    {
      try
      {
        var screen = UI.Get<T>();
        var isNew = screen.Context == null;
        screen.Context = context;
        screen.Slot = GameStatus.Slot(context.State);
        if (isNew)
        {
          screen.SetTitle();
          screen.Initialize();
        }
        screen.Refresh();
        context.Access.ScrollRect(screen.Parts).content.anchoredPosition = Vector2.zero;
        screen.OnOpening();
      }
      catch (Exception e)
      {
        Log.Error($"Could not open {typeof(T).Name}: {e}");
        GameTexts.Notify(Texts.ListFailed);
        return;
      }
      UI.Chain<T>().HideAll().Show().Fallback<EscScreen>();
    }

    internal MenuContext Context { get; private set; }

    internal int Slot { get; private set; }

    internal IReadOnlyList<StoredSaveRow> Rows => _rows;

    protected abstract string TitleKey { get; }

    /// <summary>Whether the running game can be saved or replaced now.</summary>
    protected bool IsAllowed =>
      !Context.Actions.IsBusy
      && GameStatus.IsIdle(Context.State, allowInventory: false, openMenu: GetType());

    private ManageSavesScreen Parts => GetComponent<ManageSavesScreen>();

    /// <summary>Runs once, before the screen is first shown.</summary>
    protected virtual void Initialize()
    {
    }

    /// <summary>Runs before the screen is shown, with the list filled.</summary>
    protected virtual void OnOpening()
    {
    }

    /// <summary>Runs in every frame.</summary>
    protected abstract void SetAllowed(bool isAllowed);

    internal abstract IEnumerable<(SnapshotInfo Snapshot, string Title)> ListSnapshots();

    internal abstract void PrepareRow(StoredSaveRow row);

    protected virtual void OnEnable()
    {
    }

    internal IEnumerable<(SnapshotInfo Snapshot, string Title)> ListStored()
    {
      return Context.Store.ListStored(Slot, Data.Global.SaveVersion)
        .Select(snapshot => (snapshot, snapshot.DisplayName ?? GameTexts.Get(Texts.Unnamed)));
    }

    protected void Refresh()
    {
      foreach (var row in _rows)
      {
        row.Destroy();
      }
      _rows.Clear();

      var parent = Context.Access.RowParent(Parts).transform;
      foreach (var (snapshot, title) in ListSnapshots())
      {
        var row = new StoredSaveRow(Context, ScreenPrefab.RowOf(GetType()), parent, Slot, snapshot, title);
        PrepareRow(row);
        _rows.Add(row);
      }

      // By the date in the row, which only the files of the snapshot tell.
      var newestFirst = _rows.OrderByDescending(row => row.SavedAt).ToList();
      _rows.Clear();
      _rows.AddRange(newestFirst);
      foreach (var row in _rows)
      {
        row.MoveToEnd();
      }
    }

    internal static void Confirm(string textKey, string name, Action action)
    {
      UI.Chain<ConfirmDialogWindow>().Invoke(dialog => dialog.Configure(
        option =>
        {
          if (option == ConfirmDialogWindow.Option.Yes)
          {
            action();
          }
        },
        textKey,
        focusOnApply: false,
        arg0: name)).Show();
    }

    private void Update()
    {
      if (Context != null)
      {
        SetAllowed(IsAllowed);
      }
    }

    private void SetTitle()
    {
      var title = transform.Find("Window/CaptionBlock/Caption");
      if (title != null)
      {
        title.GetComponent<LocalizableLabel>().ChangeLabel(TitleKey);
      }
    }
  }
}
