using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;

namespace QM_SaveSystem
{
  /// <summary>
  /// Copies campaign slot files to and from snapshots. Must stay free of game and Unity types:
  /// the unit tests compile this file without the game.
  /// </summary>
  public sealed class SnapshotStore
  {
    public const string Quick = "quick";
    public const string LoadBackup = "before_load";

    // Must not change: players' saves are there.
    private const string RootFolder = "QM_SaveSystem";
    private const string ManifestName = "manifest.json";

    // Each holds any number of snapshots, in folders named by their creation time.
    private const string StoredFolder = "stored";
    private const string OlderQuickFolder = Quick + "_older";
    private const string AutoFolder = "auto";
    private const string TempSuffix = ".tmp";
    private const string OldSuffix = ".old";
    private const string CompressedSuffix = ".gz";

    private readonly string _saveDir;

    public SnapshotStore(string saveDir)
    {
      _saveDir = saveDir;
    }

    public bool Exists(int slot, string name)
    {
      var dir = SnapshotDir(slot, name);
      RecoverInterruptedSwap(dir);
      if (name == Quick && !Directory.Exists(dir))
      {
        PromoteOlderQuick(slot);
      }
      return Directory.Exists(dir);
    }

    /// <summary>
    /// Stores the slot's current files as a snapshot. On failure the previous snapshot is kept.
    /// </summary>
    public void Capture(
      int slot, string name, int saveVersion, string gameVersion, string displayName = null, bool compress = false)
    {
      Capture(slot, name, saveVersion, gameVersion, displayName, compress, requireComplete: true);
    }

    /// <summary>
    /// Stores the slot's current files as the quicksave and keeps the previous one as an older quicksave.
    /// </summary>
    public void CaptureQuick(
      int slot, int saveVersion, string gameVersion, string displayName, bool compress = false)
    {
      var dir = SnapshotDir(slot, Quick);
      var hasPrevious = Exists(slot, Quick);
      var tempDir = WriteTemp(slot, dir, saveVersion, gameVersion, displayName, compress, requireComplete: true);
      if (hasPrevious)
      {
        DeleteLeftovers(slot, OlderQuickFolder);
        var created = ReadManifest(dir, out _)?.CreatedUtc ?? Directory.GetLastWriteTimeUtc(dir);
        var olderDir = SnapshotDir(slot, NewName(slot, OlderQuickFolder, created));
        Directory.CreateDirectory(Path.GetDirectoryName(olderDir));
        // If the game stops after this, the next lookup makes it the quicksave again.
        Directory.Move(dir, olderDir);
      }
      SwapIn(tempDir, dir);
    }

    /// <summary>Stores the slot's current files as a new stored save and returns its snapshot name.</summary>
    public string CreateStored(
      int slot, int saveVersion, string gameVersion, string displayName, bool compress = false)
    {
      return Create(slot, StoredFolder, saveVersion, gameVersion, displayName, compress);
    }

    /// <summary>Stores the slot's current files as a new autosave and returns its snapshot name.</summary>
    public string CreateAuto(int slot, int saveVersion, string gameVersion, bool compress = false)
    {
      return Create(slot, AutoFolder, saveVersion, gameVersion, displayName: null, compress);
    }

    /// <summary>Returns the slot's stored saves, newest first, including those that cannot be loaded.</summary>
    public List<SnapshotInfo> ListStored(int slot, int saveVersion)
    {
      return List(slot, NamesIn(slot, StoredFolder), saveVersion);
    }

    /// <summary>
    /// Returns the quicksave and the older ones, newest first, including those that cannot be loaded.
    /// </summary>
    public List<SnapshotInfo> ListQuick(int slot, int saveVersion)
    {
      var names = Exists(slot, Quick) ? new[] { Quick } : Array.Empty<string>();
      return List(slot, names.Concat(NamesIn(slot, OlderQuickFolder)), saveVersion);
    }

