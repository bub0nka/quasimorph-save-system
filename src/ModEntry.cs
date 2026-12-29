using System;
using MGSC;

namespace QM_SaveSystem
{
  // At most one method per hook type: the game's mod loader registers further ones twice.
  public static class ModEntry
  {
    private static readonly QuickSaveFeature QuickSave =
      new QuickSaveFeature(
        () => SaveSettings.QuickLimit, () => SaveSettings.Compress, DifficultyRule.AreSavesAllowed);

    // Null if this game version does not support the menu.
    private static PauseMenuItems _menuItems;
    private static SettingsMenu _settingsMenu;

    [Hook(ModHookType.AfterConfigsLoaded)]
    public static void AfterConfigsLoaded(IModContext context)
    {
      QuickSaveFeature.AfterConfigsLoaded();
      try
      {
        DifficultyRule.Enable(context.State);
      }
      catch (Exception e)
      {
        Log.Error($"Saves are allowed on every difficulty, this game version is not supported: {e}");
      }
    }

    [Hook(ModHookType.AfterBootstrap)]
    public static void AfterBootstrap(IModContext context)
    {
      QuickSave.AfterBootstrap(context.State);
      try
      {
        MenuTexts.Register();
        _menuItems = new PauseMenuItems(new MenuContext(context.State, QuickSave.Store, QuickSave.Actions));
      }
      catch (Exception e)
      {
        Log.Error($"The save and load menus are disabled, this game version is not supported: {e}");
      }
      try
      {
        _settingsMenu = new SettingsMenu();
      }
      catch (Exception e)
      {
        Log.Error($"The settings page is disabled, this game version is not supported: {e}");
      }
      try
      {
        AutoSaves.Enable(context.State, QuickSave.Actions);
      }
      catch (Exception e)
      {
        Log.Error($"Autosaves are disabled, this game version is not supported: {e}");
      }
    }

    [Hook(ModHookType.MainMenuStarted)]
    public static void MainMenuStarted(IModContext context)
    {
      _settingsMenu?.Add();
    }

    [Hook(ModHookType.ResourcesLoad)]
    public static object ResourcesLoad(string path)
    {
      return ScreenPrefab.Load(path);
    }

    [Hook(ModHookType.DungeonStarted)]
    public static void DungeonStarted(IModContext context)
    {
      DifficultyRule.RecordCampaign(context.State);
      _settingsMenu?.Add();
      _menuItems?.Add();
    }

    [Hook(ModHookType.SpaceStarted)]
    public static void SpaceStarted(IModContext context)
    {
      DifficultyRule.RecordCampaign(context.State);
      _settingsMenu?.Add();
      _menuItems?.Add();
    }

    [Hook(ModHookType.DungeonUpdateAfterGameLoop)]
    public static void DungeonUpdate(IModContext context)
    {
      QuickSave.Update(context.State);
    }

    [Hook(ModHookType.SpaceUpdateAfterGameLoop)]
    public static void SpaceUpdate(IModContext context)
    {
      QuickSave.Update(context.State);
    }
  }
}
