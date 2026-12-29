using UnityEngine;

namespace QM_SaveSystem
{
  internal static class Log
  {
    private const string Prefix = "[QM_SaveSystem] ";

    public static void Info(string message)
    {
      Debug.Log(Prefix + message);
    }

    public static void Error(string message)
    {
      Debug.LogError(Prefix + message);
    }
  }
}
