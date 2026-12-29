using MGSC;

namespace QM_SaveSystem
{
  /// <summary>The pause menu items that open the save and load screens.</summary>
  internal sealed class PauseMenuItems
  {
    private const string ItemPrefix = "QM_SaveSystem_";

    private readonly MenuContext _context;

    public PauseMenuItems(MenuContext context)
    {
      _context = context;
    }

    /// <summary>The game creates its screens anew for every mode, so this runs whenever one starts.</summary>
    public void Add()
    {
      if (!ScreenPrefab.AreUsable)
      {
        return;
      }
      var settings = _context.Access.SettingsButton(UI.Get<EscScreen>());
      if (settings.transform.parent.Find(ItemPrefix + nameof(LoadGameScreen)) != null)
      {
        return;
      }
      // Both are placed directly below the settings, so the last one added comes first.
      AddBelow<LoadGameScreen>(settings, MenuTexts.LoadGame);
      AddBelow<SaveGameScreen>(settings, MenuTexts.SaveGame);
    }

    private void AddBelow<T>(CommonButton settings, string textKey) where T : SnapshotListScreen
    {
      var parent = settings.transform.parent;
      var item = UnityEngine.Object.Instantiate(settings, parent, worldPositionStays: false);
      item.name = ItemPrefix + typeof(T).Name;
      item.transform.SetSiblingIndex(settings.transform.GetSiblingIndex() + 1);
      // Not SetRawCaption: the label would bring back the text of the copied button once it is shown.
      item.ChangeLabel(textKey);
      item.gameObject.AddComponent<PauseMenuItem>().Initialize(_context, item, textKey);
      item.OnClick += (button, clicks) => SnapshotListScreen.Open<T>(_context);
    }
  }
}
