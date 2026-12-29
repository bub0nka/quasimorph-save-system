
namespace QM_SaveSystem
{
  /// <summary>Text keys of the menus. The game's labels and dialogs look their text up by key.</summary>
  internal static class MenuTexts
  {
    public const string SaveGame = Prefix + "savegame";
    public const string LoadGame = Prefix + "loadgame";
    public const string Save = Prefix + "save";
    public const string Overwrite = Prefix + "overwrite";
    public const string ConfirmOverwrite = Prefix + "confirm.overwrite";
    public const string ConfirmLoad = Prefix + "confirm.load";
    public const string ConfirmDelete = Prefix + "confirm.delete";

    public const string Settings = Prefix + "settings";
    public const string QuickLimit = Prefix + "settings.quicklimit";
    public const string AutoLimit = Prefix + "settings.autolimit";
    public const string Compress = Prefix + "settings.compress";

    public const string IgnoreDifficulty = Prefix + "settings.ignoredifficulty";

    public const string BlockedByDifficulty = Prefix + "blocked";

    private const string Prefix = "QM_SaveSystem.menu.";

    public static string SettingOf(AutoSaveEvent autoSaveEvent) => $"{Prefix}settings.{autoSaveEvent}";

    public static void Register()
    {
      GameTexts.Add(SaveGame, Texts.SaveGame);
      GameTexts.Add(LoadGame, Texts.LoadGame);
      GameTexts.Add(Save, Texts.Save);
      GameTexts.Add(Overwrite, Texts.Overwrite);
      GameTexts.Add(ConfirmOverwrite, Texts.ConfirmOverwrite);
      GameTexts.Add(ConfirmLoad, Texts.ConfirmLoad);
      GameTexts.Add(ConfirmDelete, Texts.ConfirmDelete);
      GameTexts.Add(Settings, Texts.Settings);
      GameTexts.Add(QuickLimit, Texts.QuickLimit);
      GameTexts.Add(AutoLimit, Texts.AutoLimit);
      GameTexts.Add(Compress, Texts.Compress);
      GameTexts.Add(SettingOf(AutoSaveEvent.Mission), Texts.BeforeMission);
      GameTexts.Add(SettingOf(AutoSaveEvent.StationVisit), Texts.BeforeStationVisit);
      GameTexts.Add(SettingOf(AutoSaveEvent.Travel), Texts.BeforeTravel);
      GameTexts.Add(SettingOf(AutoSaveEvent.BramfaturaJump), Texts.BeforeBramfaturaJump);
      GameTexts.Add(IgnoreDifficulty, Texts.IgnoreDifficulty);
      GameTexts.Add(BlockedByDifficulty, Texts.BlockedByDifficulty);
      // The game builds this key from the number of the page.
      GameTexts.Add($"ui.settings.{SavesPage.Id}.confirmReset", Texts.ConfirmReset);
    }
  }
}
