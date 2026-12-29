using MGSC;

namespace QM_SaveSystem
{
  /// <summary>What the menu works with.</summary>
  internal sealed class MenuContext
  {
    public MenuContext(State state, SnapshotStore store, SnapshotActions actions)
    {
      State = state;
      Store = store;
      Actions = actions;
    }

    public State State { get; }

    public SnapshotStore Store { get; }

    public SnapshotActions Actions { get; }

    public MenuAccess Access { get; } = new MenuAccess();
  }
}
