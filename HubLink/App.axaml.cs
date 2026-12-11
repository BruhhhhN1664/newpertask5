using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using HubLink.Services;
using HubLink.ViewModels;
using HubLink.Views;

namespace HubLink;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Composition root: the only place that wires concrete classes together.
            var settings = HubLinkSettings.Load();
            var http = new HttpClient { Timeout = Timeout.InfiniteTimeSpan }; // timeout handled per request
            IShipmentService shipmentService = new ShipmentService(http, settings);
            ICsvExporter csvExporter = new CsvExporter();

            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(shipmentService, csvExporter, settings)
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
