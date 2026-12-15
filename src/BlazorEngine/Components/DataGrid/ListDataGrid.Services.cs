using BlazorEngine.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace BlazorEngine.Components.DataGrid;

public partial class ListDataGrid<T>
{
  [Inject] public UIServices? UIServices { get; set; }

  [Inject] private IJSRuntime? JSRuntime { get; set; }
  [Inject] private ILogger<ListDataGrid<T>> Logger { get; set; } = default!;
}
