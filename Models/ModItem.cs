using System;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MinecraftLauncher.Models;

public partial class ModItem : ObservableObject
{
    [ObservableProperty]
    private string _fileName = string.Empty;

    [ObservableProperty]
    private string _fullPath = string.Empty;

    [ObservableProperty]
    private bool _isEnabled;

    public ModItem(string fullPath)
    {
        FullPath = fullPath;
        FileName = Path.GetFileName(fullPath);
        IsEnabled = !fullPath.EndsWith(".disabled", StringComparison.OrdinalIgnoreCase);
    }
}