    /// <summary>Returns the slot's autosaves, newest first, including those that cannot be loaded.</summary>
    public List<SnapshotInfo> ListAuto(int slot, int saveVersion)
    {
      return List(slot, NamesIn(slot, AutoFolder), saveVersion);
    }

    /// <summary>Deletes the oldest quicksaves. The limit includes the newest one, which is always kept.</summary>
    public void TrimQuick(int slot, int limit)
    {
      Trim(slot, OlderQuickFolder, limit - 1);
    }

    /// <summary>Deletes the oldest autosaves.</summary>
    public void TrimAuto(int slot, int limit)
    {
      Trim(slot, AutoFolder, limit);
    }

    public int CountStored(int slot)
    {
      return NamesIn(slot, StoredFolder).Count;
    }

    /// <summary>Returns where a file of the snapshot is, whether or not it exists.</summary>
    public string PathOf(int slot, string name, string fileName)
    {
      return Path.Combine(SnapshotDir(slot, name), fileName);
    }

    /// <summary>Returns null if there is no such snapshot.</summary>
    public SnapshotInfo Describe(int slot, string name, int saveVersion)
    {
      if (!Exists(slot, name))
      {
        return null;
      }
      var dir = SnapshotDir(slot, name);
      var manifest = ReadManifest(dir, out _);
      return new SnapshotInfo
      {
        Name = name,
        CreatedUtc = manifest?.CreatedUtc ?? DateTime.MinValue,
        DisplayName = manifest?.DisplayName,
        Size = DirectorySize(dir),
        Problem = FindProblem(slot, name, saveVersion)
      };
    }

    /// <summary>
    /// Deletes a stored save, an autosave or a quicksave. After the newest quicksave, the next one takes its place.
    /// </summary>
    public void Delete(int slot, string name)
    {
      if (name != Quick)
      {
        RequireDeletable(name);
      }
      var dir = SnapshotDir(slot, name);
      RecoverInterruptedSwap(dir);
      RemoveAtOnce(dir);
    }

    /// <summary>
    /// Deletes the slot's files from before the last <see cref="Restore"/>, which can then not be undone.
    /// </summary>
    public void DeleteLoadBackup(int slot)
    {
      var dir = SnapshotDir(slot, LoadBackup);
      RecoverInterruptedSwap(dir);
      RemoveAtOnce(dir);
    }

    /// <summary>Deletes all snapshots of the slot. The game save is not touched.</summary>
    public void DeleteSlot(int slot)
    {
      RemoveAtOnce(SlotDir(slot));
    }

    /// <summary>Returns the size of all snapshots of the slot in bytes.</summary>
    public long SizeOf(int slot)
    {
      return DirectorySize(SlotDir(slot));
    }

    private void Capture(
      int slot, string name, int saveVersion, string gameVersion, string displayName, bool compress,
      bool requireComplete)
    {
      var dir = SnapshotDir(slot, name);
      SwapIn(WriteTemp(slot, dir, saveVersion, gameVersion, displayName, compress, requireComplete), dir);
    }

    private string Create(
      int slot, string folder, int saveVersion, string gameVersion, string displayName, bool compress)
    {
      DeleteLeftovers(slot, folder);
      var name = NewName(slot, folder, DateTime.UtcNow);
      Capture(slot, name, saveVersion, gameVersion, displayName, compress);
      return name;
    }

    private string NewName(int slot, string folder, DateTime createdUtc)
    {
      var taken = NamesIn(slot, folder);
      var first = $"{folder}/{createdUtc.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}";
      var name = first;
      for (var i = 2; taken.Contains(name); i++)
      {
        name = $"{first}-{i}";
      }
      return name;
    }

