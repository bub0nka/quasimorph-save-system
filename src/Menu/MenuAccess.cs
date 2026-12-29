using System;
using System.Reflection;
using MGSC;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace QM_SaveSystem
{
  /// <summary>Private game members needed for the menu. The constructor throws if any is missing.</summary>
  internal sealed class MenuAccess
  {
    private readonly FieldInfo _settingsButton = Field<CommonButton>(typeof(EscScreen), "_settingsBtn");

    private readonly FieldInfo _rowPool = Field<Pool>(typeof(ManageSavesScreen), "_savedSlotPanelPool");
    private readonly FieldInfo _rowParent = Field<GameObject>(typeof(ManageSavesScreen), "_savedSlotPanelParent");
    private readonly FieldInfo _scrollRect = Field<ScrollRect>(typeof(ManageSavesScreen), "_savedSlotsScrollRect");

    private readonly FieldInfo _rowName = Field<TextMeshProUGUI>(typeof(SavedSlotPanel), "_slotId");
    private readonly FieldInfo _rowDate = Field<TextMeshProUGUI>(typeof(SavedSlotPanel), "_date");
    private readonly FieldInfo _rowPlayed = Field<TextMeshProUGUI>(typeof(SavedSlotPanel), "_playedTime");
    private readonly FieldInfo _rowDifficulty = Field<TextMeshProUGUI>(typeof(SavedSlotPanel), "_difficulty");
    private readonly FieldInfo _rowLoad = Field<CommonButton>(typeof(SavedSlotPanel), "_loadSlotButton");
    private readonly FieldInfo _rowDelete = Field<CommonButton>(typeof(SavedSlotPanel), "_deleteButton");
    private readonly FieldInfo _rowHighlight = Field<Image>(typeof(SavedSlotPanel), "_yellowBorder");
    private readonly FieldInfo _rowNew = Field<CommonButton>(typeof(SavedSlotPanel), "_newSlotButton");
    private readonly FieldInfo _rowImage = Field<Image>(typeof(SavedSlotPanel), "_screenshot");
    private readonly FieldInfo _rowSprite = Field<Sprite>(typeof(SavedSlotPanel), "_loadedSprite");

    private readonly FieldInfo _coloredFirstLetter = Field<bool>(typeof(LocalizableLabel), "_coloredFirstLetter");

    private readonly FieldInfo _inputField = Field<TMP_InputField>(typeof(InputFieldWrapper), "_inputFieldTMP");
    private readonly FieldInfo _inputColor = Field<Color>(typeof(InputFieldWrapper), "_defaultColor");
    private readonly FieldInfo _convertLines = Field<bool>(typeof(InputFieldWrapper), "_convertLines");

    private readonly FieldInfo _followedList = Field<ScrollRect>(typeof(VerticalScrollRectWrapper), "_scrollRect");

    // Public, but its assembly needs a newer .NET Standard than the mod is built against.
    private readonly MethodInfo _loadImage =
      Type.GetType("UnityEngine.ImageConversion, UnityEngine.ImageConversionModule", throwOnError: true)
        .GetMethod("LoadImage", new[] { typeof(Texture2D), typeof(byte[]) })
      ?? throw new MissingMethodException("ImageConversion", "LoadImage");

    public CommonButton SettingsButton(EscScreen screen) => (CommonButton)_settingsButton.GetValue(screen);

    public Pool RowPool(ManageSavesScreen screen) => (Pool)_rowPool.GetValue(screen);

    public GameObject RowParent(ManageSavesScreen screen) => (GameObject)_rowParent.GetValue(screen);

    public ScrollRect ScrollRect(ManageSavesScreen screen) => (ScrollRect)_scrollRect.GetValue(screen);

    public TextMeshProUGUI RowName(SavedSlotPanel row) => (TextMeshProUGUI)_rowName.GetValue(row);

    public TextMeshProUGUI RowDate(SavedSlotPanel row) => (TextMeshProUGUI)_rowDate.GetValue(row);

    public TextMeshProUGUI RowPlayed(SavedSlotPanel row) => (TextMeshProUGUI)_rowPlayed.GetValue(row);

    public TextMeshProUGUI RowDifficulty(SavedSlotPanel row) => (TextMeshProUGUI)_rowDifficulty.GetValue(row);

    public CommonButton RowLoadButton(SavedSlotPanel row) => (CommonButton)_rowLoad.GetValue(row);

    public CommonButton RowDeleteButton(SavedSlotPanel row) => (CommonButton)_rowDelete.GetValue(row);

    public Image RowHighlight(SavedSlotPanel row) => (Image)_rowHighlight.GetValue(row);

    public CommonButton RowNewButton(SavedSlotPanel row) => (CommonButton)_rowNew.GetValue(row);

    public bool HasColoredFirstLetter(LocalizableLabel label) => (bool)_coloredFirstLetter.GetValue(label);

    public TMP_InputField InputField(InputFieldWrapper wrapper) => (TMP_InputField)_inputField.GetValue(wrapper);

    /// <summary>Connects a new wrapper, which gives a text field the game's font and controller support.</summary>
    public void SetUp(InputFieldWrapper wrapper, TMP_InputField input, Color color)
    {
      _inputField.SetValue(wrapper, input);
      _inputColor.SetValue(wrapper, color);
      // By default it removes the first line when Enter is pressed.
      _convertLines.SetValue(wrapper, false);
    }

    /// <summary>Makes the list scroll to the row selected with a controller or the keyboard.</summary>
    public void FollowSelection(ScrollRect list)
    {
      _followedList.SetValue(list.gameObject.AddComponent<VerticalScrollRectWrapper>(), list);
    }

    /// <summary>Shows the sprite in the row, which destroys it when it is hidden.</summary>
    public void SetRowThumbnail(SavedSlotPanel row, Sprite sprite)
    {
      _rowSprite.SetValue(row, sprite);
      ((Image)_rowImage.GetValue(row)).sprite = sprite;
    }

    /// <summary>Replaces the texture with the image, which also sets its size.</summary>
    public void LoadImage(Texture2D texture, byte[] data)
    {
      _loadImage.Invoke(null, new object[] { texture, data });
    }

    internal static FieldInfo Field<T>(Type type, string name)
    {
      var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
      if (field == null || field.FieldType != typeof(T))
      {
        throw new MissingFieldException(type.Name, name);
      }
      return field;
    }
  }
}
