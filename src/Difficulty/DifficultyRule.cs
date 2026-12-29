using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MGSC;
using UnityEngine;

namespace QM_SaveSystem
{
  /// <summary>
  /// The save system rule in the campaign's difficulty. The game shows any rule in its config, but reads the
  /// values from properties of <see cref="DifficultyPreset"/>. This rule has none, so the methods that read and
  /// write the values are patched.
  /// </summary>
  internal static class DifficultyRule
  {
    private const string Id = "QM_SaveSystem_Saves";

    // Players see this page as Start.
    private const string PageName = "general";
    private const string RuleAbove = "Tutorial";

    private const string SavedPreset = "Custom_saved";

    // The names in the game's files. Players see them as Hard and Unfair.
    private const string HardPreset = "Normal";
    private const string UnfairPreset = "Hard";

    // What the player chose in the difficulty screen. Presets without an entry have their default.
    private static readonly ConditionalWeakTable<DifficultyPreset, StrongBox<bool>> Chosen =
      new ConditionalWeakTable<DifficultyPreset, StrongBox<bool>>();

    private static readonly RuleRecord Rule = new RuleRecord();

    private static State _state;

    // Null if the rule could not be added. Saves are then always allowed.
    private static CampaignRules _campaigns;

    /// <summary>Throws if the game does not have the expected members. There is then no rule.</summary>
    public static void Enable(State state)
    {
      _state = state;
      var readToggle = Method(
        typeof(CustomDifficultyPage), "GetDefaultToggleValue", typeof(DifficultyPreset), typeof(string));
      var changeSetting = Method(typeof(CustomDifficultyScreen), "OnSettingChanged", typeof(string), typeof(object));
      var switchToCustom = Method(typeof(CustomDifficultyScreen), "SwitchToCustomPreset");
      var groupSettings = Method(typeof(CustomDifficultyScreen), "LoadAndGroupSettings");
      var setPreset = Method(typeof(CustomDifficultyScreen), "SetPreset", typeof(string));
      var savePreset = Method(
        typeof(CustomDifficultyScreen), "SaveSettingsBtnOnClick", typeof(CommonButton), typeof(int));
      var startGame = Method(
        typeof(GameModeStateMachine), "ProcessStartGame",
        typeof(bool), typeof(int), typeof(DifficultyPreset), typeof(bool));

      var harmony = new Harmony("QM_SaveSystem.DifficultyRule");
      try
      {
        harmony.Patch(readToggle, prefix: Patch(nameof(BeforeReadToggle)));
        harmony.Patch(changeSetting, postfix: Patch(nameof(AfterChangeSetting)));
        harmony.Patch(
          switchToCustom,
          prefix: Patch(nameof(BeforeSwitchToCustom)),
          postfix: Patch(nameof(AfterSwitchToCustom)));
        harmony.Patch(groupSettings, postfix: Patch(nameof(AfterGroupSettings)));
        harmony.Patch(
          setPreset, prefix: Patch(nameof(BeforeSetPreset)), finalizer: Patch(nameof(AfterSetPreset)));
        harmony.Patch(savePreset, prefix: Patch(nameof(BeforeSavePreset)));
        harmony.Patch(startGame, prefix: Patch(nameof(BeforeStartGame)));
        GameTexts.Add("ui.difficulty." + Id, Texts.SaveSystem);
      }
      catch
      {
        harmony.UnpatchAll(harmony.Id);
        throw;
      }
      // Last, because the difficulty screen fails on a rule that the patches do not handle.
      Data.DifficultySettings.AddRecord(Id, Rule);
      _campaigns = new CampaignRules(Application.persistentDataPath);
    }

    /// <summary>Whether the running campaign may be saved and loaded with this mod.</summary>
    public static bool AreSavesAllowed(State state)
    {
      return _campaigns == null || SaveSettings.IgnoreDifficulty || IsEnabledInCampaign(state);
    }

    /// <summary>
    /// Records the rule of a campaign that was started without it. Otherwise a later change of another rule,
    /// which turns the preset into a custom one, would also change this rule.
    /// </summary>
    public static void RecordCampaign(State state)
    {
      var slot = GameStatus.Slot(state);
      if (_campaigns == null || slot < 0 || _campaigns.AreSavesEnabled(slot) != null)
      {
        return;
      }
      Record(slot, state.Get<Difficulty>()?.Preset);
    }

