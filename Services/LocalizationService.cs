using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MinecraftLauncher.Services;

public class LocalizationService : INotifyPropertyChanged
{
    private static LocalizationService? _instance;
    public static LocalizationService Instance => _instance ??= new LocalizationService();

    public event PropertyChangedEventHandler? PropertyChanged;

    private string _currentLanguage = "TR";
    public string CurrentLanguage
    {
        get => _currentLanguage;
        private set
        {
            if (_currentLanguage != value)
            {
                _currentLanguage = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(CurrentLanguage));
                OnPropertyChanged("Item");
                OnPropertyChanged("Item[]");
            }
        }
    }

    private readonly Dictionary<string, string> _tr = new()
    {
        { "Overview", "Genel Bakış" },
        { "ModDownload", "Mod İndir" },
        { "InstalledMods", "Yüklü Modlar" },
        { "Settings", "Ayarlar & Dizin" },
        { "GameConsole", "Oyun Konsolu" },
        { "ConsoleTitle", "CANLI OYUN KONSOLU" },
        { "ConsoleDesc", "Minecraft ve modların standart çıktıları ve hata logları." },
        { "ClearLogs", "Temizle" },
        { "Ready", "Hazır" },
        { "ModsFolder", "Mods Klasörü" },
        { "StartGame", "OYUNA BAŞLA" },
        { "PlayerName", "OYUNCU ADI" },
        { "MinecraftVersion", "MINECRAFT SÜRÜMÜ" },
        { "InstallFabric", "Fabric Kur" },
        { "MicrosoftAccount", "Microsoft Hesabı (Orijinal Giriş)" },
        { "MicrosoftDesc", "Resmi sunuculara ve skinlere erişim sağlar." },
        { "Login", "Giriş Yap" },
        { "Logout", "Çıkış Yap" },
        { "Original", "Orijinal" },
        { "Offline", "Çevrimdışı" },
        { "Play", "OYNA" },
        { "ModHubTitle", "MOD İNDİRME MERKEZİ (MODRINTH)" },
        { "SearchPlaceholder", "Mod adı ara... (Örn: Sodium, Iris, Lithium)" },
        { "SearchButton", "Ara" },
        { "Download", "İndir" },
        { "Installed", "Yüklendi" },
        { "InstalledTitle", "YÜKLÜ MODLAR" },
        { "InstalledDesc", "İstemediğin modları devre dışı bırakabilirsin." },
        { "Refresh", "Yenile" },
        { "SettingsTitle", "BAŞLATICI AYARLARI" },
        { "GameDirTitle", "MINECRAFT DİZİNİ" },
        { "Browse", "Gözat..." },
        { "GameDirDesc", "Modların, profillerin ve oyun verilerinin tutulacağı klasör." },
        { "RamTitle", "RAM TAHSİSİ" },
        { "RamDesc", "Minecraft'a ayrılacak bellek miktarı." },
        { "JvmOptTitle", "PERFORMANS VE JVM OPTİMİZASYONU" },
{ "JvmOptDesc", "FPS droplarını ve ani takılmaları önlemek için Aikar's G1GC bayraklarını uygular." },
{ "JvmOptStatus", "Önerilen Optimizasyon Bayrakları" },
    };

    private readonly Dictionary<string, string> _en = new()
    {
        { "Overview", "Overview" },
        { "ModDownload", "Download Mods" },
        { "InstalledMods", "Installed Mods" },
        { "Settings", "Settings & Path" },
        { "GameConsole", "Game Console" },
        { "ConsoleTitle", "LIVE GAME CONSOLE" },
        { "ConsoleDesc", "Standard outputs and crash logs of Minecraft and mods." },
        { "ClearLogs", "Clear" },
        { "Ready", "Ready" },
        { "ModsFolder", "Mods Folder" },
        { "StartGame", "START GAME" },
        { "PlayerName", "PLAYER NAME" },
        { "MinecraftVersion", "MINECRAFT VERSION" },
        { "InstallFabric", "Install Fabric" },
        { "MicrosoftAccount", "Microsoft Account (Original Login)" },
        { "MicrosoftDesc", "Enables official servers and custom skins." },
        { "Login", "Log In" },
        { "Logout", "Log Out" },
        { "Original", "Original" },
        { "Offline", "Offline" },
        { "Play", "PLAY" },
        { "ModHubTitle", "MOD DOWNLOAD HUB (MODRINTH)" },
        { "SearchPlaceholder", "Search mods... (e.g. Sodium, Iris, Lithium)" },
        { "SearchButton", "Search" },
        { "Download", "Install" },
        { "Installed", "Installed" },
        { "InstalledTitle", "INSTALLED MODS" },
        { "InstalledDesc", "You can toggle mods on or off here." },
        { "Refresh", "Refresh" },
        { "SettingsTitle", "LAUNCHER SETTINGS" },
        { "GameDirTitle", "MINECRAFT DIRECTORY" },
        { "Browse", "Browse..." },
        { "GameDirDesc", "Folder where mods, profiles, and game assets are stored." },
        { "RamTitle", "ALLOCATED RAM" },
        { "RamDesc", "Memory allocated to the game process." },
        { "JvmOptTitle", "PERFORMANCE & JVM OPTIMIZATION" },
{ "JvmOptDesc", "Applies Aikar's G1GC flags to prevent FPS drops and micro-stutters." },
{ "JvmOptStatus", "Recommended Optimization Flags" },
    };

    public string this[string key]
    {
        get
        {
            var dict = CurrentLanguage == "TR" ? _tr : _en;
            if (dict.TryGetValue(key, out var val))
                return val;
            return $"[{key}]";
        }
    }

    public void SetLanguage(string lang)
    {
        CurrentLanguage = lang.ToUpperInvariant();
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}