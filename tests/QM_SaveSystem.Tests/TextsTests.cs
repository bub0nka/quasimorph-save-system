using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace QM_SaveSystem.Tests
{
  public class TextsTests
  {
    public static TheoryData<string> Names =>
      new TheoryData<string>(typeof(Texts).GetFields().Select(member => member.Name));

    [Theory]
    [MemberData(nameof(Names))]
    public void IsTranslatedWithTheSamePlaceholders(string name)
    {
      var text = (LocalizedText)typeof(Texts).GetField(name)!.GetValue(null)!;

      Assert.False(string.IsNullOrWhiteSpace(text.English));
      Assert.Matches(@"\p{IsCyrillic}", text.Russian);
      Assert.Equal(Placeholders(text.English), Placeholders(text.Russian));
    }

    private static string[] Placeholders(string text)
    {
      return Regex.Matches(text, @"\{[^}]*\}").Select(match => match.Value).Order().ToArray();
    }
  }
}
