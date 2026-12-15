namespace BlazorEngine;

public class Captions
{
  private static Captions? _instance;
  public static Captions Instance => _instance ??= new Captions();

  public string Save { get; set; } = "Save";
  public string SaveChanges { get; set; } = "Save changes";
  public string Saving { get; set; } = "Saving…";
  public string SaveFailed { get; set; } = "Couldn't save the changes. Try again.";
  public string RequiredField { get; set; } = "Enter a value for {0}.";
  public string Refreshing { get; set; } = "Refreshing…";
  public string RefreshFailed { get; set; } = "Couldn't refresh. Try again.";
  public string Retry { get; set; } = "Retry";
  public string Exporting { get; set; } = "Exporting…";
  public string ExportFailed { get; set; } = "Couldn't export to Excel. Try again.";
  public string JumpToLatest { get; set; } = "Jump to latest";
  public string Discard { get; set; } = "Discard";
  public string Cancel { get; set; } = "Cancel";
  public string Search { get; set; } = "Search";
  public string FindAction { get; set; } = "Find action";
  public string SearchActions { get; set; } = "Search page actions";
  public string SearchOptions { get; set; } = "Search options";
  public string NoMatchingOptions { get; set; } = "No matches";
  public string PickerMoreResults { get; set; } = "Showing the first {0} matches. Type to narrow the results.";
  public string ClearFilters { get; set; } = "Clear filters";
  public string Loading { get; set; } = "Loading…";
  public string NoColumns { get; set; } = "No columns to display";
  public string NoRecords { get; set; } = "No records yet";
  public string NoMatches { get; set; } = "No matching records";
  public string ResultCount { get; set; } = "{0} results";
  public string SelectedCount { get; set; } = "{0} selected";
  public string Actions { get; set; } = "Actions";
  public string Records { get; set; } = "Records";
  public string FirstList { get; set; } = "First list";
  public string SecondList { get; set; } = "Second list";
  public string New { get; set; } = "New";
  public string Edit { get; set; } = "Edit";
  public string Delete { get; set; } = "Delete";
  public string Yes { get; set; } = "Yes";
  public string No { get; set; } = "No";
  public string LockUIMessage { get; set; } = "Another operation is currently running, please wait";
  public string NoLog { get; set; } = "No logs found";
  public string Home { get; set; } = "Home";
  public string FileInputMessage { get; set; } = "Drag files here you wish to upload, or";
  public string Browse { get; set; } = "Browse";
  public string NavigationBack { get; set; } = "Back";
  public string Navigation { get; set; } = "Navigation";
  public string Help { get; set; } = "Help";
  public string Log { get; set; } = "Log";
  public string ClearLog { get; set; } = "Clear Log";
  public string Close { get; set; } = "Close";
  public string MoreActions { get; set; } = "More actions";

  public string NotFound { get; set; } = "Not Found";
  public string NotFoundMessage { get; set; } = "Sorry, there's nothing at this address.";

  public string ErrorTitle { get; set; } = "Oh, An error occurred!";
  public string ErrorMessage { get; set; } = "Click refresh and start again!";
  public string ErrorMessagePersist { get; set; } = "The error persists? Click go to home page";
  public string ErrorCopyDetails { get; set; } = "copy details";
  public string ErrorRefresh { get; set; } = "Refresh Page";
  public string ErrorHomePage { get; set; } = "Home Page";

  public string ToggleDarkTheme { get; set; } = "Toggle Dark Theme";

  public string ExportExcel { get; set; } = "Export to Excel";
}
