using BlazorEngine.Components.Base;
using BlazorEngine.Fields;
using BlazorEngine.Components.Card;
using BlazorEngine.Components.Modals;
using BlazorEngine.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Layouts;

public partial class CardPage<T> : BlazorEngineComponentBase, IPageEditValidator
{
  protected override bool UsesPageLifecycle => true;
  protected virtual Task ConfigureFields(FieldListBuilder<T> fields) => Task.CompletedTask;

  protected override async Task LoadVisibleFields()
  {
    var fields = new FieldListBuilder<T>();
    await ConfigureFields(fields);
    VisibleFields = fields.Build();
  }

  private PermissionSet permissionSet = new();
  public virtual int GridSize => 6;

  public List<VisibleField<T>> VisibleFields { get; set; } = [];

  private CardFields<T>? Card { get; set; }
  private string? _invalidField;
  private string? _fieldError;

  [Parameter] public required T Content { get; set; }

  [CascadingParameter] public IDialogInstance? DialogInstance { get; set; }
  [CascadingParameter(Name = "BlazorEngineDraftEdit")] private bool IsDraftEditor { get; set; }

  public virtual void OnSave(T entity)
  {
  }

  public virtual void OnDelete(T entity)
  {
  }

  /// <summary>Returns a validation message, or null when the draft can be saved.</summary>
  protected virtual Task<string?> ValidateEditAsync() => Task.FromResult<string?>(null);

  async Task<(bool Valid, string? Message)> IPageEditValidator.ValidateAsync()
  {
    var hadError = _invalidField is not null;
    _invalidField = null;
    _fieldError = null;
    foreach (var field in VisibleFields)
    {
      if (!field.Required || field.ReadOnly || field.Get is null) continue;
      var value = await field.InternalGetAsync(Content);
      if (value is null || value is string text && string.IsNullOrWhiteSpace(text))
      {
        _invalidField = field.Name;
        _fieldError = string.Format(Captions.Instance.RequiredField, field.Caption);
        StateHasChanged();
        return (false, null);
      }
    }

    if (hadError) StateHasChanged();
    var message = await ValidateEditAsync();
    return (string.IsNullOrWhiteSpace(message), message);
  }

  protected override async Task OnInitializedAsync()
  {
    permissionSet = await Security.GetPermissionSet(GetType());
    await base.OnInitializedAsync();
  }

  public override void InternalDispose()
  {
    GC.SuppressFinalize(this);
    base.InternalDispose();
  }

  public override ValueTask InternalDisposeAsync()
  {
    GC.SuppressFinalize(this);
    return base.InternalDisposeAsync();
  }

  public void Refresh()
  {
    if (Card != null)
    {
      Card.Data = Content;
      Card.VisibleFields = VisibleFields;
      Card.Refresh();
    }
  }
}
