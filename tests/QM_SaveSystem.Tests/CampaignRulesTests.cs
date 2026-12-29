using System;
using System.IO;
using Xunit;

namespace QM_SaveSystem.Tests
{
  public sealed class CampaignRulesTests : IDisposable
  {
    private readonly string _root = Directory.CreateTempSubdirectory("qm_rules_").FullName;
    private readonly CampaignRules _rules;

    public CampaignRulesTests()
    {
      _rules = new CampaignRules(_root);
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void NothingIsRecordedAtFirst()
    {
      Assert.Null(_rules.AreSavesEnabled(0));
      Assert.Empty(Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public void EachSlotHasItsOwnRuleThatCanBeReplaced()
    {
      _rules.SetSavesEnabled(0, false);
      _rules.SetSavesEnabled(1, false);
      _rules.SetSavesEnabled(1, true);

      Assert.False(_rules.AreSavesEnabled(0));
      Assert.True(_rules.AreSavesEnabled(1));
      Assert.Null(_rules.AreSavesEnabled(2));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("{\"SavesEnabled\":")]
    [InlineData("{\"SavesEnabled\":\"maybe\"}")]
    public void DamagedFileCountsAsNotRecorded(string content)
    {
      _rules.SetSavesEnabled(0, false);
      File.WriteAllText(Path.Combine(_root, "QM_SaveSystem", "slot_0", "campaign.json"), content);

      Assert.Null(_rules.AreSavesEnabled(0));
    }

    [Fact]
    public void RuleIsDeletedWithTheSnapshotsOfItsSlot()
    {
      _rules.SetSavesEnabled(0, false);

      new SnapshotStore(_root).DeleteSlot(0);

      Assert.Null(_rules.AreSavesEnabled(0));
    }
  }
}
