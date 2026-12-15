namespace BlazorEngine.Components.Modals;

internal interface IPageEditValidator
{
  Task<(bool Valid, string? Message)> ValidateAsync();
}