    /// <summary>Copies the slot's current files next to the snapshot's directory and returns where they are.</summary>
    private string WriteTemp(
      int slot, string dir, int saveVersion, string gameVersion, string displayName, bool compress,
      bool requireComplete)
    {
      RecoverInterruptedSwap(dir);

      var tempDir = dir + TempSuffix;
      DeleteDirectory(tempDir);
      Directory.CreateDirectory(tempDir);

      var manifest = new SnapshotManifest
      {
        SaveVersion = saveVersion,
        GameVersion = gameVersion,
        CreatedUtc = DateTime.UtcNow,
        DisplayName = displayName
      };
      foreach (var fileName in SlotFiles(slot))
      {
        var source = Path.Combine(_saveDir, fileName);
        var target = Path.Combine(tempDir, fileName);
        if (compress && IsCompressible(fileName))
        {
          manifest.Files[fileName] = Compress(source, target + CompressedSuffix);
          manifest.Compressed = manifest.Compressed ?? new Dictionary<string, long>();
          manifest.Compressed[fileName] = new FileInfo(target + CompressedSuffix).Length;
          continue;
        }
        File.Copy(source, target);
        manifest.Files[fileName] = new FileInfo(target).Length;
      }

      var missing = MissingRequiredFile(slot, manifest);
      if (requireComplete && missing != null)
      {
        DeleteDirectory(tempDir);
        throw new IOException($"Slot {slot} has no {missing}.");
      }

      WriteManifest(Path.Combine(tempDir, ManifestName), manifest);
      return tempDir;
    }

    /// <summary>Returns why the snapshot cannot be loaded, or null if it can.</summary>
    public string FindProblem(int slot, string name, int saveVersion)
    {
      if (!Exists(slot, name))
      {
        return "no snapshot";
      }

      var dir = SnapshotDir(slot, name);
      var manifest = ReadManifest(dir, out var problem);
      if (manifest == null)
      {
        return problem;
      }
      if (manifest.SaveVersion != saveVersion)
      {
        return $"save version {manifest.SaveVersion}, the game needs {saveVersion}";
      }

      var missing = MissingRequiredFile(slot, manifest);
      if (missing != null)
      {
        return $"{missing} is not in the manifest";
      }

      var pattern = SlotFilePattern(slot);
      foreach (var file in manifest.Files)
      {
        if (!pattern.IsMatch(file.Key))
        {
          return $"unexpected file {file.Key}";
        }
        var isCompressed = IsCompressed(manifest, file.Key);
        var info = new FileInfo(Path.Combine(dir, isCompressed ? file.Key + CompressedSuffix : file.Key));
        if (!info.Exists)
        {
          return $"{info.Name} is missing";
        }
        if (info.Length != (isCompressed ? manifest.Compressed[file.Key] : file.Value))
        {
          return $"{info.Name} has the wrong size";
        }
      }
      return null;
    }

    /// <summary>
    /// Replaces the slot's files with the snapshot's, after storing them as the load backup.
    /// On failure the slot's files are put back.
    /// </summary>
    public void Restore(int slot, string name, int saveVersion, string gameVersion)
    {
      var problem = FindProblem(slot, name, saveVersion);
      if (problem != null)
      {
        throw new IOException($"Snapshot cannot be loaded: {problem}.");
      }

      StoreLoadBackup(slot, saveVersion, gameVersion);
      ReplaceOrRollBack(slot, SnapshotDir(slot, name));
    }

    // A damaged slot must not prevent restoring a good snapshot over it. Never compressed: putting the
    // files back must work even if decompression is what failed.
    private void StoreLoadBackup(int slot, int saveVersion, string gameVersion)
    {
      Capture(slot, LoadBackup, saveVersion, gameVersion, displayName: null, compress: false, requireComplete: false);
    }

    private void ReplaceOrRollBack(int slot, string dir)
    {
      try
      {
        ReplaceSlotFiles(slot, dir);
      }
      catch
      {
        RollBack(slot);
        throw;
      }
    }

    /// <summary>Puts back the slot's files from before the last <see cref="Restore"/>.</summary>
    public void RollBack(int slot)
    {
      ReplaceSlotFiles(slot, SnapshotDir(slot, LoadBackup));
    }

