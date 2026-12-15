using System.Collections.ObjectModel;
using BlazorEngine.Actions;
using BlazorEngine.Models;
using Microsoft.AspNetCore.Components;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T>
{
  [Parameter] public required object Context { get; set; }

  [Parameter] public required List<VisibleField<T>> VisibleFields { get; set; }

  [Parameter] public IEnumerable<T>? Data { get; set; }

  [Parameter] public bool ShowButtons { get; set; }

  [Parameter] public PermissionSet? PermissionSet { get; set; }

  [Parameter] public IReadOnlyList<GridActionDefinition<T>> GridActions { get; set; } = [];
  [Parameter] public string? PaletteGroup { get; set; }

  [Parameter] public ObservableCollection<T> Selected { get; set; } = [];

  [Parameter] public EventCallback<ObservableCollection<T>> SelectedChanged { get; set; }

  [Parameter] public Func<Task>? RefreshData { get; set; }

  [Parameter] public virtual Type? EditFormType { get; set; }
  [Parameter] public GridEditOptions<T>? Editing { get; set; }

  [Parameter] public Action<T?>? OnSave { get; set; }

  [Parameter] public Action<T>? OnDiscard { get; set; }

  [Parameter] public Func<T>? OnNewItem { get; set; }

  [Parameter] public bool ShowExportToExcel { get; set; } = true;

  [Parameter] public bool UseVirtualization { get; set; }
}
