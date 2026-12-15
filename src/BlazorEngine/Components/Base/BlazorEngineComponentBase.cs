using BlazorEngine.Actions;
using Microsoft.Extensions.Logging;
using Microsoft.FluentUI.AspNetCore.Components;

namespace BlazorEngine.Components.Base;

public partial class BlazorEngineComponentBase : IAsyncDisposable, IDisposable
{
  private CancellationTokenSource? _cancellationTokenSource;
  private Func<FluentKeyCodeEventArgs, Task>? _keyDownHandler;
  private bool _keyDownRegistered;
  private bool _dataLoaded;
  private bool _fieldsLoaded;

  protected virtual bool UsesPageLifecycle => false;
  internal bool IsPageLoading => UsesPageLifecycle && !(_dataLoaded && _fieldsLoaded);
  internal bool IsRefreshing { get; private set; }
  internal bool RefreshFailed { get; private set; }
  internal int DataRevision { get; private set; }
  public virtual string Title => GetType().Name;

  protected virtual IReadOnlyList<PageActionDefinition> CreatePageActions() => [];

  public virtual bool ShowButtons { get; set; } = true;
  public virtual bool ShowActions { get; set; } = true;
  public CancellationToken ComponentDetached => (_cancellationTokenSource ??= new CancellationTokenSource()).Token;


  public async ValueTask DisposeAsync()
  {
    await InternalDisposeAsync();
    GC.SuppressFinalize(this);
  }

  public void Dispose()
  {
    InternalDispose();
  }


  protected virtual async Task LoadVisibleFields()
  {
    await Task.CompletedTask;
  }

  protected virtual async Task LoadData()
  {
    await Task.CompletedTask;
  }

  protected override async Task OnParametersSetAsync()
  {
    if (UsesPageLifecycle)
    {
      await LoadVisibleFields();
      _fieldsLoaded = true;
      if (!_keyDownRegistered)
      {
        _keyDownHandler ??= OnKeyDownAsync;
        UIServices.KeyCodeService.RegisterListener(_keyDownHandler);
        _keyDownRegistered = true;
      }
    }

    await base.OnParametersSetAsync();
  }

  protected override async Task OnInitializedAsync()
  {
    if (UsesPageLifecycle)
    {
      await LoadData();
      _dataLoaded = true;
    }
    await base.OnInitializedAsync();
  }

  /// <summary>Reloads the page without replacing it with a loading screen.</summary>
  protected Task RefreshPageAsync() => InvokeAsync(async () =>
  {
    if (IsRefreshing || IsPageLoading) return;
    IsRefreshing = true;
    RefreshFailed = false;
    StateHasChanged();

    var token = ComponentDetached;
    try
    {
      await LoadData();
      DataRevision++;
    }
    catch (OperationCanceledException) when (token.IsCancellationRequested) { }
    catch (Exception exception)
    {
      Logger.LogError(exception, "Unable to refresh {PageTitle}.", Title);
      RefreshFailed = true;
    }
    finally
    {
      IsRefreshing = false;
      if (!token.IsCancellationRequested) StateHasChanged();
    }
  });

  internal Task RetryRefreshAsync() => RefreshPageAsync();
  internal Task RequestRenderAsync() => InvokeAsync(StateHasChanged);

  private async Task OnKeyDownAsync(FluentKeyCodeEventArgs args)
  {
    if (args.Key == KeyCode.Function5) await RefreshPageAsync();
  }


  public virtual ValueTask InternalDisposeAsync()
  {
    if (_cancellationTokenSource != null)
    {
      _cancellationTokenSource.Cancel(false);
      _cancellationTokenSource.Dispose();
      _cancellationTokenSource = null;
    }

    if (_keyDownHandler != null && _keyDownRegistered)
    {
      UIServices.KeyCodeService.UnregisterListener(_keyDownHandler);
      _keyDownHandler = null;
      _keyDownRegistered = false;
    }

    GC.SuppressFinalize(this);
    return ValueTask.CompletedTask;
  }

  public virtual void InternalDispose()
  {
    if (_cancellationTokenSource != null)
    {
      _cancellationTokenSource.Cancel();
      _cancellationTokenSource.Dispose();
      _cancellationTokenSource = null;
    }

    if (_keyDownHandler != null && _keyDownRegistered)
    {
      UIServices.KeyCodeService.UnregisterListener(_keyDownHandler);
      _keyDownHandler = null;
      _keyDownRegistered = false;
    }

    GC.SuppressFinalize(this);
  }
}
