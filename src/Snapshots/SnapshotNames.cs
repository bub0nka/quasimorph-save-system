using System;
using System.Linq;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>Automatic names of snapshots, in the game's current language.</summary>
  internal static class SnapshotNames
  {
    /// <summary>Returns where the player is, or null if that fails: a name must not prevent saving.</summary>
    public static string AutoName(State state)
    {
      try
      {
        return state.Get<DungeonGameMode>() != null ? DungeonName(state) : GameTexts.Get(Texts.Ship);
      }
      catch (Exception e)
      {
        Log.Error($"Could not find a name for the snapshot: {e}");
        return null;
      }
    }

    private static string DungeonName(State state)
    {
      var raid = state.Get<RaidMetadata>();
      var floor = FormatHelper.GetLocationCaptionTag(
        raid, state.Get<Missions>(), state.Get<LocationMetadata>().LocationId);

      // Many floors are only called "Floor 1", so the station is always included.
      var parts = new[] { $"station.{raid.StationId}.name", floor }
        .Select(Translate)
        .Where(text => text != null)
        .Distinct()
        .ToList();
      return parts.Count > 0 ? string.Join(", ", parts) : GameTexts.Get(Texts.Mission);
    }

    // The game returns the key itself if there is no text, which is so for the floors of some missions.
    private static string Translate(string key)
    {
      var text = Localization.Get(key, warnIfMissingTag: false);
      return string.IsNullOrEmpty(text) || text == key ? null : text;
    }
  }
}