    private void ReplaceSlotFiles(int slot, string dir)
    {
      var manifest = ReadManifest(dir, out var problem) ?? throw new IOException($"Snapshot has {problem}.");
      foreach (var file in manifest.Files)
      {
        var source = Path.Combine(dir, file.Key);
        var target = Path.Combine(_saveDir, file.Key);
        if (IsCompressed(manifest, file.Key))
        {
          Decompress(source + CompressedSuffix, target, file.Value);
        }
        else
        {
          File.Copy(source, target, overwrite: true);
        }
      }
      foreach (var fileName in SlotFiles(slot).Where(f => !manifest.Files.ContainsKey(f)))
      {
        File.Delete(Path.Combine(_saveDir, fileName));
      }
    }

    // The list of saves reads the header and the thumbnail directly, and neither gets smaller.
    private static bool IsCompressible(string fileName)
    {
      return HasSuffix(fileName, ".dat") && !HasSuffix(fileName, "_header.dat");
    }

    private static bool IsCompressed(SnapshotManifest manifest, string fileName)
    {
      return manifest.Compressed != null && manifest.Compressed.ContainsKey(fileName);
    }

    /// <summary>Returns the size before compression.</summary>
    private static long Compress(string source, string target)
    {
      using (var input = File.OpenRead(source))
      {
        using (var output = new GZipStream(File.Create(target), CompressionMode.Compress))
        {
          input.CopyTo(output);
        }
        return input.Position;
      }
    }

    private static void Decompress(string source, string target, long size)
    {
      using (var input = new GZipStream(File.OpenRead(source), CompressionMode.Decompress))
      using (var output = File.Create(target))
      {
        input.CopyTo(output);
        if (output.Length != size)
        {
          throw new IOException($"{Path.GetFileName(source)} is damaged.");
        }
      }
    }

    private List<string> SlotFiles(int slot)
    {
      var pattern = SlotFilePattern(slot);
      return Directory.GetFiles(_saveDir).Select(Path.GetFileName).Where(f => pattern.IsMatch(f)).ToList();
    }

    // The game writes through "<name>.temp.<guid>" and "<name>.bak"; the extension excludes both.
    private static Regex SlotFilePattern(int slot)
    {
      return new Regex($@"^(autosave_)?slot_{slot}_[^/\\]+\.(dat|png)$");
    }

    private static string MissingRequiredFile(int slot, SnapshotManifest manifest)
    {
      return new[] { "header", "session", "space" }
        .Select(part => $"slot_{slot}_{part}.dat")
        .FirstOrDefault(fileName => !manifest.Files.ContainsKey(fileName));
    }

    /// <summary>Returns null and the problem if the manifest cannot be used.</summary>
    private static SnapshotManifest ReadManifest(string dir, out string problem)
    {
      try
      {
        var text = File.ReadAllText(Path.Combine(dir, ManifestName));
        var manifest = JsonConvert.DeserializeObject<SnapshotManifest>(text);
        problem = manifest?.Files == null ? "empty manifest" : null;
        return problem == null ? manifest : null;
      }
      catch (Exception e) when (e is IOException || e is JsonException || e is UnauthorizedAccessException)
      {
        problem = $"unreadable manifest: {e.Message}";
        return null;
      }
    }

    private static void WriteManifest(string path, SnapshotManifest manifest)
    {
      File.WriteAllText(path, JsonConvert.SerializeObject(manifest, Formatting.Indented));
    }

    private List<SnapshotInfo> List(int slot, IEnumerable<string> names, int saveVersion)
    {
      return names.Select(name => Describe(slot, name, saveVersion)).ToList();
    }

