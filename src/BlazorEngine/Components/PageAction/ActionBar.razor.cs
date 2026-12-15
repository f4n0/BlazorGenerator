using BlazorEngine.Actions;
using BlazorEngine.Components.Base;
using BlazorEngine.Components.Pickers;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Components.PageAction;

public partial class ActionBar : IDisposable
{
  [Parameter] public IReadOnlyList<PageActionDefinition> PageActions { get; set; } = [];

  [Parameter] public required object Context { get; set; }
  [CascadingParameter] private IDialogInstance? Dialog { get; set; }

  public Dictionary<string, int> ActionGroups { get; set; } = [];

  public Dictionary<string, bool> PopOverBind { get; set; } = [];

  public bool OpenMore { get; set; }

  private List<ActionGroup> _overflowGroups = [];
  private readonly HashSet<(string Group, string Caption)> _busyActions = [];
  private bool _paletteOpen;
  private BlazorEngineComponentBase? _palettePage;
  private bool CanOpenPalette => Dialog is null && PaletteActions.Any();
  private IEnumerable<PageActionDefinition> PaletteActions => PageActions.Concat(_palettePage?.GetGridPaletteActions() ?? []);

  private PickerOption<PageActionDefinition>[] PaletteOptions => PaletteActions.Select(action =>
    new PickerOption<PageActionDefinition>(action, action.Caption,
      action.Group.Equals("default", StringComparison.OrdinalIgnoreCase) ? null : action.Group,
      action.Icon, IsBusy(action))).ToArray();

  protected override void OnParametersSet()
  {
    var page = Context as BlazorEngineComponentBase;
    if (!ReferenceEquals(_palettePage, page))
    {
      Dispose();
      _palettePage = page;
      if (_palettePage is not null) _palettePage.GridPaletteChanged += OnGridPaletteChanged;
      _paletteOpen = false;
    }
    if (!CanOpenPalette) _paletteOpen = false;

    PopulateDictionary();
    _overflowGroups = [];
    foreach (var group in PageActions.GroupBy(action => action.Group))
    {
      var actions = group.ToList();
      if (group.Key.Equals("default", StringComparison.OrdinalIgnoreCase))
        _overflowGroups.AddRange(actions.Select(action => new ActionGroup(group.Key, [action])));
      else
        _overflowGroups.Add(new ActionGroup(group.Key, actions));
    }
    base.OnParametersSet();
  }

  private sealed record ActionGroup(string Name, List<PageActionDefinition> Actions);

  private bool IsBusy(PageActionDefinition action) => _busyActions.Contains((action.Group, action.Caption));

  private async Task InvokeActionAsync(PageActionDefinition action)
  {
    var key = (action.Group, action.Caption);
    if (!_busyActions.Add(key)) return;
    try { await action.ExecuteAsync(); }
    finally { _busyActions.Remove(key); }
  }

  private Task InvokeOverflowActionAsync(PageActionDefinition action)
  {
    OpenMore = false;
    return InvokeActionAsync(action);
  }

  private void OpenPalette()
  {
    if (!CanOpenPalette) return;
    OpenMore = false;
    _paletteOpen = true;
  }

  private Task ClosePaletteAsync(PickerOption<PageActionDefinition>? choice)
  {
    _paletteOpen = false;
    return choice is not null && PaletteActions.Contains(choice.Value) ? InvokeActionAsync(choice.Value) : Task.CompletedTask;
  }

  private void OnGridPaletteChanged() => _ = InvokeAsync(() =>
  {
    if (!CanOpenPalette) _paletteOpen = false;
    StateHasChanged();
  });

  public void Dispose()
  {
    if (_palettePage is not null) _palettePage.GridPaletteChanged -= OnGridPaletteChanged;
  }

  private void PopulateDictionary()
  {
    ActionGroups = [];
    foreach (var item in PageActions)
      if (ActionGroups.TryGetValue(item.Group, out var value))
        ActionGroups[item.Group] = ++value;
      else
        ActionGroups.Add(item.Group, 1);
  }
}
