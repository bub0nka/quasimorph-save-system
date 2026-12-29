using MGSC;
using UnityEngine;
using UnityEngine.EventSystems;

namespace QM_SaveSystem
{
  /// <summary>
  /// Shows a pause menu item as unavailable, and says why, while the campaign's difficulty does not allow saves.
  /// The colour is that of unavailable commands in the game's context menus.
  /// </summary>
  public sealed class PauseMenuItem : MonoBehaviour, ITooltipHandler
  {
    private MenuContext _context;
    private CommonButton _button;
    private string _textKey;
    private Color _disabledColor;
    private bool _hasColoredLetter;
    private bool _isTooltipShown;

    private bool IsBlocked => _context != null && !DifficultyRule.AreSavesAllowed(_context.State);

    internal void Initialize(MenuContext context, CommonButton button, string textKey)
    {
      _context = context;
      _button = button;
      _textKey = textKey;
      _disabledColor = button.disabledCaptionColor;
      _hasColoredLetter = context.Access.HasColoredFirstLetter(button.CaptionLabel);
      Refresh();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
      if (!_isTooltipShown && IsBlocked)
      {
        _isTooltipShown = true;
        SingletonMonoBehaviour<TooltipFactory>.Instance.ShowSimpleTextTooltip(
          Localization.Get(MenuTexts.BlockedByDifficulty));
      }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
      if (_isTooltipShown)
      {
        _isTooltipShown = false;
        if (SingletonMonoBehaviour<TooltipFactory>.Instance != null)
        {
          SingletonMonoBehaviour<TooltipFactory>.Instance.HideSimpleTextTooltip();
        }
      }
    }

    // Runs whenever the pause menu is shown, also after the settings, where the rule can be overridden.
    private void OnEnable()
    {
      if (_context != null)
      {
        Refresh();
      }
    }

    private void OnDisable()
    {
      OnPointerExit(null);
    }

    private void Refresh()
    {
      var isBlocked = IsBlocked;
      _button.disabledCaptionColor = isBlocked ? Colors.Red : _disabledColor;
      _button.SetInteractable(!isBlocked);
      _button.CaptionLabel.ColoredFirstLetter = _hasColoredLetter && !isBlocked;
      _button.ChangeLabel(_textKey);
    }
  }
}
