using BlazorEngine.Models;
using BlazorEngine.Components.Pickers;
using BlazorEngine.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components.Extensions;
using Microsoft.FluentUI.AspNetCore.Components.Icons.Regular;
using Microsoft.FluentUI.AspNetCore.Components.Utilities;

namespace BlazorEngine.Components.Field;

public partial class FormField<T>
{
  private static readonly Icon DrillDownIcon = new Size16.MoreHorizontal();
  private static readonly Icon LookupIcon = new Size16.ChevronDown();
  private readonly Dictionary<string, object> _commonAttributes = [];
  private readonly string _id = Identifier.NewId();

  private Dictionary<Type, RenderFragment>? _typeSwitch;
  private object? _currentValue;
  private bool _isValueLoading;
  private int _currentValueVersion;
  private VisibleField<T>? _currentValueField;
  private T? _currentValueData;

  private FluentMenu? _lookupMenu;
  private bool _lookupOpen;
  private PickerOption<object>[]? _lookupOptions;

  [Parameter] public required VisibleField<T> Field { get; set; }
  [Parameter] public required T Data { get; set; }

  [Parameter] public bool ShowLabel { get; set; } = true;

  [Parameter] public bool IsTableCell { get; set; }
  [Parameter] public string? ErrorMessage { get; set; }

  private bool EffectiveShowLabel => ShowLabel && Field.FieldType != typeof(Action);
  private bool ShowReadOnlyValue => Field.ReadOnly && !Field.IsPassword && Field.FieldType != typeof(Action)
                                   && Field.OnDrillDown is null && (Field.OnLookup is null || Field.UsesSearchableLookup);

  private Dictionary<Type, RenderFragment> TypeSwitch => _typeSwitch ??= new Dictionary<Type, RenderFragment>
  {
    { typeof(bool), BoolField },
    { typeof(short), ShortField },
    { typeof(ushort), UShortField },
    { typeof(int), IntField },
    { typeof(uint), UIntField },
    { typeof(long), LongField },
    { typeof(ulong), UlongField },
    { typeof(float), FloatField },
    { typeof(double), DoubleField },
    { typeof(decimal), DecimalField },
    { typeof(string), TextField },
    { typeof(DateTime), DateTimeField },
    { typeof(Icon), IconField },
    { typeof(Type), IconField },
    { typeof(Action), ActionField }
  };

  private object? CurrentValue => Field.Get == null ? Field.InternalGet(Data) : _currentValue;

  private static Icon? GetIcon(object? value) =>
    value as Icon ?? (value is Type iconType ? iconType.ToFluentIcon() : null);

  private void SetFieldValue(object? value)
  {
    Field.InternalSet(Data, value);

    if (Field.Get != null)
    {
      // A custom setter may transform a lookup key before storing it in the model.
      var version = ++_currentValueVersion;
      var currentValue = Field.InternalGetAsync(Data);
      if (currentValue.IsCompletedSuccessfully)
      {
        _currentValue = currentValue.Result;
        _isValueLoading = false;
      }
      else
      {
        _isValueLoading = true;
        _ = LoadCurrentValueAsync(version, currentValue);
      }
    }
  }

  private Task GenericOnClick()
  {
    return Field.OnLookup != null && _lookupMenu != null && !_lookupOpen
      ? _lookupMenu.OpenMenuAsync(_id)
      : Task.CompletedTask;
  }

  private void OpenSearchableLookup()
  {
    if (Field.ReadOnly || _lookupOptions is not null) return;
    _lookupOptions = Field.OnLookup?.Invoke(Data)?.Select(option => new PickerOption<object>(option.Key, option.Value))
      .ToArray() ?? [];
  }

  private void CloseSearchableLookup(PickerOption<object>? choice)
  {
    _lookupOptions = null;
    if (choice is not null && !Field.ReadOnly) SetFieldValue(choice.Value);
  }

