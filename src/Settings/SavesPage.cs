using System;
using System.Collections.Generic;
using MGSC;
using UnityEngine;
using UnityEngine.UI;

namespace QM_SaveSystem
{
  /// <summary>
  /// The page for <see cref="SaveSettings"/> in the game's settings screen, built by <see cref="SettingsMenu"/>.
  /// </summary>
  public sealed class SavesPage : GameSettingsPage
  {
    /// <summary>Not used by any page of the game.</summary>
    public const int Id = 1000;

    private readonly Dictionary<AutoSaveEvent, Toggle> _events = new Dictionary<AutoSaveEvent, Toggle>();

    private Slider _quickLimit;
    private Slider _autoLimit;
    private Toggle _compress;
    private Toggle _ignoreDifficulty;

    internal void Initialize(
      Slider quickLimit, Slider autoLimit, Toggle compress, IReadOnlyDictionary<AutoSaveEvent, Toggle> events,
      Toggle ignoreDifficulty)
    {
      _quickLimit = quickLimit;
      _autoLimit = autoLimit;
      _compress = compress;
      _ignoreDifficulty = ignoreDifficulty;
      InitializeLimit(quickLimit, value => SaveSettings.QuickLimit = value);
      InitializeLimit(autoLimit, value => SaveSettings.AutoLimit = value);
      compress.onValueChanged.AddListener(isOn =>
      {
        SaveSettings.Compress = isOn;
        RaiseSettingsChanged();
      });
      ignoreDifficulty.onValueChanged.AddListener(isOn =>
      {
        SaveSettings.IgnoreDifficulty = isOn;
        RaiseSettingsChanged();
      });
      foreach (var item in events)
      {
        _events.Add(item.Key, item.Value);
        item.Value.onValueChanged.AddListener(isOn =>
        {
          SaveSettings.SetEnabled(item.Key, isOn);
          RaiseSettingsChanged();
        });
      }
    }

    public override void Show()
    {
      if (gameObject.activeSelf)
      {
        return;
      }
      // Before the page is shown, because the sliders write their value next to them when they appear.
      _quickLimit.SetValueWithoutNotify(SaveSettings.QuickLimit);
      _autoLimit.SetValueWithoutNotify(SaveSettings.AutoLimit);
      _compress.SetIsOnWithoutNotify(SaveSettings.Compress);
      _ignoreDifficulty.SetIsOnWithoutNotify(SaveSettings.IgnoreDifficulty);
      foreach (var item in _events)
      {
        item.Value.SetIsOnWithoutNotify(SaveSettings.IsEnabled(item.Key));
      }
      base.Show();
      RefreshNavigationTransitions();
    }

    public override void ResetToDefault()
    {
      _quickLimit.value = SaveSettings.DefaultLimit;
      _autoLimit.value = SaveSettings.DefaultLimit;
      _compress.isOn = SaveSettings.DefaultCompress;
      _ignoreDifficulty.isOn = false;
      foreach (var item in _events)
      {
        item.Value.isOn = SaveSettings.IsEnabledByDefault(item.Key);
      }
    }

    private void InitializeLimit(Slider slider, Action<int> store)
    {
      slider.wholeNumbers = true;
      // In this order the minimum is never above the maximum.
      slider.minValue = SaveSettings.MinLimit;
      slider.maxValue = SaveSettings.MaxLimit;
      slider.GetComponent<SliderWrapper>().SetSliderStep(1);
      slider.onValueChanged.AddListener(value =>
      {
        store(Mathf.RoundToInt(value));
        RaiseSettingsChanged();
      });
    }
  }
}
