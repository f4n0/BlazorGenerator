using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T>
{
  private bool _ctrlPressed;
  private bool _shiftPressed;
  private bool? _selectAll = false;
  private T? _anchorItem;
  private HashSet<T> _selectedValues = [];
  private List<T> _selectedSnapshot = [];

  private string? GetRowClass(T item) => _selectedValues.Contains(item) ? "datagrid-selected" : null;

  private void ClearSelection()
  {
    Selected.Clear();
    _anchorItem = null;
    _selectedValues.Clear();
    _selectedSnapshot = [];
    _selectAll = false;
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
    else if (_shiftPressed && _anchorItem is { } anchor)
    {
      var visible = FilteredItems;
      var start = visible.IndexOf(anchor);
      var end = visible.IndexOf(item);
      if (start >= 0 && end >= 0)
      {
        Selected.Clear();
        for (var i = Math.Min(start, end); i <= Math.Max(start, end); i++) Selected.Add(visible[i]);
      }
    }
    else
    {
      Selected.Clear();
      Selected.Add(item);
      _anchorItem = item;
    }

    await NotifySelectionChangedAsync();
  }

  private Task NotifySelectionChangedAsync()
  {
    RefreshSelectionSnapshot();
    return SelectedChanged.InvokeAsync(Selected);
  }
}
