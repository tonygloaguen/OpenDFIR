using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using OpenDFIR.App.ViewModels;
using OpenDFIR.Contracts.Enums;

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

    private async void SelectProviderInput_OnClick(
        object? sender,
        RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel viewModel ||
            viewModel.SelectedExecutionProfile is not
                { } profile)
        {
            return;
        }

        try
        {
            string? selectedPath;

            if (profile.InputMode ==
                ProviderInputMode.File)
            {
                if (!StorageProvider.CanOpen)
                {
                    viewModel.ReportProviderInputSelectionError(
                        "Le sélecteur de fichier n'est pas disponible.");

                    return;
                }

                var files =
                    await StorageProvider.OpenFilePickerAsync(
                        new FilePickerOpenOptions
                        {
                            Title =
                                "Choisir le fichier à analyser",
                            AllowMultiple = false,
                            FileTypeFilter =
                                BuildFileTypeFilter(
                                    profile.AllowedExtensions)
                        });

                if (files.Count == 0)
                {
                    return;
                }

                selectedPath = files[0].TryGetLocalPath();
            }
            else
            {
                if (!StorageProvider.CanPickFolder)
                {
                    viewModel.ReportProviderInputSelectionError(
                        "Le sélecteur de dossier n'est pas disponible.");

                    return;
                }

                var folders =
                    await StorageProvider.OpenFolderPickerAsync(
                        new FolderPickerOpenOptions
                        {
                            Title =
                                "Choisir le dossier à analyser",
                            AllowMultiple = false
                        });

                if (folders.Count == 0)
                {
                    return;
                }

                selectedPath =
                    folders[0].TryGetLocalPath();
            }

            if (string.IsNullOrWhiteSpace(selectedPath))
            {
                viewModel.ReportProviderInputSelectionError(
                    "La source sélectionnée n'expose pas " +
                    "de chemin local.");

                return;
            }

            viewModel.TrySetProviderInputPath(selectedPath);
        }
        catch (Exception exception)
        {
            viewModel.ReportProviderInputSelectionError(
                exception.Message);
        }
    }

    private static IReadOnlyList<FilePickerFileType>?
        BuildFileTypeFilter(
            IReadOnlyList<string> allowedExtensions)
    {
        if (allowedExtensions.Count == 0)
        {
            return null;
        }

        string[] patterns = allowedExtensions
            .Select(extension =>
            {
                string trimmed = extension.Trim();

                if (trimmed.StartsWith("*.", StringComparison.Ordinal))
                {
                    return trimmed;
                }

                return trimmed.StartsWith(
                    ".",
                    StringComparison.Ordinal)
                    ? $"*{trimmed}"
                    : $"*.{trimmed}";
            })
            .ToArray();

        return
        [
            new FilePickerFileType("Fichiers compatibles")
            {
                Patterns = patterns
            }
        ];
    }
}
