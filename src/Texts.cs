namespace QM_SaveSystem
{
  /// <summary>
  /// All texts that players see, except those from the game. Must stay free of game and Unity types: the unit
  /// tests compile this file without the game.
  /// </summary>
  public static class Texts
  {
    // Menus and dialogs
    public static readonly LocalizedText SaveGame = new LocalizedText("Save game", "Сохранить игру");
    public static readonly LocalizedText LoadGame = new LocalizedText("Load game", "Загрузить игру");
    public static readonly LocalizedText Save = new LocalizedText("Save", "Сохранить");
    public static readonly LocalizedText Overwrite = new LocalizedText("Overwrite", "Перезаписать");

    public static readonly LocalizedText ConfirmOverwrite = new LocalizedText(
      "Overwrite \"{0}\" with the current game?",
      "Перезаписать \"{0}\" текущей игрой?");

    public static readonly LocalizedText ConfirmLoad = new LocalizedText(
      "Load \"{0}\"? Unsaved progress will be lost.",
      "Загрузить \"{0}\"? Несохраненный прогресс будет потерян.");

    public static readonly LocalizedText ConfirmDelete = new LocalizedText(
      "Delete \"{0}\"? This cannot be undone.",
      "Удалить \"{0}\"? Это действие нельзя отменить.");

    public static readonly LocalizedText AlsoDeletesOne = new LocalizedText(
      "This also deletes {0} stored save.",
      "Также будет удалено сохранений: {0}.");

    public static readonly LocalizedText AlsoDeletesMany = new LocalizedText(
      "This also deletes {0} stored saves.",
      "Также будет удалено сохранений: {0}.");

    public static readonly LocalizedText TotalSize = new LocalizedText("Total: {0:0} MB", "Всего: {0:0} МБ");

    // Names of saves
    public static readonly LocalizedText Quicksave = new LocalizedText("Quicksave", "Быстрое сохранение");
    public static readonly LocalizedText Autosave = new LocalizedText("Autosave", "Автосохранение");
    public static readonly LocalizedText Ship = new LocalizedText("Ship", "Корабль");
    public static readonly LocalizedText Mission = new LocalizedText("Mission", "Миссия");
    public static readonly LocalizedText DefaultName = new LocalizedText("Save", "Сохранение");
    public static readonly LocalizedText Unnamed = new LocalizedText("Unnamed", "Без названия");

    // Settings, keys and difficulty
    public static readonly LocalizedText Settings = new LocalizedText("Saves", "Сохранения");

    public static readonly LocalizedText QuickLimit = new LocalizedText(
      "Quicksaves to keep", "Хранить быстрых сохранений");

    public static readonly LocalizedText AutoLimit = new LocalizedText(
      "Autosaves to keep", "Хранить автосохранений");

    public static readonly LocalizedText Compress = new LocalizedText("Compress saves", "Сжимать сохранения");

    public static readonly LocalizedText BeforeMission = new LocalizedText(
      "Autosave before missions", "Сохранять перед миссиями");

    public static readonly LocalizedText BeforeStationVisit = new LocalizedText(
      "Autosave before station visits", "Сохранять перед посещением станций");

    public static readonly LocalizedText BeforeTravel = new LocalizedText(
      "Autosave before space travel", "Сохранять перед перелетами");

    public static readonly LocalizedText BeforeBramfaturaJump = new LocalizedText(
      "Autosave before Bramfatura jumps", "Сохранять перед прыжками в брамфатуру");

    public static readonly LocalizedText IgnoreDifficulty = new LocalizedText(
      "[Cheat] Enable saves on any difficulty", "[Чит] Сохранения на любой сложности");

    public static readonly LocalizedText ConfirmReset = new LocalizedText(
      "Reset the settings for saves to default?", "Вернуть настройки сохранений по умолчанию?");

    public static readonly LocalizedText Quickload = new LocalizedText("Quickload", "Быстрая загрузка");
    public static readonly LocalizedText SaveSystem = new LocalizedText("Save system", "Система сохранений");

    // Notifications
    public static readonly LocalizedText BlockedByDifficulty = new LocalizedText(
      "The campaign's difficulty does not allow saves",
      "Сложность кампании не позволяет сохраняться");

    public static readonly LocalizedText Quicksaved = new LocalizedText(
      "Quicksaved", "Быстрое сохранение выполнено");

    public static readonly LocalizedText CannotQuicksaveNow = new LocalizedText(
      "Cannot quicksave right now",
      "Сейчас нельзя выполнить быстрое сохранение");

    public static readonly LocalizedText QuicksaveFailed = new LocalizedText(
      "Quicksave failed. The previous quicksave was kept",
      "Не удалось выполнить быстрое сохранение. Предыдущее не изменено");

    public static readonly LocalizedText CannotQuickloadNow = new LocalizedText(
      "Cannot quickload right now",
      "Сейчас нельзя выполнить быструю загрузку");

    public static readonly LocalizedText QuickloadUnsupported = new LocalizedText(
      "Quickload does not support this game version",
      "Быстрая загрузка не поддерживает эту версию игры");

    public static readonly LocalizedText NoQuicksave = new LocalizedText(
      "No quicksave to load", "Нет быстрого сохранения");

    public static readonly LocalizedText QuicksaveUnusable = new LocalizedText(
      "The quicksave cannot be loaded. See Player.log",
      "Не удалось загрузить быстрое сохранение. См. Player.log");

    public static readonly LocalizedText AutosaveFailed = new LocalizedText(
      "Autosave failed. See Player.log",
      "Не удалось выполнить автосохранение. См. Player.log");

    public static readonly LocalizedText Saved = new LocalizedText("Saved: {0}", "Сохранено: {0}");

    public static readonly LocalizedText CannotSaveNow = new LocalizedText(
      "Cannot save right now", "Сейчас нельзя сохранить игру");

    public static readonly LocalizedText SaveFailed = new LocalizedText(
      "Saving failed. See Player.log",
      "Не удалось сохранить игру. См. Player.log");

    public static readonly LocalizedText OverwriteFailed = new LocalizedText(
      "Saving failed. The previous save was kept",
      "Не удалось сохранить игру. Предыдущее сохранение не изменено");

    public static readonly LocalizedText CannotLoadNow = new LocalizedText(
      "Cannot load right now", "Сейчас нельзя загрузить игру");

    public static readonly LocalizedText SaveUnusable = new LocalizedText(
      "The save cannot be loaded. See Player.log",
      "Не удалось загрузить сохранение. См. Player.log");

    public static readonly LocalizedText DeleteFailed = new LocalizedText(
      "The save could not be deleted. See Player.log",
      "Не удалось удалить сохранение. См. Player.log");

    public static readonly LocalizedText ListFailed = new LocalizedText(
      "The saves cannot be listed. See Player.log",
      "Не удалось показать список сохранений. См. Player.log");
  }

  /// <summary>One text in every language that the mod is translated to.</summary>
  public sealed class LocalizedText
  {
    public LocalizedText(string english, string russian)
    {
      English = english;
      Russian = russian;
    }

    /// <summary>Also used for all languages without a translation.</summary>
    public string English { get; }

    public string Russian { get; }
  }
}
