using Avalonia.Controls;
using Avalonia.Platform.Storage;
using HubLink.Services;
using HubLink.ViewModels;

namespace HubLink.Views;

/// <summary>
/// View code-behind: only UI plumbing (initial load trigger and the OS save-file dialog).
/// No HTTP, JSON or CSV logic lives here.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Opened += OnOpened;
    }

    private async void OnOpened(object? sender, EventArgs e)
    {
        if (DataContext is MainWindowViewModel vm)
        {
            vm.SaveTargetProvider = PickSaveTargetAsync;
            await vm.RefreshCommand.ExecuteAsync(null); // initial retrieval
        }
    }

    private async Task<SaveTarget?> PickSaveTargetAsync(string suggestedName)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export shipments to CSV",
            SuggestedFileName = suggestedName,
            DefaultExtension = "csv",
            ShowOverwritePrompt = true,
            FileTypeChoices = new[] { new FilePickerFileType("CSV file") { Patterns = new[] { "*.csv" } } }
        });

        if (file is null) return null;

        var stream = await file.OpenWriteAsync();
        if (stream.CanSeek && stream.CanWrite) stream.SetLength(0); // overwrite, never leave old bytes
        return new SaveTarget(stream, file.Name);
    }
}
