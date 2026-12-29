using System;
using System.IO;
using Newtonsoft.Json;

namespace QM_SaveSystem
{
  /// <summary>
  /// Remembers for each campaign whether its difficulty allows saves. Kept next to the snapshots and not in
  /// the game's save, which must stay loadable without this mod. Must stay free of game and Unity types: the
  /// unit tests compile this file without the game.
  /// </summary>
  public sealed class CampaignRules
  {
    private const string FileName = "campaign.json";

    private readonly string _saveDir;

    public CampaignRules(string saveDir)
    {
      _saveDir = saveDir;
    }

    /// <summary>Returns null if nothing is recorded for the campaign, or it cannot be read.</summary>
    public bool? AreSavesEnabled(int slot)
    {
      try
      {
        var path = PathOf(slot);
        return File.Exists(path)
          ? JsonConvert.DeserializeObject<Rules>(File.ReadAllText(path))?.SavesEnabled
          : null;
      }
      catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException)
      {
        return null;
      }
    }

    public void SetSavesEnabled(int slot, bool isEnabled)
    {
      var path = PathOf(slot);
      Directory.CreateDirectory(Path.GetDirectoryName(path));
      File.WriteAllText(path, JsonConvert.SerializeObject(new Rules { SavesEnabled = isEnabled }));
    }

    // The folder of the campaign slot's snapshots, which is deleted with the campaign.
    private string PathOf(int slot) => Path.Combine(_saveDir, "QM_SaveSystem", $"slot_{slot}", FileName);

    private sealed class Rules
    {
      public bool? SavesEnabled { get; set; }
    }
  }
}
