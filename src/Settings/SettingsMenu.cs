using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using MGSC;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace QM_SaveSystem
{
  /// <summary>
  /// Adds <see cref="SavesPage"/> and its button to the game's settings screen. Both are copies of the game's
  /// own parts. The constructor throws if this game version does not have them.
  /// </summary>
  internal sealed class SettingsMenu
  {
    private const string PageName = "QM_SaveSystem_SavesPage";

    private readonly FieldInfo _pages =
      MenuAccess.Field<GameSettingsPage[]>(typeof(GameSettingsScreen), "_settingsPages");
    private readonly FieldInfo _lastButton =
      MenuAccess.Field<CommonButton>(typeof(GameSettingsScreen), "_keybindingButton");
    private readonly MethodInfo _showPage = ScreenMethod("ShowPage", typeof(ESettingsPage));
    private readonly MethodInfo _settingsChanged = ScreenMethod("PageOnOnSettingsChanged");

    private readonly FieldInfo _pageId = MenuAccess.Field<ESettingsPage>(typeof(GameSettingsPage), "_page");
    private readonly FieldInfo _pageBorder = MenuAccess.Field<Image>(typeof(GameSettingsPage), "_pageButtonBorder");
    private readonly FieldInfo _pageList = MenuAccess.Field<ScrollRect>(typeof(GameSettingsPage), "_scrollRect");
    private readonly FieldInfo _slider = MenuAccess.Field<Slider>(typeof(GeneralPage), "_combatLogMaxSizeSlider");
    private readonly FieldInfo _toggle = MenuAccess.Field<Toggle>(typeof(GeneralPage), "_skipArrivalCutsceneToggle");

    private bool _failed;

    /// <summary>The game creates its screens anew for every mode, so this runs whenever one starts.</summary>
    public void Add()
    {
      if (_failed)
      {
        return;
      }
      GameObject page = null;
      GameObject button = null;
      try
      {
        var screen = UI.Get<GameSettingsScreen>();
        var pages = (GameSettingsPage[])_pages.GetValue(screen);
        if (pages.Any(p => p is SavesPage))
        {
          return;
        }
        var general = pages.OfType<GeneralPage>().First();
        page = Object.Instantiate(general.gameObject, general.transform.parent, worldPositionStays: false);
        page.transform.SetSiblingIndex(general.transform.GetSiblingIndex() + 1);
        page.name = PageName;
        page.SetActive(false);

        var lastButton = (CommonButton)_lastButton.GetValue(screen);
        var newButton = Object.Instantiate(lastButton, lastButton.transform.parent, worldPositionStays: false);
        button = newButton.gameObject;
        button.name = PageName + "Button";
        button.transform.SetSiblingIndex(lastButton.transform.GetSiblingIndex() + 1);
        ScreenPrefab.SetLabel(newButton, MenuTexts.Settings);
        var border = button.transform.Find("Border").GetComponent<Image>();
        border.enabled = false;

        var saves = Build(page, border);
        saves.OnSettingsChanged += () => _settingsChanged.Invoke(screen, null);
        newButton.OnClick += (b, clicks) => _showPage.Invoke(screen, new object[] { (ESettingsPage)SavesPage.Id });
        _pages.SetValue(screen, pages.Append(saves).ToArray());
      }
      catch (Exception e)
      {
        _failed = true;
        Log.Error($"The settings page is not available, this game version is not supported: {e}");
        Object.Destroy(page);
        Object.Destroy(button);
      }
    }

    private SavesPage Build(GameObject page, Image border)
    {
      // The references of the copied page point to the copied parts.
      var general = page.GetComponent<GeneralPage>();
      var list = (ScrollRect)_pageList.GetValue(general);
      var sliderRow = ((Slider)_slider.GetValue(general)).transform.parent;
      var toggleRow = ((Toggle)_toggle.GetValue(general)).transform.parent;
      Object.DestroyImmediate(general);

      var content = list.content;
      var gameRows = content.Cast<Transform>().ToList();
      var quickLimit = CopyRow(sliderRow, content, MenuTexts.QuickLimit)
        .GetComponentInChildren<Slider>(includeInactive: true);
      var autoLimit = CopyRow(sliderRow, content, MenuTexts.AutoLimit)
        .GetComponentInChildren<Slider>(includeInactive: true);
      var compress = CopyRow(toggleRow, content, MenuTexts.Compress)
        .GetComponentInChildren<Toggle>(includeInactive: true);
      var events = new Dictionary<AutoSaveEvent, Toggle>();
      foreach (AutoSaveEvent autoSaveEvent in Enum.GetValues(typeof(AutoSaveEvent)))
      {
        var row = CopyRow(toggleRow, content, MenuTexts.SettingOf(autoSaveEvent));
        events.Add(autoSaveEvent, row.GetComponentInChildren<Toggle>(includeInactive: true));
      }
      var ignoreDifficulty = CopyRow(toggleRow, content, MenuTexts.IgnoreDifficulty)
        .GetComponentInChildren<Toggle>(includeInactive: true);
      foreach (var row in gameRows)
      {
        Object.DestroyImmediate(row.gameObject);
      }

      var saves = page.AddComponent<SavesPage>();
      _pageId.SetValue(saves, (ESettingsPage)SavesPage.Id);
      _pageBorder.SetValue(saves, border);
      _pageList.SetValue(saves, list);
      saves.Initialize(quickLimit, autoLimit, compress, events, ignoreDifficulty);
      return saves;
    }

    private static Transform CopyRow(Transform row, Transform parent, string textKey)
    {
      var copy = Object.Instantiate(row, parent, worldPositionStays: false);
      copy.name = textKey;
      copy.Find("Label").GetComponent<LocalizableLabel>().ChangeLabel(textKey);
      return copy;
    }

    private static MethodInfo ScreenMethod(string name, params Type[] parameters)
    {
      return typeof(GameSettingsScreen).GetMethod(
          name, BindingFlags.Instance | BindingFlags.NonPublic, null, parameters, null)
        ?? throw new MissingMethodException(nameof(GameSettingsScreen), name);
    }
  }
}
