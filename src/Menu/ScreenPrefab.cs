using System;
using System.Collections.Generic;
using System.Linq;
using MGSC;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace QM_SaveSystem
{
  /// <summary>
  /// Supplies the prefabs of the mod's screens, which are copies of the game's own with changes.
  /// </summary>
  internal static class ScreenPrefab
  {
    private const string Folder = "UI/Global/";
    private const string SaveButton = "QM_Save";
    private const string TotalSize = "SaveSlot";

    private static readonly Dictionary<string, (Type Type, Action<MenuAccess, GameObject> Change)> Screens =
      new Dictionary<string, (Type, Action<MenuAccess, GameObject>)>
      {
        [nameof(LoadGameScreen)] = (typeof(LoadGameScreen), ChangeToLoadGame),
        [nameof(SaveGameScreen)] = (typeof(SaveGameScreen), ChangeToSaveGame)
      };

    private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
    private static readonly Dictionary<Type, GameObject> Rows = new Dictionary<Type, GameObject>();

    private static Transform _parent;
    private static bool _failed;

    /// <summary>Whether all screens could be built. Those that could not are empty and must not be opened.</summary>
    public static bool AreUsable => !_failed && Prefabs.Count == Screens.Count;

    /// <summary>The row of a screen. Inactive.</summary>
    public static GameObject RowOf(Type screen) => Rows[screen];

    public static CommonButton FindSaveButton(Transform screen) =>
      FindPart(screen, SaveButton).GetComponent<CommonButton>();

    /// <summary>The first column title, which shows the size of all snapshots instead.</summary>
    public static TextMeshProUGUI FindTotalSize(Transform screen) =>
      FindPart(screen, TotalSize).GetComponent<TextMeshProUGUI>();

    public static void SetLabel(CommonButton button, string key)
    {
      button.ChangeLabel(key);
      // The button may not know its label, which would then bring back its own text.
      var label = button.GetComponentInChildren<LocalizableLabel>(includeInactive: true);
      if (label != null)
      {
        label.ChangeLabel(key);
      }
    }

    /// <summary>Returns null for any other path. Must not throw: the game could then not load any mode.</summary>
    public static GameObject Load(string path)
    {
      // The game builds this path with the separator of the operating system.
      path = path?.Replace('\\', '/');
      if (path == null || !path.StartsWith(Folder, StringComparison.Ordinal))
      {
        return null;
      }
      var name = path.Substring(Folder.Length);
      if (!Screens.TryGetValue(name, out var screen))
      {
        return null;
      }
      if (!Prefabs.TryGetValue(name, out var prefab))
      {
        Prefabs[name] = prefab = Create(name, screen.Type, screen.Change);
      }
      return prefab;
    }

    private static GameObject Create(string name, Type type, Action<MenuAccess, GameObject> change)
    {
      if (_parent == null)
      {
        // Objects under an inactive parent do not run any code yet.
        var parent = new GameObject("QM_SaveSystem prefabs");
        parent.SetActive(false);
        Object.DontDestroyOnLoad(parent);
        _parent = parent.transform;
      }

      GameObject prefab;
      try
      {
        prefab = CreateList(new MenuAccess(), type);
        change(new MenuAccess(), prefab);
      }
      catch (Exception e)
      {
        _failed = true;
        Log.Error($"The save and load menus are not available, this game version is not supported: {e}");
        prefab = new GameObject(name, typeof(RectTransform));
        prefab.SetActive(false);
        prefab.transform.SetParent(_parent, worldPositionStays: false);
      }
      prefab.name = name;
      prefab.AddComponent(type);
      return prefab;
    }

    private static GameObject Copy(GameObject source)
    {
      if (source == null)
      {
        throw new InvalidOperationException("A game prefab was not found.");
      }
      var copy = Object.Instantiate(source, _parent, worldPositionStays: false);
      copy.SetActive(false);
      return copy;
    }

    private static Transform FindPart(Transform screen, string name)
    {
      return screen.GetComponentsInChildren<Transform>(includeInactive: true).FirstOrDefault(t => t.name == name)
        ?? throw new InvalidOperationException($"{name} not found.");
    }

    private static GameObject CreateList(MenuAccess access, Type type)
    {
      var screen = Copy(Resources.Load<GameObject>("UI/MainMenu/" + nameof(ManageSavesScreen)));

      // Kept because it holds the references to the parts of the screen, which copying preserves.
      // Disabled, it does not list the campaign slots, but its back button still works.
      var parts = screen.GetComponent<ManageSavesScreen>();
      parts.enabled = false;

      var list = access.ScrollRect(parts);
      EnableScrolling(list);
      access.FollowSelection(list);
      FillHeight(screen.transform, list);

      // The main menu uses the original of the row as well.
      var row = Copy(access.RowPool(parts).prefab);
      ArrangeRow(access, row.GetComponent<SavedSlotPanel>());
      Rows[type] = row;
      return screen;
    }

    private static void ChangeToLoadGame(MenuAccess access, GameObject screen)
    {
      var totalSize = FindPart(screen.transform, TotalSize);
      // It would bring back the original text.
      Object.DestroyImmediate(totalSize.GetComponent<LocalizableLabel>());
    }

    private static void ChangeToSaveGame(MenuAccess access, GameObject screen)
    {
      // The name field and the button take the place of the column titles.
      var titles = (RectTransform)FindPart(screen.transform, "TitlePanel");
      titles.gameObject.SetActive(false);
      AddNameField(access, titles);
      AddSaveButton(access, titles);

      // Without the delete button, the row can use its place.
      var row = Rows[typeof(SaveGameScreen)].GetComponent<SavedSlotPanel>();
      var body = (RectTransform)access.RowLoadButton(row).transform;
      body.anchoredPosition = new Vector2(0, body.anchoredPosition.y);
      body.sizeDelta = new Vector2(((RectTransform)row.transform).sizeDelta.x, body.sizeDelta.y);
      var highlight = access.RowHighlight(row).rectTransform;
      highlight.offsetMin = highlight.offsetMax = Vector2.zero;
    }

    // The game's own text fields are made for other places and look foreign here.
    private static void AddNameField(MenuAccess access, RectTransform titles)
    {
      var row = Rows[typeof(SaveGameScreen)].GetComponent<SavedSlotPanel>();

      var field = NewPart("QM_Name", titles.parent);
      field.anchorMin = field.anchorMax = new Vector2(0, 1);
      field.pivot = new Vector2(0, 0.5f);
      field.anchoredPosition = new Vector2(12, titles.anchoredPosition.y);
      field.sizeDelta = new Vector2(230, 16);
      var background = field.gameObject.AddComponent<Image>();
      background.color = Color.black;

      var border = access.RowNewButton(row).transform.Find("Border");
      if (border != null)
      {
        var copy = Object.Instantiate(border.gameObject, field, worldPositionStays: false);
        copy.GetComponent<Image>().raycastTarget = false;
      }

      var viewport = NewPart("Viewport", field);
      Stretch(viewport, 6);
      viewport.gameObject.AddComponent<RectMask2D>();

      var text = Object.Instantiate(access.RowName(row), viewport, worldPositionStays: false);
      text.name = "Text";
      text.text = "";
      text.richText = false;
      text.raycastTarget = false;
      text.overflowMode = TextOverflowModes.Overflow;
      text.alignment = TextAlignmentOptions.MidlineLeft;
      text.color = Colors.Yellow;
      Stretch(text.rectTransform, 0);

      // The colors of a selected item in the game's menus.
      var input = field.gameObject.AddComponent<TMP_InputField>();
      input.targetGraphic = background;
      input.transition = Selectable.Transition.None;
      input.textViewport = viewport;
      input.textComponent = text;
      input.pointSize = text.fontSize;
      input.richText = false;
      input.lineType = TMP_InputField.LineType.SingleLine;
      input.characterLimit = SaveNames.MaxLength;
      input.onFocusSelectAll = false;
      input.selectionColor = new Color32(0x3B, 0x7A, 0x66, 0xFF);
      input.customCaretColor = true;
      input.caretColor = Colors.Yellow;

      access.SetUp(field.gameObject.AddComponent<InputFieldWrapper>(), input, Colors.Yellow);
    }

    private static RectTransform NewPart(string name, Transform parent)
    {
      var part = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
      part.SetParent(parent, worldPositionStays: false);
      return part;
    }

    private static void Stretch(RectTransform rect, float sideMargin)
    {
      rect.anchorMin = Vector2.zero;
      rect.anchorMax = Vector2.one;
      rect.offsetMin = new Vector2(sideMargin, 0);
      rect.offsetMax = new Vector2(-sideMargin, 0);
    }

    private static void AddSaveButton(MenuAccess access, RectTransform titles)
    {
      var source = access.RowNewButton(Rows[typeof(SaveGameScreen)].GetComponent<SavedSlotPanel>());
      var button = Object.Instantiate(source, titles.parent, worldPositionStays: false);
      button.name = SaveButton;
      button.SetNavigationEnabled(true);
      button.gameObject.SetActive(true);

      var rect = (RectTransform)button.transform;
      rect.anchorMin = rect.anchorMax = new Vector2(1, 1);
      rect.pivot = new Vector2(1, 0.5f);
      rect.anchoredPosition = new Vector2(-12, titles.anchoredPosition.y);
      rect.sizeDelta = new Vector2(98, 16);
    }

    // The game never has more than three rows here. Its list does not grow with its content, and the
    // scrollbar is switched off.
    private static void EnableScrolling(ScrollRect list)
    {
      list.content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
      list.enabled = true;
      list.vertical = true;
      list.horizontal = false;
      list.movementType = ScrollRect.MovementType.Clamped;
      list.scrollSensitivity = Data.Global.MouseScrollSensitivity;

      var bar = list.GetComponentInChildren<Scrollbar>(includeInactive: true);
      if (bar != null)
      {
        bar.gameObject.SetActive(true);
        list.verticalScrollbar = bar;
        list.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
      }
    }

    // The game's window has room for three rows. How much more fits depends on the aspect ratio and on the
    // UI scale the player has chosen, so only the margins are fixed.
    private static void FillHeight(Transform screen, ScrollRect list)
    {
      const float topMargin = 20;
      const float bottomMargin = 40; // The back button is there.

      var window = (RectTransform)FindPart(screen, "Window");
      FollowHeight((RectTransform)FindPart(window, "Background"));
      if (list.verticalScrollbar != null)
      {
        FollowHeight((RectTransform)list.verticalScrollbar.transform);
      }

      window.anchorMin = new Vector2(window.anchorMin.x, 0);
      window.anchorMax = new Vector2(window.anchorMax.x, 1);
      window.offsetMin = new Vector2(window.offsetMin.x, bottomMargin);
      window.offsetMax = new Vector2(window.offsetMax.x, -topMargin);
    }

    /// <summary>Keeps the distances to the top and bottom of the parent when its height changes.</summary>
    private static void FollowHeight(RectTransform rect)
    {
      var height = ((RectTransform)rect.parent).rect.height;
      var bottom = rect.anchorMin.y * height + rect.offsetMin.y;
      var top = rect.anchorMax.y * height + rect.offsetMax.y - height;
      rect.anchorMin = new Vector2(rect.anchorMin.x, 0);
      rect.anchorMax = new Vector2(rect.anchorMax.x, 1);
      rect.offsetMin = new Vector2(rect.offsetMin.x, bottom);
      rect.offsetMax = new Vector2(rect.offsetMax.x, top);
    }

    // The name takes the upper line and the other texts share the lower one, so that long names fit.
    private static void ArrangeRow(MenuAccess access, SavedSlotPanel row)
    {
      Place(access.RowName(row), 93, 3, 210);
      Place(access.RowDate(row), 93, -10, 78);
      Place(access.RowPlayed(row), 170, -6, 50);
      Place(access.RowDifficulty(row), 215, -6, 90);
      AllowDisabling(access.RowLoadButton(row));
      AllowDisabling(access.RowNewButton(row));
    }

    // The game never disables these buttons, so they may lack the look for it.
    private static void AllowDisabling(CommonButton button)
    {
      if (button.disabledBgSprite == null)
      {
        button.disabledBgSprite = button.normalBgSprite;
      }
      if (button.disabledCaptionColor == Color.white)
      {
        button.disabledCaptionColor = Color.gray;
      }
    }

    private static void Place(TextMeshProUGUI text, float x, float y, float width)
    {
      text.rectTransform.anchoredPosition = new Vector2(x, y);
      text.rectTransform.sizeDelta = new Vector2(width, text.rectTransform.sizeDelta.y);
      text.textWrappingMode = TextWrappingModes.NoWrap;
      text.overflowMode = TextOverflowModes.Ellipsis;
    }
  }
}
