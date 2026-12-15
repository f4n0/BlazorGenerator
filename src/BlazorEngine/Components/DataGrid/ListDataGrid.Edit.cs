using BlazorEngine.Components.Base;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T>
{
  private bool _editing;
  private ElementReference _tableViewport;
  private string? _focusOnReturn;
  private string? _fallbackFocus;
  private string NewButtonId => $"{_gridId}-new";
  private string EditButtonId(T item) => $"{GetRowId(item)}-edit";

  private Task NewItem() => CanInsert && !_editing
    ? EditAsync(OnNewItem?.Invoke() ?? Activator.CreateInstance<T>(), isNew: true)
    : Task.CompletedTask;

  private async Task EditAsync(T item, bool isNew = false)
  {
    if (_editing || EditFormType is not { } pageType || !(isNew ? CanInsert : CanEdit)) return;

    _editing = true;
    var page = Context as BlazorEngineComponentBase;
    var token = page?.ComponentDetached ?? CancellationToken.None;
    var originalFocus = isNew ? NewButtonId : EditButtonId(item);
    var returnFocus = originalFocus;

    try
    {
      var editing = Editing;
      if (editing is null && !isNew)
      {
        // Keep existing edit forms working until their host supplies a draft factory.
        var result = await UIServices!.OpenPanel(pageType, item);
        if (!token.IsCancellationRequested) HandleSave(result);
        return;
      }

      var draft = isNew ? item : editing!.CreateDraft(item);
      if (draft is null || (!isNew && ReferenceEquals(draft, item)))
        throw new InvalidOperationException("The grid edit factory must return a detached record.");

      var saved = await UIServices!.OpenEditPanelAsync(pageType, draft, async () =>
      {
        if (editing?.SaveAsync is { } save) await save(isNew ? null : item, draft, token);
        else OnSave?.Invoke(draft);
      });

      if (saved && !token.IsCancellationRequested)
      {
        FiltersChanged();
        returnFocus = isNew ? NewButtonId : EditButtonId(draft);
        if (page is not null) await page.RequestRenderAsync();
      }
    }
    finally
    {
      _editing = false;
      if (!token.IsCancellationRequested)
      {
        _focusOnReturn = returnFocus;
        _fallbackFocus = originalFocus;
      }
    }
  }

  protected override async Task OnAfterRenderAsync(bool firstRender)
  {
    if (firstRender) await RegisterShiftSelectionAsync();
    if (_focusOnReturn is not { } target) return;
    _focusOnReturn = null;
    try { await JSRuntime!.InvokeVoidAsync("blazorEngineFocusGrid", target, _fallbackFocus, _tableViewport); }
    catch (JSDisconnectedException) { }
  }
}
