using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>Gives the mod's texts to the game, in the language that the player chose.</summary>
  internal static class GameTexts
  {
    /// <summary>Returns the text in the game's current language, with the arguments filled in.</summary>
    public static string Get(LocalizedText text, params object[] args)
    {
      var format = In(Singleton<Localization>.Instance.CurrentLang, text);
      return string.Format(CultureInfo.CurrentCulture, format, args);
    }

    public static void Notify(LocalizedText text, params object[] args)
    {
      UI.Staff.NotificationPanel.AddNotification(Get(text, args), preventRepeats: true);
    }

    /// <summary>Adds a text to the game's own, for labels that look their text up by key.</summary>
    public static void Add(string key, LocalizedText text)
    {
      var field = typeof(Localization).GetField("db", BindingFlags.Instance | BindingFlags.NonPublic);
      if (!(field?.GetValue(Singleton<Localization>.Instance)
        is Dictionary<Localization.Lang, Dictionary<string, string>> texts))
      {
        throw new MissingFieldException(nameof(Localization), "db");
      }
      foreach (var language in texts)
      {
        language.Value[key] = In(language.Key, text);
      }
    }

    private static string In(Localization.Lang language, LocalizedText text)
    {
      return language == Localization.Lang.Russian ? text.Russian : text.English;
    }
  }
}
