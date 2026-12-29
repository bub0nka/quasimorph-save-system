using System;

namespace QM_SaveSystem
{
  /// <summary>What a list of snapshots shows about one of them.</summary>
  public sealed class SnapshotInfo
  {
    /// <summary>The name <see cref="SnapshotStore"/> knows it by, not one to show to the player.</summary>
    public string Name { get; set; }

    /// <summary><see cref="DateTime.MinValue"/> if the manifest is unreadable.</summary>
    public DateTime CreatedUtc { get; set; }

    /// <summary>Null in snapshots written without one.</summary>
    public string DisplayName { get; set; }

    /// <summary>Size in bytes.</summary>
    public long Size { get; set; }

    /// <summary>Why the snapshot cannot be loaded, or null if it can.</summary>
    public string Problem { get; set; }
  }
}
