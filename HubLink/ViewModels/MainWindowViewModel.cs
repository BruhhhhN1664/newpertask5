using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubLink.Models;
using HubLink.Services;

namespace HubLink.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IShipmentService _shipmentService;
    private readonly ICsvExporter _csvExporter;
    private readonly HubLinkSettings _settings;

    private List<Shipment> _all = new();
    private DateTime? _lastSuccessLocal;

    public MainWindowViewModel(IShipmentService shipmentService, ICsvExporter csvExporter, HubLinkSettings settings)
    {
        _shipmentService = shipmentService;
        _csvExporter = csvExporter;
        _settings = settings;
    }

    // ---- Configuration shown in the header ----
    public string BranchCode => _settings.BranchCode;
    public string ServiceAddress => _settings.BuildRequestUriSafe();

    // ---- Data ----
    public ObservableCollection<Shipment> VisibleShipments { get; } = new();
    public IReadOnlyList<string> StatusOptions { get; } = ShipmentStatuses.FilterOptions;

    [ObservableProperty] private string _selectedStatus = ShipmentStatuses.All;

    // ---- Summary (always based on ALL retrieved shipments, not the filter) ----
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _pendingCount;
    [ObservableProperty] private int _inTransitCount;
    [ObservableProperty] private int _deliveredCount;
    [ObservableProperty] private int _exceptionCount;

    // ---- State ----
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private bool _isLoading;

    [ObservableProperty] private string _statusMessage = "Ready.";
    [ObservableProperty] private string _lastRetrievedText = "Not retrieved yet.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string? _errorMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SummaryTitle))]
    private bool _isStale;

    [ObservableProperty] private string _staleNotice = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEmptyMessage))]
    private string _emptyMessage = "";

    [ObservableProperty] private string _exportMessage = "";
    [ObservableProperty] private bool _exportIsError;

    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool HasEmptyMessage => !string.IsNullOrEmpty(EmptyMessage);
    public string SummaryTitle => IsStale
        ? "Summary (previously loaded data - latest refresh failed)"
        : "Summary of retrieved shipments";

    private bool _hasLoadedData;

    /// <summary>Supplied by the View: asks the user where to save and opens the file.</summary>
    public Func<string, Task<SaveTarget?>>? SaveTargetProvider { get; set; }

    partial void OnSelectedStatusChanged(string value) => ApplyFilter();

    // ---- Refresh / Retry ----
    private bool CanRefresh() => !IsLoading;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        ExportMessage = "";
        StatusMessage = "Retrieving shipments from the service...";

        try
        {
            var shipments = await _shipmentService.GetShipmentsAsync();

            _all = shipments.ToList();
            _hasLoadedData = true;
            _lastSuccessLocal = DateTime.Now;
            IsStale = false;
            StaleNotice = "";
            LastRetrievedText = $"Last successful retrieval: {_lastSuccessLocal:yyyy-MM-dd HH:mm:ss}";

            UpdateSummary();
            ApplyFilter();

            StatusMessage = _all.Count == 0
                ? "Retrieved successfully, but the service has no shipments for this branch."
                : $"Retrieved {_all.Count} shipment(s) successfully.";
        }
        catch (ShipmentApiException ex)
        {
            HandleFailure(ex.Message);
        }
        catch (Exception ex)
        {
            HandleFailure($"Unexpected error while retrieving shipments: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void HandleFailure(string message)
    {
        ErrorMessage = message;
        StatusMessage = "Refresh failed.";

        // Keep old data visible ONLY if clearly labelled as previously loaded.
        if (_hasLoadedData)
        {
            IsStale = true;
            StaleNotice = $"Showing PREVIOUSLY LOADED data from {_lastSuccessLocal:yyyy-MM-dd HH:mm:ss}. " +
                          "It was not updated by the failed refresh.";
        }
    }

    // ---- Filter + summary ----
    private void ApplyFilter()
    {
        VisibleShipments.Clear();
        var filtered = SelectedStatus == ShipmentStatuses.All
            ? _all
            : _all.Where(s => s.Status == SelectedStatus).ToList();
        foreach (var s in filtered) VisibleShipments.Add(s);

        if (!_hasLoadedData)
            EmptyMessage = "";
        else if (_all.Count == 0)
            EmptyMessage = $"No shipments were returned for branch {BranchCode}. This is a successful, empty result - not an error.";
        else if (VisibleShipments.Count == 0)
            EmptyMessage = $"No retrieved shipments have the status \"{SelectedStatus}\".";
        else
            EmptyMessage = "";
    }

    private void UpdateSummary()
    {
        TotalCount = _all.Count;
        PendingCount = _all.Count(s => s.Status == ShipmentStatuses.Pending);
        InTransitCount = _all.Count(s => s.Status == ShipmentStatuses.InTransit);
        DeliveredCount = _all.Count(s => s.Status == ShipmentStatuses.Delivered);
        ExceptionCount = _all.Count(s => s.Status == ShipmentStatuses.Exception);
    }

    // ---- CSV export (exactly the currently displayed rows) ----
    private bool CanExport() => !IsLoading;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        ExportIsError = false;

        if (VisibleShipments.Count == 0)
        {
            ExportIsError = true;
            ExportMessage = "Nothing to export: there are no shipments currently displayed.";
            return;
        }

        if (SaveTargetProvider is null)
        {
            ExportIsError = true;
            ExportMessage = "Export is not available: no file location provider is configured.";
            return;
        }

        var snapshot = VisibleShipments.ToList();
        var suggested = $"HubLink_{BranchCode}_{SelectedStatus}_{DateTime.Now:yyyyMMdd_HHmmss}.csv";

        try
        {
            var target = await SaveTargetProvider(suggested);
            if (target is null)
            {
                ExportMessage = "Export cancelled.";
                return;
            }

            await using (target.Stream)
            {
                await _csvExporter.WriteAsync(target.Stream, snapshot);
            }

            ExportMessage = $"Exported {snapshot.Count} shipment(s) (filter: {SelectedStatus}) to {target.Name}.";
        }
        catch (Exception ex)
        {
            ExportIsError = true;
            ExportMessage = $"Export failed - no complete file was created. {ex.Message}";
        }
    }
}
