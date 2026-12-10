using AudioMultitool.App.ViewModels;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;

namespace AudioMultitool.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        AddHandler(DragDrop.DragEnterEvent, OnDragOver);
        AddHandler(DragDrop.DragOverEvent, OnDragOver);
        AddHandler(DragDrop.DragLeaveEvent, OnDragLeave);
        AddHandler(DragDrop.DropEvent, OnDrop);
    }

    private MainViewModel? ViewModel => DataContext as MainViewModel;

    private void OnDragOver(object? sender, DragEventArgs e)
    {
        var canDrop = ViewModel is { IsIdle: true } && HasFiles(e);
        e.DragEffects = canDrop ? DragDropEffects.Copy : DragDropEffects.None;
        DropZone.Classes.Set("dragOver", canDrop);
    }

    private void OnDragLeave(object? sender, DragEventArgs e) => DropZone.Classes.Set("dragOver", false);

    private void OnDrop(object? sender, DragEventArgs e)
    {
        DropZone.Classes.Set("dragOver", false);
        if (ViewModel is { IsIdle: true } vm && GetFiles(e) is { } files)
        {
            vm.AddPaths(LocalPaths(files));
        }
    }

    private async void OnBrowseClick(object? sender, RoutedEventArgs e)
    {
        if (ViewModel is not { } vm)
        {
            return;
        }
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = $"Add files for: {vm.SelectedJob.DisplayName}",
            AllowMultiple = true,
        });
        vm.AddPaths(LocalPaths(files));
    }

    private static bool HasFiles(DragEventArgs e) => GetFiles(e) is { Length: > 0 };

    private static IStorageItem[]? GetFiles(DragEventArgs e) => e.DataTransfer.TryGetFiles();

    private static IEnumerable<string> LocalPaths(IEnumerable<IStorageItem> items) =>
        items.Select(i => i.TryGetLocalPath()).OfType<string>();
}