    private static bool IsEnabledInCampaign(State state)
    {
      return _campaigns.AreSavesEnabled(GameStatus.Slot(state)) ?? IsEnabled(state.Get<Difficulty>()?.Preset);
    }

    private static bool IsEnabled(DifficultyPreset preset)
    {
      if (preset == null)
      {
        return true;
      }
      if (Chosen.TryGetValue(preset, out var chosen))
      {
        return chosen.Value;
      }
      switch (preset.Id)
      {
        case HardPreset:
        case UnfairPreset:
          return false;
        case SavedPreset:
          return SaveSettings.SavedPresetAllowsSaves;
        default:
          return true;
      }
    }

    private static void Choose(DifficultyPreset preset, bool isEnabled)
    {
      Chosen.GetOrCreateValue(preset).Value = isEnabled;
    }

    private static void Record(int slot, DifficultyPreset preset)
    {
      try
      {
        var isEnabled = IsEnabled(preset);
        _campaigns.SetSavesEnabled(slot, isEnabled);
        Log.Info($"Saves are {(isEnabled ? "on" : "off")} in the campaign of slot {slot}, difficulty {preset?.Id}.");
      }
      catch (Exception e)
      {
        Log.Error($"Could not record the save system rule of slot {slot}: {e}");
      }
    }

    // The names of the patch parameters matter: Harmony passes the original's arguments by name, and private
    // fields by their name after three underscores.
    private static bool BeforeReadToggle(
      DifficultyPreset preset, string settingId, bool ____ingameMode, ref bool __result)
    {
      if (settingId != Id)
      {
        return true;
      }
      __result = ____ingameMode ? IsEnabledInCampaign(_state) : IsEnabled(preset);
      return false;
    }

    // The game has already made the preset a custom one.
    private static void AfterChangeSetting(
      string settingId, object value, bool ____isUpdatingUI, DifficultyPreset ____preset)
    {
      if (settingId == Id && !____isUpdatingUI)
      {
        Choose(____preset, (bool)value);
      }
    }

    private static void BeforeSwitchToCustom(DifficultyPreset ____preset, out bool __state)
    {
      __state = IsEnabled(____preset);
    }

    private static void AfterSwitchToCustom(DifficultyPreset ____preset, bool __state)
    {
      Choose(____preset, __state);
    }

    // The game lists the rules in the order of its config, where this one is last.
    private static void AfterGroupSettings(Dictionary<string, List<DifficultySettingsRecord>> ____settingsByPage)
    {
      var rules = ____settingsByPage[PageName];
      var above = rules.FindIndex(rule => rule.Id == RuleAbove);
      if (above >= 0 && rules.Remove(Rule))
      {
        rules.Insert(above + 1, Rule);
      }
    }

    // During a campaign the game copies the properties of all rules with this page name to the new preset, and
    // fails if a rule has none. The screen itself has already grouped the rules and does not need the name.
    private static void BeforeSetPreset(bool ____ingameMode)
    {
      if (____ingameMode)
      {
        Rule.Page = "";
      }
    }

    // A finalizer, so that it also runs after an error.
    private static void AfterSetPreset() => Rule.Page = PageName;

    // During a campaign the screen shows the campaign's rule, which the preset does not know.
    private static void BeforeSavePreset(DifficultyPreset ____preset, bool ____ingameMode)
    {
      SaveSettings.SavedPresetAllowsSaves = ____ingameMode ? IsEnabledInCampaign(_state) : IsEnabled(____preset);
    }

    private static void BeforeStartGame(bool newGame, int slot, DifficultyPreset preset)
    {
      if (newGame)
      {
        Record(slot, preset);
      }
    }

    private static HarmonyMethod Patch(string name) => new HarmonyMethod(typeof(DifficultyRule), name);

    private static MethodInfo Method(Type type, string name, params Type[] parameters)
    {
      return type.GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic, null, parameters, null)
        ?? throw new MissingMethodException(type.Name, name);
    }

    private sealed class RuleRecord : DifficultySettingsRecord
    {
      public RuleRecord()
      {
        Id = DifficultyRule.Id;
        Type = "toggle";
        Page = PageName;
        // Whether it can be changed during a campaign.
        Customizable = false;
      }
    }
  }
}
