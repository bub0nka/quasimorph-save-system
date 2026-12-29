using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace QM_SaveSystem.Tests
{
  public sealed class SnapshotStoreTests : IDisposable
  {
    private const int Version = 50;

    private readonly string _root = Directory.CreateTempSubdirectory("qm_save_").FullName;
    private readonly SnapshotStore _store;

    public SnapshotStoreTests()
    {
      _store = new SnapshotStore(_root);
      Write("slot_0_header.dat", "header");
      Write("slot_0_session.dat", "session");
      Write("slot_0_space.dat", "space");
      Write("slot_0_thumbnail.png", "image");
      Write("slot_0_dung_a.dat", "floor a");
      Write("autosave_slot_0_session.dat", "auto");
      Write("slot_1_session.dat", "other slot");
      Write("bestiary.dat", "global");
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void RestoreBringsBackExactlyTheCapturedFiles()
    {
      var before = LiveFiles();
      Capture();
      ChangeSlot();

      Restore();

      Assert.Equal(before, LiveFiles());
    }

    [Fact]
    public void RestoreLeavesOtherSlotsAndGlobalFilesAlone()
    {
      Capture();
      Write("slot_1_session.dat", "other slot, later");
      Write("bestiary.dat", "global, later");

      Restore();

      Assert.Equal("other slot, later", Read("slot_1_session.dat"));
      Assert.Equal("global, later", Read("bestiary.dat"));
    }

    [Fact]
    public void SnapshotCanBeRestoredRepeatedly()
    {
      var before = LiveFiles();
      Capture();
      for (var i = 0; i < 3; i++)
      {
        ChangeSlot();
        Restore();
        Assert.Equal(before, LiveFiles());
      }
    }

    [Fact]
    public void CaptureReplacesThePreviousSnapshot()
    {
      Capture();
      ChangeSlot();
      var second = LiveFiles();
      Capture();
      Write("slot_0_session.dat", "third");

      Restore();

      Assert.Equal(second, LiveFiles());
    }

    [Fact]
    public void CaptureIgnoresTheGamesTemporaryFiles()
    {
      Write("slot_0_session.dat.temp.1234", "partial");
      Write("slot_0_session.dat.bak", "backup");

      Capture();

      Assert.Empty(Directory.GetFiles(QuickDir, "*.temp.*"));
      Assert.Empty(Directory.GetFiles(QuickDir, "*.bak"));
    }

    [Fact]
    public void FailedCaptureKeepsThePreviousSnapshot()
    {
      Capture();
      File.Delete(Live("slot_0_space.dat"));

      Assert.Throws<IOException>(Capture);

      Assert.Null(Problem());
      Restore();
      Assert.Equal("space", Read("slot_0_space.dat"));
    }

    [Fact]
    public void FailedCopyDuringCaptureKeepsThePreviousSnapshot()
    {
      if (OperatingSystem.IsWindows())
      {
        return; // Needs Unix permissions.
      }
      Capture();
      File.SetUnixFileMode(Live("slot_0_session.dat"), UnixFileMode.None);

      Assert.Throws<UnauthorizedAccessException>(Capture);

      Assert.Null(Problem());
    }

    [Fact]
    public void FailedRestoreRollsTheSlotBack()
    {
      Write("slot_0_dung_z.dat", "floor z");
      Capture();
      ChangeSlot();
      File.Delete(Live("slot_0_dung_z.dat"));
      // A directory in the way makes copying this one file fail.
      Directory.CreateDirectory(Live("slot_0_dung_z.dat"));
      var before = LiveFiles();

      Assert.ThrowsAny<Exception>(Restore);

      Assert.Equal(before, LiveFiles());
    }

    [Fact]
    public void RollBackUndoesARestore()
    {
      Capture();
      ChangeSlot();
      var before = LiveFiles();
      Restore();
      Write("slot_0_error.dat", "written by a failed load");

      _store.RollBack(0);

      Assert.Equal(before, LiveFiles());
    }

    [Fact]
    public void SnapshotSurvivesSlotDeletion()
    {
      var before = LiveFiles();
      Capture();
      foreach (var file in Directory.GetFiles(_root, "*slot_0_*"))
      {
        File.Delete(file);
      }

      Assert.Null(Problem());
      Assert.True(before.Count > LiveFiles().Count);
    }

    [Fact]
    public void InterruptedSwapIsRecovered()
    {
      Capture();
      Directory.Move(QuickDir, QuickDir + ".old");
      Directory.CreateDirectory(QuickDir + ".tmp");

      Assert.Null(Problem());
      Capture();
      Assert.Null(Problem());
      Assert.False(Directory.Exists(QuickDir + ".tmp"));
    }

    [Fact]
    public void UnusableSnapshotsAreRejectedWithoutTouchingTheSlot()
    {
      Assert.Equal("no snapshot", Problem());

      Capture();
      Assert.Contains("save version", _store.FindProblem(0, SnapshotStore.Quick, Version + 1));

      File.WriteAllText(Path.Combine(QuickDir, "slot_0_session.dat"), "cut");
      Assert.Contains("wrong size", Problem());

      File.Delete(Path.Combine(QuickDir, "slot_0_session.dat"));
      Assert.Contains("missing", Problem());

      var before = LiveFiles();
      Assert.Throws<IOException>(Restore);
      Assert.Equal(before, LiveFiles());

      File.WriteAllText(Path.Combine(QuickDir, "manifest.json"), "{ not json");
      Assert.Contains("unreadable manifest", Problem());

      File.WriteAllText(Path.Combine(QuickDir, "manifest.json"), "");
      Assert.Contains("empty manifest", Problem());
    }

    [Fact]
    public void ManifestCannotPointOutsideTheSnapshot()
    {
      Capture();
      var path = Path.Combine(QuickDir, "manifest.json");
      File.WriteAllText(path, File.ReadAllText(path).Replace("slot_0_dung_a.dat", "slot_0_/../../x.dat"));

      Assert.Contains("unexpected file", Problem());
    }

    [Fact]
    public void StoredSavesAreListedNewestFirst()
    {
      // Usually within one second, so this also covers IDs that are taken.
      var names = Enumerable.Range(1, 3).Select(i => CreateStored($"Floor {i}")).ToList();

      var list = ListStored();

      Assert.Equal(3, names.Distinct().Count());
      Assert.Equal(new[] { "Floor 3", "Floor 2", "Floor 1" }, list.Select(s => s.DisplayName));
      Assert.Equal(Enumerable.Reverse(names), list.Select(s => s.Name));
      Assert.All(list, s => Assert.Null(s.Problem));
      Assert.All(list, s => Assert.True(s.Size > 0));
      Assert.Equal(3, _store.CountStored(0));
      Assert.Equal(list.Sum(s => s.Size), _store.SizeOf(0));
    }

    [Fact]
    public void SlotWithoutSnapshotsIsEmpty()
    {
      Assert.Empty(ListStored());
      Assert.Equal(0, _store.CountStored(0));
      Assert.Equal(0, _store.SizeOf(0));
      Assert.Null(_store.Describe(0, SnapshotStore.Quick, Version));
    }

    [Fact]
    public void StoredSavesBelongToTheirSlot()
    {
      Write("slot_1_header.dat", "header");
      Write("slot_1_space.dat", "space");
      CreateStored("Ship");
      _store.CreateStored(1, Version, "test", "Other");

      Assert.Equal("Ship", Assert.Single(ListStored()).DisplayName);
      Assert.Equal("Other", Assert.Single(_store.ListStored(1, Version)).DisplayName);
    }

    [Fact]
    public void StoredSaveIsRestored()
    {
      var before = LiveFiles();
      var name = CreateStored("Ship");
      ChangeSlot();

      _store.Restore(0, name, Version, "test");

      Assert.Equal(before, LiveFiles());
    }

    [Fact]
    public void OverwritingKeepsTheIdAndReplacesTheName()
    {
      var name = CreateStored("Ship");
      var first = Assert.Single(ListStored());

      _store.Capture(0, name, Version, "test", "Mine");

      var second = Assert.Single(ListStored());
      Assert.Equal(name, second.Name);
      Assert.Equal("Mine", second.DisplayName);
      Assert.True(second.CreatedUtc > first.CreatedUtc);
    }

    [Fact]
    public void DeleteRemovesOnlyThatStoredSave()
    {
      Capture();
      var first = CreateStored("Floor 1");
      var second = CreateStored("Floor 2");

      _store.Delete(0, first);

      Assert.Equal(second, Assert.Single(ListStored()).Name);
      Assert.False(Directory.Exists(StoredDir(first)));
      Assert.Null(Problem());
    }

    [Theory]
    [InlineData(SnapshotStore.LoadBackup)]
    [InlineData("stored")]
    [InlineData("stored/")]
    [InlineData("stored/..")]
    [InlineData("stored/../quick")]
    [InlineData("quick_older")]
    [InlineData("quick_older/..")]
    [InlineData("auto/../quick")]
    [InlineData("other/20260101-000000")]
    public void OnlySavesCanBeDeleted(string name)
    {
      Capture();
      CreateStored("Ship");
      Restore();

      Assert.Throws<ArgumentException>(() => _store.Delete(0, name));

      Assert.True(_store.Exists(0, SnapshotStore.Quick));
      Assert.True(_store.Exists(0, SnapshotStore.LoadBackup));
      Assert.Equal(1, _store.CountStored(0));
    }

    [Fact]
    public void DeleteSlotRemovesAllItsSnapshotsAndNothingElse()
    {
      Write("slot_1_header.dat", "header");
      Write("slot_1_space.dat", "space");
      _store.CreateStored(1, Version, "test", "Other");
      Capture();
      CreateStored("Ship");
      Restore();
      var before = LiveFiles();

      _store.DeleteSlot(0);
      _store.DeleteSlot(0);

      Assert.Equal(before, LiveFiles());
      Assert.Equal(0, _store.SizeOf(0));
      Assert.False(_store.Exists(0, SnapshotStore.Quick));
      Assert.Equal(1, _store.CountStored(1));
    }

    [Fact]
    public void DamagedStoredSavesAreListedAndCanBeDeleted()
    {
      var damaged = CreateStored("Floor 1");
      var good = CreateStored("Floor 2");
      File.WriteAllText(Path.Combine(StoredDir(damaged), "manifest.json"), "{ not json");

      var list = ListStored();
      Assert.Equal(new[] { good, damaged }, list.Select(s => s.Name));
      Assert.Null(list[0].Problem);
      Assert.Contains("unreadable manifest", list[1].Problem);

      _store.Delete(0, damaged);
      Assert.Equal(good, Assert.Single(ListStored()).Name);
    }

    [Fact]
    public void InterruptedChangesOfStoredSavesAreCleanedUp()
    {
      var swapped = CreateStored("Floor 1");
      Directory.Move(StoredDir(swapped), StoredDir(swapped) + ".old");
      var leftover = StoredDir("stored/20200101-000000.tmp");
      Directory.CreateDirectory(leftover);

      Assert.Equal(swapped, Assert.Single(ListStored()).Name);

      CreateStored("Floor 2");
      Assert.Equal(2, _store.CountStored(0));
      Assert.False(Directory.Exists(leftover));
    }

    [Fact]
    public void QuicksaveCanBeDeleted()
    {
      Capture();
      CreateStored("Ship");

      _store.Delete(0, SnapshotStore.Quick);

      Assert.False(_store.Exists(0, SnapshotStore.Quick));
      Assert.Equal(1, _store.CountStored(0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(20)]
    public void OlderQuicksavesAreKeptUpToTheLimit(int limit)
    {
      for (var i = 1; i <= limit + 2; i++)
      {
        QuickSave($"session {i}");
        _store.TrimQuick(0, limit);
      }

      var expected = Enumerable.Range(3, limit).Reverse().Select(i => $"session {i}");
      Assert.Equal(expected, QuickSessions());
      Assert.Equal(SnapshotStore.Quick, ListQuick()[0].Name);
      Assert.All(ListQuick(), s => Assert.Null(s.Problem));
    }

    [Fact]
    public void OlderQuicksaveCanBeLoaded()
    {
      QuickSave("one");
      QuickSave("two");

      _store.Restore(0, ListQuick()[1].Name, Version, "test");

      Assert.Equal("one", Read("slot_0_session.dat"));
      Assert.Equal(new[] { "two", "one" }, QuickSessions());
    }

    [Fact]
    public void DeletingAQuicksaveMovesTheOlderOnesUp()
    {
      foreach (var session in new[] { "one", "two", "three", "four" })
      {
        QuickSave(session);
      }

      _store.Delete(0, ListQuick()[1].Name);
      Assert.Equal(new[] { "four", "two", "one" }, QuickSessions());

      _store.Delete(0, SnapshotStore.Quick);
      Assert.True(_store.Exists(0, SnapshotStore.Quick));
      Assert.Equal(new[] { "two", "one" }, QuickSessions());
      Assert.Equal(SnapshotStore.Quick, ListQuick()[0].Name);
    }

    [Fact]
    public void ReplacingTheQuicksaveKeepsTheOlderOnes()
    {
      QuickSave("one");
      QuickSave("two");
      Write("slot_0_session.dat", "three");

      Capture();

      Assert.Equal(new[] { "three", "one" }, QuickSessions());
    }

    [Fact]
    public void FailedQuicksaveKeepsAllQuicksaves()
    {
      QuickSave("one");
      QuickSave("two");
      File.Delete(Live("slot_0_space.dat"));

      Assert.Throws<IOException>(() => QuickSave("three"));

      Assert.Equal(new[] { "two", "one" }, QuickSessions());
    }

    [Fact]
    public void DamagedQuicksaveDoesNotPreventANewOne()
    {
      QuickSave("one");
      File.WriteAllText(Path.Combine(QuickDir, "manifest.json"), "{");

      QuickSave("two");

      Assert.Equal(new[] { "two", "one" }, QuickSessions());
      Assert.Null(ListQuick()[0].Problem);
      Assert.NotNull(ListQuick()[1].Problem);
    }

    [Fact]
    public void AutosavesAreSeparateFromOtherSaves()
    {
      QuickSave("quick");
      CreateStored("Ship");
      var names = Enumerable.Range(0, 4).Select(i => _store.CreateAuto(0, Version, "test")).ToList();
      Assert.Equal(Enumerable.Reverse(names), ListAuto().Select(s => s.Name));

      _store.TrimAuto(0, 2);
      Assert.Equal(new[] { names[3], names[2] }, ListAuto().Select(s => s.Name));

      _store.Delete(0, names[3]);
      Assert.Equal(names[2], Assert.Single(ListAuto()).Name);
      Assert.Single(ListQuick());
      Assert.Equal(1, _store.CountStored(0));

      _store.DeleteSlot(0);
      Assert.Empty(ListAuto());
      Assert.Empty(ListQuick());
    }

    [Fact]
    public void CompressedSnapshotIsSmallerAndRestoresTheSameFiles()
    {
      Write("slot_0_session.dat", new string('s', 200000));
      Write("slot_0_thumbnail.png", "image");
      var before = LiveFiles();
      Capture();
      var plainSize = ListQuick()[0].Size;

      CaptureCompressed();
      Assert.True(ListQuick()[0].Size < plainSize / 10);
      Assert.Null(Problem());

      ChangeSlot();
      Restore();
      Assert.Equal(before, LiveFiles());
    }

    [Fact]
    public void HeaderThumbnailAndLoadBackupAreNotCompressed()
    {
      Write("slot_0_thumbnail.png", "image");
      CaptureCompressed();

      Assert.True(File.Exists(Path.Combine(QuickDir, "slot_0_header.dat")));
      Assert.True(File.Exists(Path.Combine(QuickDir, "slot_0_thumbnail.png")));
      Assert.True(File.Exists(Path.Combine(QuickDir, "slot_0_session.dat.gz")));
      Assert.False(File.Exists(Path.Combine(QuickDir, "slot_0_session.dat")));

      Restore();
      var backup = Path.GetDirectoryName(_store.PathOf(0, SnapshotStore.LoadBackup, "manifest.json"));
      Assert.Empty(Directory.GetFiles(backup, "*.gz"));
    }

    [Fact]
    public void PlainAndCompressedSnapshotsCanBeMixed()
    {
      foreach (var (session, compress) in new[] { ("one", false), ("two", true), ("three", false), ("four", true) })
      {
        Write("slot_0_session.dat", session);
        _store.CaptureQuick(0, Version, "test", null, compress);
      }

      var loaded = new List<string>();
      foreach (var quicksave in ListQuick())
      {
        Assert.Null(quicksave.Problem);
        _store.Restore(0, quicksave.Name, Version, "test");
        loaded.Add(Read("slot_0_session.dat"));
      }
      Assert.Equal(new[] { "four", "three", "two", "one" }, loaded);
    }

    [Fact]
    public void PlainManifestDoesNotMentionCompression()
    {
      Capture();

      Assert.DoesNotContain("Compressed", File.ReadAllText(Path.Combine(QuickDir, "manifest.json")));
    }

    [Fact]
    public void MissingOrShortenedCompressedFileIsReported()
    {
      CaptureCompressed();
      var file = Path.Combine(QuickDir, "slot_0_session.dat.gz");

      File.WriteAllBytes(file, File.ReadAllBytes(file).Skip(1).ToArray());
      Assert.Contains("wrong size", Problem());

      File.Delete(file);
      Assert.Contains("missing", Problem());
    }

    [Fact]
    public void DamagedCompressedFilePutsTheSlotBack()
    {
      CaptureCompressed();
      ChangeSlot();
      var before = LiveFiles();
      var file = Path.Combine(QuickDir, "slot_0_session.dat.gz");
      File.WriteAllBytes(file, new byte[new FileInfo(file).Length]);
      Assert.Null(Problem());

      Assert.ThrowsAny<Exception>(Restore);

      Assert.Equal(before, LiveFiles());
    }

    [Fact]
    public void LoadBackupCanBeDeleted()
    {
      Capture();
      Restore();
      Assert.True(_store.Exists(0, SnapshotStore.LoadBackup));

      _store.DeleteLoadBackup(0);
      _store.DeleteLoadBackup(0);

      Assert.False(_store.Exists(0, SnapshotStore.LoadBackup));
      Assert.Null(Problem());
    }

    [Fact]
    public void ManifestWithoutNamesIsAccepted()
    {
      Capture();

      Assert.DoesNotContain("DisplayName", File.ReadAllText(Path.Combine(QuickDir, "manifest.json")));
      var info = _store.Describe(0, SnapshotStore.Quick, Version);
      Assert.Null(info.Problem);
      Assert.Null(info.DisplayName);
    }

    private string CreateStored(string displayName) => _store.CreateStored(0, Version, "test", displayName);

    private List<SnapshotInfo> ListStored() => _store.ListStored(0, Version);

    private void CaptureCompressed() =>
      _store.Capture(0, SnapshotStore.Quick, Version, "test", compress: true);

    private void QuickSave(string session)
    {
      Write("slot_0_session.dat", session);
      _store.CaptureQuick(0, Version, "test", null);
    }

    private List<SnapshotInfo> ListQuick() => _store.ListQuick(0, Version);

    private List<SnapshotInfo> ListAuto() => _store.ListAuto(0, Version);

    private IEnumerable<string> QuickSessions() =>
      ListQuick().Select(s => File.ReadAllText(_store.PathOf(0, s.Name, "slot_0_session.dat")));

    private string StoredDir(string name) => Path.Combine(_root, "QM_SaveSystem", "slot_0", name);

    private string QuickDir => Path.Combine(_root, "QM_SaveSystem", "slot_0", "quick");

    private void Capture() => _store.Capture(0, SnapshotStore.Quick, Version, "test");

    private void Restore() => _store.Restore(0, SnapshotStore.Quick, Version, "test");

    private string Problem() => _store.FindProblem(0, SnapshotStore.Quick, Version);

    private void ChangeSlot()
    {
      Write("slot_0_session.dat", "changed session");
      Write("slot_0_dung_b.dat", "new floor");
      File.Delete(Live("slot_0_dung_a.dat"));
      File.Delete(Live("autosave_slot_0_session.dat"));
    }

    private string Live(string name) => Path.Combine(_root, name);

    private void Write(string name, string content) => File.WriteAllText(Live(name), content);

    private string Read(string name) => File.ReadAllText(Live(name));

    private SortedDictionary<string, string> LiveFiles() =>
      new(Directory.GetFiles(_root).ToDictionary(f => Path.GetFileName(f), File.ReadAllText));
  }
}
