using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MGSC;

namespace QM_SaveSystem
{
  /// <summary>Saves the running game under a name, into a new stored save or over an existing one.</summary>
  [UIView]
  public sealed class SaveGameScreen : SnapshotListScreen, IProcessable
  {
    private InputFieldWrapper _name;
    private CommonButton _button;
    private string _buttonText;

    // The save that the entered name belongs to, or null for a new one.
    private StoredSaveRow _target;

    private bool _isKeyPending;

    protected override string TitleKey => MenuTexts.SaveGame;

    private string EnteredName => SaveNames.Clean(_name.GetText());

    // While a name is typed, its keys must not do anything else. The same goes for the key that ends it.
    public void Process(out bool interruptProcessing)
    {
      interruptProcessing = _isKeyPending || _name.IsFocusedInputField;
    }

    protected override void Initialize()
    {
      _name = GetComponentInChildren<InputFieldWrapper>(includeInactive: true);
      _button = ScreenPrefab.FindSaveButton(transform);
      _button.OnClick += (button, clicks) => SaveOrAsk();

      var input = Context.Access.InputField(_name);
      input.onValueChanged.AddListener(text => FindTarget(null));
      input.onSubmit.AddListener(text => AfterKey(SaveOrAsk));
      _name.OnEndEdit += text =>
      {
        if (_name.WasCanceled)
        {
          AfterKey(() => UI.Back());
        }
      };
    }

    protected override void OnOpening()
    {
      var name = SnapshotNames.AutoName(Context.State) ?? GameTexts.Get(Texts.DefaultName);
      _name.SetText(SaveNames.FindFree(name, Rows.Select(row => row.Title)));
      FindTarget(null);
    }

    protected override void OnEnable()
    {
      base.OnEnable();
      _isKeyPending = false;
      if (Context == null)
      {
        return;
      }
      UI.Navigation.Select(_name);
      // With a controller this would open the on-screen keyboard, although the proposed name may do.
      if (SingletonMonoBehaviour<InputController>.Instance.Mode != InputController.InputMode.Controller)
      {
        _name.ActivateInputField();
        StartCoroutine(MoveCursorToEnd());
      }
    }

    // Quicksaves and autosaves are not listed: they are deleted when there are too many.
    internal override IEnumerable<(SnapshotInfo Snapshot, string Title)> ListSnapshots()
    {
      return ListStored();
    }

    internal override void PrepareRow(StoredSaveRow row)
    {
      row.HideDelete();
      row.Clicked += () =>
      {
        _name.SetText(row.Title);
        FindTarget(row);
      };
    }

    protected override void SetAllowed(bool isAllowed)
    {
      _button.SetInteractable(isAllowed && EnteredName != "");
      // The game uses the same frame for the row under the mouse, and hides it when the mouse leaves.
      _target?.SetHighlighted(true);
    }

    /// <param name="clicked">Preferred if several saves have the entered name.</param>
    private void FindTarget(StoredSaveRow clicked)
    {
      var name = EnteredName;
      _target = clicked ?? Rows.FirstOrDefault(row => SaveNames.AreSame(row.Title, name));
      foreach (var row in Rows)
      {
        row.SetHighlighted(row == _target);
      }

      var text = _target == null ? MenuTexts.Save : MenuTexts.Overwrite;
      if (_buttonText != text)
      {
        _buttonText = text;
        ScreenPrefab.SetLabel(_button, text);
      }
    }

    private void SaveOrAsk()
    {
      var name = EnteredName;
      if (name == "")
      {
        return;
      }
      if (_target == null)
      {
        Save(null, name);
        return;
      }
      var snapshot = _target.Snapshot.Name;
      Confirm(MenuTexts.ConfirmOverwrite, _target.Title, () => Save(snapshot, name));
    }

    /// <param name="snapshot">The stored save to replace, or null for a new one.</param>
    private void Save(string snapshot, string name)
    {
      if (!IsAllowed)
      {
        GameTexts.Notify(Texts.CannotSaveNow);
        return;
      }
      // The thumbnail must show the game and not this menu.
      UI.BackToDefault();
      Context.Actions.SaveStored(
        Context.State,
        snapshot,
        name,
        onSaved: () => GameTexts.Notify(Texts.Saved, name),
        onFailed: () => GameTexts.Notify(snapshot == null
          ? Texts.SaveFailed
          : Texts.OverwriteFailed));
    }

    // The field only takes the focus at the end of the frame, and has not laid out its text before.
    private IEnumerator MoveCursorToEnd()
    {
      yield return null;
      Context.Access.InputField(_name).MoveTextEnd(shift: false);
    }

    // In the same frame, the key would also act on what the action opens: Enter would confirm the
    // question about overwriting, and Esc would close the pause menu.
    private void AfterKey(Action action)
    {
      if (!_isKeyPending && isActiveAndEnabled)
      {
        _isKeyPending = true;
        StartCoroutine(RunInNextFrame(action));
      }
    }

    private IEnumerator RunInNextFrame(Action action)
    {
      yield return null;
      _isKeyPending = false;
      action();
    }
  }
}
