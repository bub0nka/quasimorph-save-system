using System;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>The player's settings. They are stored where the game keeps its own.</summary>
  internal static class SaveSettings
  {
    public const int MinLimit = 1;
    public const int MaxLimit = 20;
    public const int DefaultLimit = 5;
    public const bool DefaultCompress = true;

    private const string Prefix = "QM_SaveSystem.";
    private const string QuickLimitKey = Prefix + "QuickLimit";
    private const string AutoLimitKey = Prefix + "AutoLimit";
    private const string CompressKey = Prefix + "Compress";
    private const string IgnoreDifficultyKey = Prefix + "IgnoreDifficulty";
    private const string SavedPresetKey = Prefix + "SavedPresetAllowsSaves";

    /// <summary>How many quicksaves to keep.</summary>
    public static int QuickLimit
    {
      get => GetLimit(QuickLimitKey);
      set => PlayerPrefs.SetInt(QuickLimitKey, value);
    }

    /// <summary>How many autosaves to keep.</summary>
    public static int AutoLimit
    {
      get => GetLimit(AutoLimitKey);
      set => PlayerPrefs.SetInt(AutoLimitKey, value);
    }

    /// <summary>Whether to compress new saves. Existing ones are loaded either way.</summary>
    public static bool Compress
    {
      get => PlayerPrefs.GetInt(CompressKey, DefaultCompress ? 1 : 0) != 0;
      set => PlayerPrefs.SetInt(CompressKey, value ? 1 : 0);
    }

    /// <summary>Whether to allow saves in campaigns whose difficulty forbids them. Off by default.</summary>
    public static bool IgnoreDifficulty
    {
      get => PlayerPrefs.GetInt(IgnoreDifficultyKey, 0) != 0;
      set => PlayerPrefs.SetInt(IgnoreDifficultyKey, value ? 1 : 0);
    }

    /// <summary>
    /// The save system rule of the difficulty preset that the player saved. The game's file for the preset has
    /// no place for it. Not on the settings page.
    /// </summary>
    public static bool SavedPresetAllowsSaves
    {
      get => PlayerPrefs.GetInt(SavedPresetKey, 1) != 0;
      set => PlayerPrefs.SetInt(SavedPresetKey, value ? 1 : 0);
    }

    public static bool IsEnabledByDefault(AutoSaveEvent autoSaveEvent) => autoSaveEvent == AutoSaveEvent.Mission;

    public static bool IsEnabled(AutoSaveEvent autoSaveEvent)
    {
      return PlayerPrefs.GetInt(KeyOf(autoSaveEvent), IsEnabledByDefault(autoSaveEvent) ? 1 : 0) != 0;
    }

    public static void SetEnabled(AutoSaveEvent autoSaveEvent, bool isEnabled)
    {
      PlayerPrefs.SetInt(KeyOf(autoSaveEvent), isEnabled ? 1 : 0);
    }

    private static int GetLimit(string key)
    {
      return Math.Max(MinLimit, Math.Min(MaxLimit, PlayerPrefs.GetInt(key, DefaultLimit)));
    }

    private static string KeyOf(AutoSaveEvent autoSaveEvent) => $"{Prefix}AutosaveBefore{autoSaveEvent}";
  }
}
