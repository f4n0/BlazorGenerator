using BlazorEngine.Actions;
using BlazorEngine.Components.Base;
using BlazorEngine.Components.PageAction;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T> : IGridPaletteSource
{
  private BlazorEngineComponentBase? _palettePage;
  private (bool Insert, bool Edit, bool Delete) _palettePermissions;

  int IGridPaletteSource.SelectedCount => Selected.Count;

  IEnumerable<PageActionDefinition> IGridPaletteSource.GetPaletteActions()
  {
    var captions = Captions.Instance;
    var group = PaletteGroup ?? captions.Records;
    if (CanInsert && !_editing) yield return new(captions.New, NewFromPaletteAsync, group, AddIcon);

    if (GetPaletteRow() is null) yield break;
    if (CanEdit) yield return new(captions.Edit, EditFromPaletteAsync, group, EditIcon);
    if (CanDelete) yield return new(captions.Delete, DeleteFromPaletteAsync, group, DeleteIcon);
  }

  private T? GetPaletteRow()
  {
    if (_editing || Selected.Count != 1 || _palettePage?.GridPaletteSelectionCount != 1) return null;
    var row = Selected[0];
    return !_busyRows.Contains(row) && FilteredItems.Contains(row) ? row : null;
  }

  private Task NewFromPaletteAsync() => RunPaletteEditorAsync(NewItem);

  private Task EditFromPaletteAsync() => GetPaletteRow() is { } row && CanEdit
    ? RunPaletteEditorAsync(() => EditAsync(row))
    : Task.CompletedTask;

  private async Task RunPaletteEditorAsync(Func<Task> edit)
  {
    try { await edit(); }
    finally { StateHasChanged(); }
  }

  private async Task DeleteFromPaletteAsync()
  {
    if (!CanDelete || GetPaletteRow() is not { } row) return;
    HandleDelete(row);
    if (_palettePage is { } page) await page.RequestRenderAsync();
    StateHasChanged();
  }

  private void UpdatePaletteRegistration()
  {
    var permissions = (CanInsert, CanEdit, CanDelete);
    var page = Context as BlazorEngineComponentBase;
    if (!ReferenceEquals(page, _palettePage))
    {
      _palettePage?.UnregisterGridPalette(this);
      _palettePage = page;
      page?.RegisterGridPalette(this);
    }
    else if (permissions != _palettePermissions)
    {
      _palettePage?.NotifyGridPaletteChanged();
    }
    _palettePermissions = permissions;
  }
}
