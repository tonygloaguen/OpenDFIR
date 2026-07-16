using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using OpenDFIR.App.ViewModels;

namespace OpenDFIR.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Closing += MainWindow_OnClosing;
    }

    private void MainWindow_OnClosing(
        object? sender,
        WindowClosingEventArgs e)
    {
        if (DataContext is not MainWindowViewModel
            {
                IsProviderRunning: true
            } viewModel)
        {
            return;
        }

        e.Cancel = true;
        viewModel.ReportCloseBlocked();
    }

    private async void SelectDataRoot_OnClick(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel)
        {
            return;
        }

        try
        {
            if (!StorageProvider.CanPickFolder)
            {
                viewModel.ReportDataRootSelectionError(
                    "Le sélecteur de dossier n'est pas disponible " +
                    "sur cette plateforme.");

                return;
            }

            var folders = await StorageProvider.OpenFolderPickerAsync(
                new FolderPickerOpenOptions
                {
                    Title =
                        "Choisir la destination des données OpenDFIR",
                    AllowMultiple = false
                });

            if (folders.Count == 0)
            {
                return;
            }

            string? selectedPath =
                folders[0].TryGetLocalPath();

            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                viewModel.ReportDataRootSelectionError(
                    "Le dossier sélectionné n'expose pas de chemin local.");

                return;
            }

            viewModel.TrySetDataRoot(selectedPath);
        }
        catch (Exception exception)
        {
            viewModel.ReportDataRootSelectionError(
                exception.Message);
        }
    }
}
