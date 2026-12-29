using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace QM_SaveSystem
{
  public sealed class SnapshotManifest
  {
    public int SaveVersion { get; set; }

    public string GameVersion { get; set; }

    public DateTime CreatedUtc { get; set; }

    /// <summary>Name to show to the player. Null in snapshots written without one.</summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public string DisplayName { get; set; }

    /// <summary>File name to size in bytes, before compression.</summary>
    public Dictionary<string, long> Files { get; set; } = new Dictionary<string, long>();

    /// <summary>
    /// Names of the files that are stored compressed, to their compressed size in bytes. Null if there are none.
    /// </summary>
    [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, long> Compressed { get; set; }
  }
}
