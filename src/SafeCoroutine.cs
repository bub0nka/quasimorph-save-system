using System;
using System.Collections;
using System.Collections.Generic;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>
  /// Unity silently abandons a coroutine when a nested one throws, which would leave the player on
  /// a black screen. Nested coroutines are therefore stepped here, where exceptions can be caught.
  /// </summary>
  internal static class SafeCoroutine
  {
    /// <param name="onEnd">Called when the operation ends in any way, before <paramref name="onError"/>.</param>
    public static void Start(IEnumerator operation, Action onEnd, Action<Exception> onError)
    {
      SingletonMonoBehaviour<CoroutineRunner>.Instance.StartCoroutine(Run(operation, onEnd, onError));
    }

    private static IEnumerator Run(IEnumerator operation, Action onEnd, Action<Exception> onError)
    {
      var stack = new Stack<IEnumerator>();
      stack.Push(operation);
      while (stack.Count > 0)
      {
        object current;
        try
        {
          if (!stack.Peek().MoveNext())
          {
            stack.Pop();
            continue;
          }
          current = stack.Peek().Current;
        }
        catch (Exception e)
        {
          onEnd();
          onError(e);
          yield break;
        }

        if (current is IEnumerator nested)
        {
          stack.Push(nested);
        }
        else
        {
          yield return current;
        }
      }
      onEnd();
    }
  }
}
