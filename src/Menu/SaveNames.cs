using System;
using System.Collections.Generic;
using System.Linq;

namespace QM_SaveSystem
{
  /// <summary>
  /// Names of stored saves. Must stay free of game and Unity types: the unit tests compile this file
  /// without the game.
  /// </summary>
  public static class SaveNames
  {
    public const int MaxLength = 40;

    /// <summary>Removes what must not be in a name. The game's dialogs read angle brackets as formatting.</summary>
    public static string Clean(string name)
    {
      return (name ?? "").Replace("<", "").Replace(">", "").Trim();
    }

    public static bool AreSame(string a, string b)
    {
      return string.Equals(Clean(a), Clean(b), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Returns the name, or if it is taken, the first free one of "name (2)", "name (3)" and so on.</summary>
    public static string FindFree(string name, IEnumerable<string> taken)
    {
      var others = taken.ToList();
      name = Shorten(Clean(name), MaxLength);
      var free = name;
      for (var i = 2; others.Any(other => AreSame(other, free)); i++)
      {
        var number = $" ({i})";
        free = Shorten(name, MaxLength - number.Length) + number;
      }
      return free;
    }

    private static string Shorten(string name, int length)
    {
      return name.Length <= length ? name : name.Substring(0, length).TrimEnd();
    }
  }
}
