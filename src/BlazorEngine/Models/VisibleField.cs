using System.Reflection;
using System.Globalization;
using BlazorEngine.Enum;
using BlazorEngine.Utils;
using Microsoft.AspNetCore.Components;
using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Models;

public class VisibleField<T>
{
  /// <summary>
  ///   The type of the original field. Used for correct cast
  /// </summary>
  public Type? FieldType { get; set; }

  /// <summary>
  ///   The unique name of the field
  /// </summary>
  public string Name { get; set; } = string.Empty;

  /// <summary>
  ///   The caption, this will be the name visible to the users
  /// </summary>
  public string Caption { get; set; } = null!;

  /// <summary>
  ///   The tooltip of the field, shown when the user hoover on the field
  /// </summary>
  public string? Tooltip { get; set; }

  /// <summary>
  ///   The placeholder text for the field
  /// </summary>
  public string? PlaceHolder { get; set; } = string.Empty;

  /// <summary>
  ///   The fields can be grouped based on this field, default is Empty (no group created)
  /// </summary>
  public string? Group { get; set; } = string.Empty;

  public bool Multiline { get; set; }
  public Action<VisibleFieldSetterArgs<T>>? Set { get; set; }
  public Action<VisibleFieldSetterArgs<T>>? OnChange { get; set; }
  public Func<VisibleFieldGetterArgs<T>, object?>? Get { get; set; }
  public Func<T, object?>? GridValue { get; set; }
  internal bool HasAsyncGetter { get; set; }
  public bool Immediate { get; set; } = false;
  public bool Additional { get; set; } = false;
  public TextInputType TextInputType { get; set; } = TextInputType.Text;
  public bool ReadOnly { get; set; }
  public Func<T, TextStyle>? TextStyle { get; set; }
  public Func<T, Color>? Color { get; set; }
  public bool Required { get; set; }
  public bool EnableSearch { get; set; } = false;
  public Func<T, string>? Href { get; set; }
  public Func<T, Dictionary<object, string>?>? OnLookup { get; set; }
  public Func<T, string?>? LookupLabel { get; set; }
  public string? DisplayFormat { get; set; }
  public Action<VisibleFieldDrillDownArgs<T>>? OnDrillDown { get; set; }

  public Func<T, VisibleField<T>, RenderFragment>? CustomContent { get; set; }
  public string CssStyle { get; set; } = string.Empty;
  public string CssClass { get; set; } = string.Empty;


  internal static VisibleField<T> NewField(string propertyName)
  {
    var prop = typeof(T).GetProperty(propertyName) ??
               throw new Exception("Cannot find property with name \"" + propertyName + "\"");

    return NewField(prop);
  }

  internal static VisibleField<T> NewField(PropertyInfo prop)
  {
    var getter = ReflectionUtilites.GetPropertyGetter<T>(prop);
    var setter = prop.SetMethod is null ? null : ReflectionUtilites.GetPropertySetter<T>(prop);

    var field = new VisibleField<T>
    {
      Name = prop.Name,
      FieldType = prop.PropertyType,
      Caption = ReflectionUtilites.GetCaption(prop),
      Get = args => getter(args.Data),
      ReadOnly = setter is null,
      Set = setter is null ? null : args => setter(args.Data, args.Value)
    };

    if (prop.PropertyType.IsGenericType && prop.PropertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
    {
#pragma warning disable CS8601 // Possible null reference assignment.
      field.FieldType = Nullable.GetUnderlyingType(prop.PropertyType);
#pragma warning restore CS8601 // Possible null reference assignment.
    }

    return field;
  }

  internal object? InternalGet(T data)
  {
    var value = GetValue(data);

    return value switch
    {
      ValueTask<object?> vt when vt.IsCompletedSuccessfully => vt.Result,
      Task<object?> task when task.IsCompletedSuccessfully => task.Result,
      ValueTask<object?> => null,
      Task<object?> => null,
      _ => value
    };
  }

  internal ValueTask<object?> InternalGetAsync(T data)
  {
    var value = GetValue(data);

    return value switch
    {
      ValueTask<object?> vt => vt,
      Task<object?> task => new ValueTask<object?>(task),
      _ => new ValueTask<object?>(value)
    };
  }

  internal object? GetGridValue(T data) => GridValue is { } get ? get(data) : HasAsyncGetter ? null : InternalGet(data);

  internal bool UsesSearchableLookup => OnLookup is not null && LookupLabel is not null;
  internal bool IsPassword => FieldType == typeof(string) && TextInputType == TextInputType.Password;

  internal bool IsNumeric => FieldType is { IsEnum: false } type && Type.GetTypeCode(type) is
    TypeCode.SByte or TypeCode.Byte or TypeCode.Int16 or TypeCode.UInt16 or TypeCode.Int32 or TypeCode.UInt32
    or TypeCode.Int64 or TypeCode.UInt64 or TypeCode.Single or TypeCode.Double or TypeCode.Decimal;

  internal string GetDisplayText(T data, object? value) => LookupLabel?.Invoke(data) ?? (value switch
  {
    null => "—",
    bool flag => flag ? Captions.Instance.Yes : Captions.Instance.No,
    System.Enum member when System.Enum.GetName(member.GetType(), member) is { } name => ReflectionUtilites.GetEnumCaption(member.GetType(), name),
    IFormattable formattable => formattable.ToString(DisplayFormat, CultureInfo.CurrentCulture),
    _ => value.ToString() ?? string.Empty
  });

  private object? GetValue(T data) => Get?.Invoke(new VisibleFieldGetterArgs<T> { Field = this, Data = data });

  internal void InternalChange(T data, string? value)
  {
    OnChange?.Invoke(new VisibleFieldSetterArgs<T>
    {
      Field = this,
      Data = data,
      Value = value
    });
  }

  internal void InternalSet(T data, object? value)
  {
    Set?.Invoke(new VisibleFieldSetterArgs<T>
    {
      Field = this,
      Data = data,
      Value = value
    });
  }

  internal void InternalDrillDown(T data)
  {
    OnDrillDown?.Invoke(new VisibleFieldDrillDownArgs<T>
    {
      Data = data,
      Field = this
    });
  }
}
