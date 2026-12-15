using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Components.Pickers;

public sealed record PickerOption<T>(T Value, string Label, string? Group = null, Icon? Icon = null, bool Disabled = false);
