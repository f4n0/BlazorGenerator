using BlazorEngine.Actions;
using System.Runtime.CompilerServices;
using BlazorEngine.Components.Base;
using BlazorEngine.Models;
using BlazorEngine.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components.Icons.Regular;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;
using Microsoft.JSInterop;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T> : IDisposable, IAsyncDisposable where T : class
{
  private static readonly KeyCode[] SearchKeyCodes =
  {
    KeyCode.Function3,
    KeyCode.KeyF,
    KeyCode.Ctrl,
    KeyCode.Shift
  };

  private static readonly KeyCode[] PreventDefaultKeyCodes =
  {
    KeyCode.Function3,
    KeyCode.Ctrl,
    KeyCode.Shift
  };

  private static readonly Icon MoreVerticalIcon = new Size16.MoreVertical();
  private static readonly Icon EditIcon = new Size16.Edit();
  private static readonly Icon DeleteIcon = new Size16.Delete();
  private static readonly Icon AddIcon = new Size16.Add();
  private static readonly Icon ExportIcon = new Size20.DocumentTableArrowRight();
  private static readonly Icon SearchIcon = new Size16.Search();

  private readonly string _gridId = Identifier.NewId();
  private readonly ConditionalWeakTable<T, string> _rowIds = new();
  private T? _activeRow;
  private string? _rowMenuTrigger;
  private bool _exporting;
  private IEnumerable<T>? _lastDataParameter;
  private List<VisibleField<T>>? _lastFields;

  private bool CanEdit => ShowButtons && PermissionSet?.Modify == true && EditFormType is not null;
  private bool CanInsert => ShowButtons && PermissionSet?.Insert == true && EditFormType is not null;
  private bool CanDelete => ShowButtons && PermissionSet?.Delete == true;

  private string GetRowId(T item)
  {
    return _rowIds.GetValue(item, _ => Identifier.NewId());
  }

  protected override void OnParametersSet()
  {
    var fieldsChanged = !ReferenceEquals(_lastFields, VisibleFields);
    var dataChanged = !ReferenceEquals(_lastDataParameter, Data);
    if (_lastFields is not null && dataChanged)
    {
      ClearSelection();
      _activeRow = null;
      _rowMenuTrigger = null;
    }

    if (fieldsChanged && FieldFilters.Count > 0)
      foreach (var name in FieldFilters.Keys.Where(name => !VisibleFields.Any(field => field.Name == name && CanFilter(field))).ToArray())
        FieldFilters.Remove(name);

    if (dataChanged || fieldsChanged) InvalidateFilterCache();
    if (dataChanged || fieldsChanged || !_selectedValues.SetEquals(Selected)) RefreshSelectionSnapshot();
    _lastDataParameter = Data;
    _lastFields = VisibleFields;
    base.OnParametersSet();
  }

  private async Task EditAsync(T context)
  {
    T? res;
    if (EditFormType != null)
    {
      res = await UIServices!.OpenPanel(EditFormType, context);
      HandleSave(res);
    }
  }

  protected void HandleSave(T? data)
  {
    OnSave?.Invoke(data);
    FiltersChanged();
  }

  protected void HandleDelete(T data)
  {
    OnDiscard?.Invoke(data);
    FiltersChanged();
  }

  protected async Task NewItem()
  {
    var item = OnNewItem?.Invoke();
    item ??= Activator.CreateInstance<T>();
    await EditAsync(item);
  }

  private async Task ExportToExcel()
  {
    if (_exporting || Data is null) return;
    _exporting = true;
    try
    {
      var dataToExport = Selected.Count > 0 ? Selected : Data;
      using var streamRef = new DotNetStreamReference(ExcelUtilities.ExportToExcel(dataToExport, VisibleFields));
      await JSRuntime!.InvokeVoidAsync("downloadFileFromStream",
        (Context as BlazorEngineComponentBase)?.ComponentDetached ?? CancellationToken.None,
        $"{(Context as BlazorEngineComponentBase)?.Title ?? "Export"}.xlsx", streamRef);
    }
    catch (Exception)
    {
      await UIServices!.ShowErrorAsync("Something went wrong while exporting to Excel. Please try again.");
    }
    finally { _exporting = false; }
  }

  private async Task OnKeyDownAsync(FluentKeyCodeEventArgs args)
  {
    if (args.Key == KeyCode.Ctrl)
    {
      _ctrlPressed = true;
      return;
    }

    if (args.Key == KeyCode.Shift)
    {
      _shiftPressed = true;
      return;
    }

    if (args.Key == KeyCode.Function3 || (args.Key == KeyCode.KeyF && (args.CtrlKey || _ctrlPressed)))
      await FocusSearchAsync();
  }

  private void OnKeyUpAsync(FluentKeyCodeEventArgs args)
  {
    if (args.Key == KeyCode.Ctrl) _ctrlPressed = false;
    if (args.Key == KeyCode.Shift) _shiftPressed = false;
  }


  private async Task FocusSearchAsync()
  {
    if (SearchBarRef?.Element is not { } searchElement)
      return;

    try
    {
      await searchElement.FocusAsync();
    }
    catch
    {
      // ignored
    }
  }

  private async Task HandleRowDoubleClick(FluentDataGridRow<T> row)
  {
    if (row.Item != null && CanEdit) await EditAsync(row.Item);
  }

  private void OpenRowMenu(T row)
  {
    var trigger = GetRowId(row);
    if (_rowMenuTrigger == trigger) return; // FluentMenu handles its current trigger.
    _activeRow = row;
    _rowMenuTrigger = trigger;
  }

  private void OnRowMenuOpenedChanged(string trigger, bool opened)
  {
    if (!opened && _rowMenuTrigger == trigger) _rowMenuTrigger = null;
  }

  private Task InvokeGridAction(GridActionDefinition<T> action) =>
    _activeRow is { } row ? action.ExecuteAsync(row) : Task.CompletedTask;

  internal void Refresh()
  {
    ClearSelection();
    InvalidateFilterCache();
    InvokeAsync(() =>
    {
      RefreshSelectionSnapshot();
      StateHasChanged();
    });
  }

  public void Dispose()
  {
    GC.SuppressFinalize(this);
  }

  public ValueTask DisposeAsync()
  {
    GC.SuppressFinalize(this);
    return ValueTask.CompletedTask;
  }

}
