using System.Text.RegularExpressions;
using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T>
{
  private List<T>? _filteredItems;
  private IQueryable<T>? _filteredData;
  private string? _searchValue;
  private FluentTextInput? SearchBarRef { get; set; }
  private Dictionary<string, string> FieldFilters { get; } = [];

  private bool HasFilters => !string.IsNullOrWhiteSpace(_searchValue) || FieldFilters.Count > 0;
  private List<T> FilteredItems => _filteredItems ??= FilterData();
  private IQueryable<T> FilteredData => _filteredData ??= FilteredItems.AsQueryable();

  private void InvalidateFilterCache()
  {
    ResetRange();
    _filteredItems = null;
    _filteredData = null;
  }

  private void HandleFilter(string? value, string field)
  {
    if (string.IsNullOrWhiteSpace(value)) FieldFilters.Remove(field);
    else FieldFilters[field] = value;

    FiltersChanged();
  }

  private async Task ClearFiltersAsync()
  {
    _searchValue = string.Empty;
    FieldFilters.Clear();
    FiltersChanged();
    await FocusSearchAsync();
  }

  private void FiltersChanged()
  {
    InvalidateFilterCache();
    RefreshSelectionSnapshot();
    if (Selected.Count == 1) _palettePage?.NotifyGridPaletteChanged();
  }

  private List<T> FilterData()
  {
    if (Data is null) return [];
    IEnumerable<T> rows = Data;
    var search = _searchValue;

    if (!string.IsNullOrWhiteSpace(search))
    {
      var fields = VisibleFields.Where(CanFilter).ToArray();
      if (search.Length >= 2 && search[0] == '/' && search[^1] == '/')
      {
        Regex pattern;
        try
        {
          pattern = new Regex(search[1..^1], RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
            TimeSpan.FromMilliseconds(50));
        }
        catch (ArgumentException) { return []; }

        rows = rows.Where(row => fields.Any(field => pattern.IsMatch(field.GetGridValue(row)?.ToString() ?? "")));
      }
      else
      {
        rows = rows.Where(row => fields.Any(field => Contains(field.GetGridValue(row), search)));
      }
    }

    foreach (var field in VisibleFields)
      if (CanFilter(field) && FieldFilters.TryGetValue(field.Name, out var filter))
        rows = rows.Where(row => Contains(field.GetGridValue(row), filter));

    try { return rows as List<T> ?? rows.ToList(); }
    catch (RegexMatchTimeoutException) { return []; }
  }

  private static bool CanFilter(Models.VisibleField<T> field) => !field.HasAsyncGetter || field.GridValue is not null;

  private static bool Contains(object? value, string filter) =>
    value?.ToString()?.Contains(filter, StringComparison.OrdinalIgnoreCase) == true;
}
