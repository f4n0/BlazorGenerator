using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T>
{
  private bool _ctrlPressed;
  private ElementReference _gridContainer;
  private DotNetObjectReference<ListDataGrid<T>>? _shiftSelection;
  private bool? _selectAll = false;
  private T? _anchorItem;
  private List<T>? _rangeOrder;
  private HashSet<T> _selectedValues = [];
  private List<T> _selectedSnapshot = [];

  private string GetRowClass(T item) => _selectedValues.Contains(item)
    ? $"datagrid-item-{GetRowId(item)} datagrid-selected"
    : $"datagrid-item-{GetRowId(item)}";

  private void ResetRange()
  {
    _anchorItem = null;
    _rangeOrder = null;
  }

  private List<T> GetRangeOrder()
  {
    if (_grid is not { SortColumns.Count: > 0 } grid) return FilteredItems;
    return _rangeOrder ??= new GridItemsProviderRequest<T> { SortColumns = grid.SortColumns }
      .ApplySorting(FilteredData).ToList();
  }

  private void ClearSelection()
  {
    var hadSelection = Selected.Count > 0;
    Selected.Clear();
    _anchorItem = null;
    _selectedValues.Clear();
    _selectedSnapshot = [];
    _selectAll = false;
    if (hadSelection) _palettePage?.NotifyGridPaletteChanged();
  }

  private void RefreshSelectionSnapshot()
  {
    _selectedValues = Selected.ToHashSet();
    var visible = FilteredItems;
    _selectedSnapshot = _selectedValues.Count == 0 ? [] : visible.Where(_selectedValues.Contains).ToList();
    _selectAll = _selectedSnapshot.Count == 0 ? false : _selectedSnapshot.Count == visible.Count ? true : null;
  }

  private async Task HandleSelectionChange((T Item, bool Selected) args)
  {
    if (args.Selected)
    {
      if (_selectedValues.Add(args.Item)) Selected.Add(args.Item);
    }
    else
    {
      // The Fluent grid can deselect a row when a filter removes it from view.
      if (!FilteredItems.Contains(args.Item)) return;
      Selected.Remove(args.Item);
    }

    await NotifySelectionChangedAsync();
  }

  private async Task HandleSelectAllChanged(bool? selectAll)
  {
    if (selectAll == true)
    {
      foreach (var item in FilteredItems)
        if (_selectedValues.Add(item)) Selected.Add(item);
    }
    else
    {
      var visible = FilteredItems.ToHashSet();
      for (var index = Selected.Count - 1; index >= 0; index--)
        if (visible.Contains(Selected[index])) Selected.RemoveAt(index);
    }

    await NotifySelectionChangedAsync();
  }

  private async Task HandleCellClick(FluentDataGridCell<T> cell)
  {
    if (cell.Column is SelectColumn<T> || cell.Column?.Class == "datagrid-actions-column" || cell.Item is not { } item) return;

    if (_ctrlPressed)
    {
      if (_selectedValues.Add(item)) Selected.Add(item);
      else Selected.Remove(item);
      _anchorItem = item;
    }
    else
    {
      Selected.Clear();
      Selected.Add(item);
      _anchorItem = item;
    }

    await NotifySelectionChangedAsync();
  }

  private async Task RegisterShiftSelectionAsync()
  {
    _shiftSelection = DotNetObjectReference.Create(this);
    try { await JSRuntime!.InvokeVoidAsync("blazorEngineRegisterGridShift", _gridContainer, _shiftSelection); }
    catch (JSDisconnectedException) { }
  }

  [JSInvokable]
  public Task SelectGridRangeAsync(string rowId) => InvokeAsync(async () =>
  {
    var visible = GetRangeOrder();
    var end = visible.FindIndex(row => _rowIds.TryGetValue(row, out var id) && id == rowId);
    if (end < 0) return;

    var start = _anchorItem is { } anchor ? visible.IndexOf(anchor) : -1;
    if (start < 0)
    {
      start = end;
      _anchorItem = visible[end];
    }

    Selected.Clear();
    for (var i = Math.Min(start, end); i <= Math.Max(start, end); i++) Selected.Add(visible[i]);
    await NotifySelectionChangedAsync();
    StateHasChanged();
  });

  private Task NotifySelectionChangedAsync()
  {
    RefreshSelectionSnapshot();
    _palettePage?.NotifyGridPaletteChanged();
    return SelectedChanged.InvokeAsync(Selected);
  }
}
