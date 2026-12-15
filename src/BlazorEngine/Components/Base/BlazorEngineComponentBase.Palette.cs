using BlazorEngine.Actions;
using BlazorEngine.Components.PageAction;

namespace BlazorEngine.Components.Base;

public partial class BlazorEngineComponentBase
{
  private readonly List<IGridPaletteSource> _paletteGrids = [];

  internal event Action? GridPaletteChanged;
  internal int GridPaletteSelectionCount => _paletteGrids.Sum(grid => grid.SelectedCount);

  internal IEnumerable<PageActionDefinition> GetGridPaletteActions() => _paletteGrids.SelectMany(grid => grid.GetPaletteActions());

  internal void RegisterGridPalette(IGridPaletteSource grid)
  {
    _paletteGrids.Add(grid);
    NotifyGridPaletteChanged();
  }

  internal void UnregisterGridPalette(IGridPaletteSource grid)
  {
    if (_paletteGrids.Remove(grid)) NotifyGridPaletteChanged();
  }

  internal void NotifyGridPaletteChanged() => GridPaletteChanged?.Invoke();
}
