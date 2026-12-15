using BlazorEngine.Models;

namespace BlazorEngine.Components.Card;

public partial class CardFields<T>
{
  private ILookup<string, VisibleField<T>> _groupedFields = Enumerable.Empty<VisibleField<T>>().ToLookup(f => string.Empty);
  private string[] _groups = [];

  private bool ShowAdditional { get; set; }

  protected override void OnParametersSet()
  {
    _groupedFields = VisibleFields.ToLookup(f => f.Group ?? string.Empty);
    _groups = _groupedFields.Where(g => g.Key != string.Empty).Select(g => g.Key).ToArray();
    if (InvalidField is not null && VisibleFields.Any(field => field.Name == InvalidField && field.Additional))
      ShowAdditional = true;
    base.OnParametersSet();
  }

  protected void HandleSave(T data)
  {
    OnSave?.Invoke(data);
  }

  protected void HandleDiscard(T data)
  {
    OnDiscard?.Invoke(data);
  }

  protected void ShowAdditionalFields()
  {
    ShowAdditional = !ShowAdditional;
  }

  internal void Refresh()
  {
    InvokeAsync(() => StateHasChanged());
  }
}
