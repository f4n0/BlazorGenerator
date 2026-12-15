namespace BlazorEngine.Models;

/// <summary>Enables draft-based editing for an existing grid row.</summary>
public sealed class GridEditOptions<T>(Func<T, T> createDraft) where T : class
{
  /// <summary>Creates a detached copy, including any nested values the editor can change.</summary>
  public Func<T, T> CreateDraft { get; } = createDraft;

  /// <summary>Saves the draft. The original is null for a new row. Defaults to the page's OnSave hook.</summary>
  public Func<T?, T, CancellationToken, Task>? SaveAsync { get; init; }
}