  private RenderFragment NumberField<TNumber>(Func<object?, TNumber> convert) => builder =>
  {
    builder.OpenComponent<FluentNumberInput<TNumber>>(0);
    builder.AddMultipleAttributes(1, _commonAttributes);
    builder.AddAttribute(2, nameof(FluentNumberInput<TNumber>.Value), convert(CurrentValue));
    builder.AddAttribute(3, nameof(FluentNumberInput<TNumber>.ValueChanged),
      EventCallback.Factory.Create<TNumber>(this, value => SetFieldValue(value)));
    builder.AddAttribute(4, nameof(FluentNumberInput<TNumber>.Appearance), TextInputAppearance.FilledDarker);
    builder.AddAttribute(5, nameof(FluentNumberInput<TNumber>.Placeholder), Field.PlaceHolder);
    builder.AddAttribute(6, nameof(FluentNumberInput<TNumber>.Immediate), Field.Immediate);
    builder.AddAttribute(7, nameof(FluentNumberInput<TNumber>.EndTemplate), DrillDownOrLookup());
    builder.CloseComponent();
  };

  protected override Task OnParametersSetAsync()
  {
    if (IsTableCell) return Task.CompletedTask;
    if (!ReferenceEquals(_currentValueField, Field) || !EqualityComparer<T>.Default.Equals(_currentValueData, Data))
      _lookupOptions = null;

    var className = "form-field-control";
    var styles = "width: 100%; min-width: 0; max-width: 100%; margin: 0;";
    var color = Field.Color?.Invoke(Data);
    if (color != null)
      styles += "color: " + color.ToAttributeValue() + ";";
    styles += Field.CssStyle;
    className += $" {Field.CssClass}";

    _commonAttributes.Clear();
    _commonAttributes["Id"] = _id;
    _commonAttributes["Label"] = string.Empty;
    if (LabelContent is { } labelContent) _commonAttributes["LabelTemplate"] = labelContent;
    _commonAttributes["LabelPosition"] = LabelPosition.Before;
    _commonAttributes["LabelWidth"] = "20%";
    _commonAttributes["Required"] = Field.Required;
    _commonAttributes["AriaLabel"] = Field.Caption;
    _commonAttributes["ReadOnly"] = Field.ReadOnly || Field.OnLookup != null;
    if (ErrorMessage is not null)
    {
      _commonAttributes["aria-invalid"] = "true";
      _commonAttributes["aria-describedby"] = $"{_id}-error";
    }
    _commonAttributes["style"] = styles;
    _commonAttributes["class"] = className;

    if (Field.Get != null)
    {
      if (EqualityComparer<VisibleField<T>>.Default.Equals(_currentValueField, Field) &&
          EqualityComparer<T>.Default.Equals(_currentValueData, Data))
        return base.OnParametersSetAsync();

      _currentValueField = Field;
      _currentValueData = Data;
      _currentValue = null;
      _isValueLoading = false;
      var version = ++_currentValueVersion;
      var value = Field.Get(new VisibleFieldGetterArgs<T>
      {
        Field = Field,
        Data = Data
      });

      switch (value)
      {
        case ValueTask<object?> vt:
          if (vt.IsCompletedSuccessfully)
          {
            _currentValue = vt.Result;
            _isValueLoading = false;
          }
          else
          {
            _isValueLoading = true;
            _ = LoadCurrentValueAsync(version, vt);
          }
          break;
        case Task<object?> task:
          if (task.IsCompletedSuccessfully)
          {
            _currentValue = task.Result;
            _isValueLoading = false;
          }
          else
          {
            _isValueLoading = true;
            _ = LoadCurrentValueAsync(version, new ValueTask<object?>(task));
          }
          break;
        default:
          _currentValue = value;
          _isValueLoading = false;
          break;
      }
    }
    else
    {
      _currentValueVersion++;
      _currentValueField = Field;
      _currentValueData = Data;
      _isValueLoading = false;
    }

    return base.OnParametersSetAsync();
  }

  private async Task LoadCurrentValueAsync(int version, ValueTask<object?> valueTask)
  {
    try
    {
      var value = await valueTask;
      if (version == _currentValueVersion) _currentValue = value;
    }
    catch
    {
      if (version != _currentValueVersion)
        return;

      _currentValue = null;
    }
    finally
    {
      if (version == _currentValueVersion)
      {
        _isValueLoading = false;
        await InvokeAsync(StateHasChanged);
      }
    }
  }
}


