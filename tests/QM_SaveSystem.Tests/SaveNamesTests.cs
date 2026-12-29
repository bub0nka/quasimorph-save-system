using System;
using Xunit;

namespace QM_SaveSystem.Tests
{
  public sealed class SaveNamesTests
  {
    [Theory]
    [InlineData("Ship")]
    [InlineData("Ship (2)", "Ship")]
    [InlineData("Ship (3)", "Ship", "Ship (2)")]
    [InlineData("Ship (2)", "Ship", "Ship (3)")]
    [InlineData("Ship", "Ship (2)", "Shipyard")]
    [InlineData("Ship (2)", " sHIP ")]
    public void FreeNameHasTheLowestFreeNumber(string expected, params string[] taken)
    {
      Assert.Equal(expected, SaveNames.FindFree("Ship", taken));
    }

    [Fact]
    public void LongNamesAreShortenedToFitWithTheirNumber()
    {
      var name = new string('a', SaveNames.MaxLength + 5);

      var first = SaveNames.FindFree(name, Array.Empty<string>());
      var second = SaveNames.FindFree(name, new[] { first });

      Assert.Equal(new string('a', SaveNames.MaxLength), first);
      Assert.Equal(new string('a', SaveNames.MaxLength - 4) + " (2)", second);
    }

    [Fact]
    public void NamesAreCleaned()
    {
      Assert.Equal("bShip/b", SaveNames.Clean(" <b>Ship</b> "));
      Assert.Equal("", SaveNames.Clean("<> "));
      Assert.Equal("", SaveNames.Clean(null));
    }
  }
}