    /// <summary>
    /// Returns the names of the snapshots in the folder, newest first. Those without a date are last.
    /// </summary>
    private List<string> NamesIn(int slot, string folder)
    {
      var root = SnapshotDir(slot, folder);
      if (!Directory.Exists(root))
      {
        return new List<string>();
      }
      foreach (var oldDir in Directory.GetDirectories(root).Where(d => HasSuffix(d, OldSuffix)))
      {
        RecoverInterruptedSwap(oldDir.Substring(0, oldDir.Length - OldSuffix.Length));
      }
      return Directory.GetDirectories(root)
        .Where(dir => !HasSuffix(dir, TempSuffix))
        .OrderByDescending(dir => ReadManifest(dir, out _)?.CreatedUtc ?? DateTime.MinValue)
        .ThenByDescending(dir => dir, StringComparer.Ordinal)
        .Select(dir => $"{folder}/{Path.GetFileName(dir)}")
        .ToList();
    }

    private void Trim(int slot, string folder, int limit)
    {
      foreach (var name in NamesIn(slot, folder).Skip(Math.Max(limit, 0)))
      {
        RemoveAtOnce(SnapshotDir(slot, name));
      }
    }

    // The newest quicksave was deleted, or a crash interrupted CaptureQuick between its two moves.
    private void PromoteOlderQuick(int slot)
    {
      var newest = NamesIn(slot, OlderQuickFolder).FirstOrDefault();
      if (newest != null)
      {
        Directory.Move(SnapshotDir(slot, newest), SnapshotDir(slot, Quick));
      }
    }

    // An interrupted capture or deletion leaves its files behind. The ID is not used again, so nothing
    // else would remove them.
    private void DeleteLeftovers(int slot, string folder)
    {
      var root = SnapshotDir(slot, folder);
      if (!Directory.Exists(root))
      {
        return;
      }
      foreach (var dir in Directory.GetDirectories(root).Where(d => HasSuffix(d, TempSuffix)))
      {
        DeleteDirectory(dir);
      }
    }

    private static void RequireDeletable(string name)
    {
      var separator = name.IndexOf('/');
      var folder = separator < 0 ? "" : name.Substring(0, separator);
      var id = name.Substring(separator + 1);
      if ((folder != StoredFolder && folder != OlderQuickFolder && folder != AutoFolder)
        || id == "" || id == "." || id == ".." || id != Path.GetFileName(id))
      {
        throw new ArgumentException($"{name} is not a save that can be deleted.", nameof(name));
      }
    }

    private static bool HasSuffix(string path, string suffix)
    {
      return path.EndsWith(suffix, StringComparison.Ordinal);
    }

    private static long DirectorySize(string dir)
    {
      return Directory.Exists(dir)
        ? new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories).Sum(file => file.Length)
        : 0;
    }

    private static void SwapIn(string newDir, string dir)
    {
      var oldDir = OldDir(dir);
      if (Directory.Exists(dir))
      {
        Directory.Move(dir, oldDir);
      }
      Directory.Move(newDir, dir);
      DeleteDirectory(oldDir);
    }

    // Renamed first, so that an interruption does not leave half a snapshot under its name.
    private static void RemoveAtOnce(string dir)
    {
      var tempDir = dir + TempSuffix;
      DeleteDirectory(tempDir);
      if (Directory.Exists(dir))
      {
        Directory.Move(dir, tempDir);
        DeleteDirectory(tempDir);
      }
    }

    // A crash between the two moves in SwapIn leaves only the old directory.
    private static void RecoverInterruptedSwap(string dir)
    {
      var oldDir = OldDir(dir);
      if (!Directory.Exists(oldDir))
      {
        return;
      }
      if (Directory.Exists(dir))
      {
        DeleteDirectory(oldDir);
      }
      else
      {
        Directory.Move(oldDir, dir);
      }
    }

    private string SnapshotDir(int slot, string name)
    {
      return Path.Combine(SlotDir(slot), name);
    }

    private string SlotDir(int slot)
    {
      return Path.Combine(_saveDir, RootFolder, $"slot_{slot}");
    }

    private static string OldDir(string dir)
    {
      return dir + OldSuffix;
    }

    private static void DeleteDirectory(string dir)
    {
      if (Directory.Exists(dir))
      {
        Directory.Delete(dir, recursive: true);
      }
    }
  }
}
