using System.Collections.Specialized;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using MinecraftLauncher.ViewModels;

namespace MinecraftLauncher.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        DataContextChanged += (sender, args) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.RequestSelectFolderAsync = SelectFolderAsync;
                vm.RequestMinimizeWindow = () => WindowState = WindowState.Minimized;
                vm.RequestRestoreWindow = () => WindowState = WindowState.Normal;

                // Yeni log eklendiğinde konsolu en aşağı kaydır
                vm.GameLogs.CollectionChanged += (s, e) =>
                {
                    if (e.Action == NotifyCollectionChangedAction.Add)
                    {
                        Dispatcher.UIThread.Post(() =>
                        {
                            ConsoleScrollViewer?.ScrollToEnd();
                        });
                    }
                };
            }
        };
    }

    private async Task<string?> SelectFolderAsync()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return null;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Minecraft Dizinini Seçin",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            return folders[0].Path.LocalPath;
        }

        return null;
    }

    private void TitleBar_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            BeginMoveDrag(e);
        }
    }

    private void MinimizeButton_Click(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    private void LanguageButton_Click(object? sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
        {
            vm.ToggleLanguageCommand.Execute(null);
        }
    }
}