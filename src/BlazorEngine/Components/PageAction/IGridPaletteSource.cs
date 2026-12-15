using BlazorEngine.Actions;

namespace BlazorEngine.Components.PageAction;

internal interface IGridPaletteSource
{
  int SelectedCount { get; }
  IEnumerable<PageActionDefinition> GetPaletteActions();
}
