using System;
using System.Globalization;
using System.IO;
using MGSC;
using SimpleJSON;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>One row of a list of snapshots, made from the game's row for a campaign slot.</summary>
  internal sealed class StoredSaveRow
  {
    // The game's rows look for the thumbnail of a campaign slot. There is none with this number.
    private const int NoSlot = 1000;

    private readonly MenuContext _context;
    private readonly SavedSlotPanel _panel;

    public StoredSaveRow(
      MenuContext context, GameObject prefab, Transform parent, int slot, SnapshotInfo snapshot, string title)
    {
      _context = context;
      Snapshot = snapshot;
      Title = title;

      var row = UnityEngine.Object.Instantiate(prefab, parent, worldPositionStays: false);
      _panel = row.GetComponent<SavedSlotPanel>();
      _panel.SetSlotId(NoSlot);
      _panel.OnStartGame += (id, isNew) => Clicked?.Invoke();
      _panel.OnRemoveSlot += id => DeleteClicked?.Invoke();
      Fill(slot);
      row.SetActive(true);
    }

    public event Action Clicked;

    public event Action DeleteClicked;

    public SnapshotInfo Snapshot { get; }

    public string Title { get; }

    /// <summary>The date shown in the row. If it is unknown, when the snapshot was made.</summary>
    public DateTime SavedAt { get; private set; }

    public Navigable Navigable => _panel;

    public void MoveToEnd()
    {
      _panel.transform.SetAsLastSibling();
    }

    public void HideDelete()
    {
      _context.Access.RowDeleteButton(_panel).gameObject.SetActive(false);
    }

    public void SetInteractable(bool isInteractable)
    {
      _context.Access.RowLoadButton(_panel).SetInteractable(isInteractable);
    }

    public void SetHighlighted(bool isHighlighted)
    {
      _context.Access.RowHighlight(_panel).gameObject.SetActive(isHighlighted);
    }

    public void Destroy()
    {
      _panel.gameObject.SetActive(false);
      UnityEngine.Object.Destroy(_panel.gameObject);
    }

    private void Fill(int slot)
    {
      var access = _context.Access;
      var header = ReadHeader(slot);
      SavedAt = header?.LastSaved ?? Snapshot.CreatedUtc.ToLocalTime();
      _panel.ConfigureForExistingSave(header ?? new SavedGameMetadata(slot), ELoadResult.Success);

      var date = access.RowDate(_panel);
      if (header == null)
      {
        date.text = "";
        access.RowPlayed(_panel).text = "";
        access.RowDifficulty(_panel).text = "";
      }
      else
      {
        var format = SingletonMonoBehaviour<GameSettings>.Instance.DateFormat + " HH:mm";
        date.text = header.LastSaved.ToString(format, CultureInfo.InvariantCulture);
      }

      var name = access.RowName(_panel);
      name.richText = false;
      name.text = Title;
      name.color = Snapshot.Problem == null ? Colors.Green : Colors.LightRed;
      Localization.ActualizeFontAndSize(name);

      var thumbnail = LoadThumbnail(slot);
      if (thumbnail != null)
      {
        access.SetRowThumbnail(_panel, thumbnail);
      }
    }

    private SavedGameMetadata ReadHeader(int slot)
    {
      try
      {
        var header = new SavedGameMetadata(slot);
        header.LoadJSON(JSON.Parse(File.ReadAllText(PathOf(slot, "header.dat"))));
        return header;
      }
      catch (Exception e)
      {
        Log.Error($"Could not read the header of {Snapshot.Name}: {e.Message}");
        return null;
      }
    }

    private Sprite LoadThumbnail(int slot)
    {
      try
      {
        var path = PathOf(slot, "thumbnail.png");
        if (!File.Exists(path))
        {
          return null;
        }
        var data = File.ReadAllBytes(path);
        var texture = new Texture2D(2, 2);
        _context.Access.LoadImage(texture, data);
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
      }
      catch (Exception e)
      {
        Log.Error($"Could not read the thumbnail of {Snapshot.Name}: {e.Message}");
        return null;
      }
    }

    private string PathOf(int slot, string file)
    {
      return _context.Store.PathOf(slot, Snapshot.Name, $"slot_{slot}_{file}");
    }
  }
}
