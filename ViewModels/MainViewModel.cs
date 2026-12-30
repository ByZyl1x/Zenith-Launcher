using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CmlLib.Core;
using CmlLib.Core.Auth;
using CmlLib.Core.Auth.Microsoft;
using CmlLib.Core.ProcessBuilder;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MinecraftLauncher.Models;
using MinecraftLauncher.Services;

namespace MinecraftLauncher.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly HttpClient _httpClient = new();
    public LocalizationService Loc => LocalizationService.Instance;
    private CmlLib.Core.MinecraftLauncher? _launcher;
    private CancellationTokenSource? _avatarCts;
    private readonly string _configFilePath;
    private string? _savedVersionFromConfig;
    private bool _isInitializing = true;

    // Microsoft Oturumu
    private MSession? _microsoftSession;

    // Pencere eylemleri
    public Action? RequestMinimizeWindow { get; set; }
    public Action? RequestRestoreWindow { get; set; }
    public Func<Task<string?>>? RequestSelectFolderAsync { get; set; }
    public ObservableCollection<InstanceProfile> Profiles { get; } = new();

    [ObservableProperty]
    private InstanceProfile? _selectedProfile;

    [ObservableProperty]
    private string _newProfileName = "";

    [ObservableProperty]
    private string _newProfileVersion = "";

    [ObservableProperty]
    private string _username = "Steve";

    [ObservableProperty]
    private Bitmap? _userAvatar;

    [ObservableProperty]
    private string _statusText = "Sürümler taranıyor...";

    [ObservableProperty]
    private int _progressPercentage = 0;

    [ObservableProperty]
    private bool _isBusy = false;

    [ObservableProperty]
    private bool _isMicrosoftAccount = false;

    [ObservableProperty]
    private string _gameDirectoryPath = "";

    [ObservableProperty]
    private int _selectedTabIndex = 0;

    // Sunucu Durumu Özellikleri
    [ObservableProperty]
    private string _serverIp = "play.hypixel.net";

    [ObservableProperty]
    private bool _usePerformanceFlags = true;

    partial void OnServerIpChanged(string value)
    {
        SaveConfig();
    }

    [ObservableProperty]
    private bool _isServerOnline;

    [ObservableProperty]
    private string _serverMotd = "Sunucu durumu kontrol ediliyor...";

    [ObservableProperty]
    private string _serverPlayerCount = "0 / 0";

    [ObservableProperty]
    private string _serverPingText = "-- ms";

    [ObservableProperty]
    private bool _isCheckingServer;

    // Konsol logları için koleksiyon
    public ObservableCollection<string> GameLogs { get; } = new();

    partial void OnSelectedProfileChanged(InstanceProfile? value)
    {
        if (value == null) return;

        // Profil değiştiğinde o profile ait izole Minecraft klasörünü ayarla
        ApplyProfile(value);
        SaveConfig();
    }

    private void ApplyProfile(InstanceProfile profile)
    {
        var baseDir = !string.IsNullOrWhiteSpace(GameDirectoryPath)
            ? GameDirectoryPath
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");

        var instanceDir = Path.Combine(baseDir, "instances", profile.FolderName);
        if (!Directory.Exists(instanceDir))
            Directory.CreateDirectory(instanceDir);

        var modsDir = Path.Combine(instanceDir, "mods");
        if (!Directory.Exists(modsDir))
            Directory.CreateDirectory(modsDir);

        // Kütüphaneler ve sürümler ana .minecraft'tan paylaşılsın
        var path = new MinecraftPath(instanceDir)
        {
            Versions = Path.Combine(baseDir, "versions"),
            Library = Path.Combine(baseDir, "libraries"),
            Assets = Path.Combine(baseDir, "assets"),
            Resource = Path.Combine(baseDir, "resources")
        };

        _launcher = new CmlLib.Core.MinecraftLauncher(path);

        _launcher.FileProgressChanged += (sender, args) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                IsBusy = true;
                ProgressPercentage = args.ProgressedTasks * 100 / Math.Max(args.TotalTasks, 1);
                StatusText = $"İndiriliyor: {args.Name} ({args.ProgressedTasks}/{args.TotalTasks})";
            });
        };

        _launcher.ByteProgressChanged += (sender, args) =>
        {
            if (args.TotalBytes > 0)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    ProgressPercentage = (int)(args.ProgressedBytes * 100 / args.TotalBytes);
                });
            }
        };

        // Sürümü sağlama al: Listede yoksa önce ekle, sonra seç
        if (!string.IsNullOrWhiteSpace(profile.Version))
        {
            if (!AvailableVersions.Contains(profile.Version))
            {
                AvailableVersions.Add(profile.Version);
            }
            SelectedVersion = profile.Version;
        }

        RefreshModsList();
    }

    [RelayCommand]
    public void CreateProfile()
    {
        if (string.IsNullOrWhiteSpace(NewProfileName))
        {
            StatusText = "Lütfen bir profil adı girin!";
            return;
        }

        var ver = !string.IsNullOrWhiteSpace(SelectedVersion) ? SelectedVersion : "1.20.1";

        var safeFolderName = string.Concat(NewProfileName.Split(Path.GetInvalidFileNameChars())).Replace(" ", "_");
        if (string.IsNullOrWhiteSpace(safeFolderName))
            safeFolderName = $"instance_{DateTime.Now.Ticks}";

        var newProfile = new InstanceProfile
        {
            Name = NewProfileName.Trim(),
            Version = ver,
            LoaderType = ver.Contains("fabric", StringComparison.OrdinalIgnoreCase) ? "Fabric" : "Vanilla",
            FolderName = safeFolderName
        };

        Profiles.Add(newProfile);
        SaveProfiles();

        SelectedProfile = newProfile;
        NewProfileName = "";
        StatusText = $"Profil oluşturuldu: {newProfile.Name}";
    }

    [RelayCommand]
    public void DeleteProfile()
    {
        if (SelectedProfile == null || Profiles.Count <= 1)
        {
            StatusText = "En az 1 profil kalmalıdır!";
            return;
        }

        var toRemove = SelectedProfile;
        Profiles.Remove(toRemove);
        SaveProfiles();

        SelectedProfile = Profiles.FirstOrDefault();
        StatusText = $"{toRemove.Name} profili kaldırıldı.";
    }

    private string GetProfilesFilePath()
    {
        var baseDir = !string.IsNullOrWhiteSpace(GameDirectoryPath)
            ? GameDirectoryPath
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
        return Path.Combine(baseDir, "instances.json");
    }

    private void SaveProfiles()
    {
        try
        {
            var json = JsonSerializer.Serialize(Profiles, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(GetProfilesFilePath(), json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Profiller kaydedilemedi: {ex.Message}");
        }
    }

    private void LoadProfiles()
    {
        try
        {
            Profiles.Clear();
            var filePath = GetProfilesFilePath();

            if (File.Exists(filePath))
            {
                var json = File.ReadAllText(filePath);
                var list = JsonSerializer.Deserialize<List<InstanceProfile>>(json);
                if (list != null && list.Count > 0)
                {
                    foreach (var p in list)
                        Profiles.Add(p);
                }
            }

            if (Profiles.Count > 0)
            {
                SelectedProfile = Profiles[0];
                if (SelectedProfile != null && !string.IsNullOrWhiteSpace(SelectedProfile.Version))
                {
                    if (!AvailableVersions.Contains(SelectedProfile.Version))
                        AvailableVersions.Add(SelectedProfile.Version);

                    SelectedVersion = SelectedProfile.Version;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Profiller yüklenemedi: {ex.Message}");
        }
    }

    [RelayCommand]
    public void ClearLogs()
    {
        GameLogs.Clear();
    }

    [RelayCommand]
    public async Task CheckServerStatus()
    {
        if (IsCheckingServer) return;
        IsCheckingServer = true;
        ServerMotd = "Kontrol ediliyor...";

        try
        {
            var sw = Stopwatch.StartNew();

            using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.mcsrvstat.us/3/{ServerIp}");
            request.Headers.Add("User-Agent", "ZLauncher-Minecraft/1.0");

            var response = await _httpClient.SendAsync(request);
            sw.Stop();

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                bool isOnline = root.TryGetProperty("online", out var onlineProp) && onlineProp.GetBoolean();

                if (isOnline)
                {
                    IsServerOnline = true;
                    ServerPingText = $"{sw.ElapsedMilliseconds} ms";

                    int onlinePlayers = 0;
                    int maxPlayers = 0;

                    if (root.TryGetProperty("players", out var playersProp))
                    {
                        if (playersProp.TryGetProperty("online", out var pOnline)) onlinePlayers = pOnline.GetInt32();
                        if (playersProp.TryGetProperty("max", out var pMax)) maxPlayers = pMax.GetInt32();
                    }

                    ServerPlayerCount = $"{onlinePlayers} / {maxPlayers}";

                    if (root.TryGetProperty("motd", out var motdProp) && motdProp.TryGetProperty("clean", out var cleanProp))
                    {
                        var lines = new List<string>();
                        foreach (var line in cleanProp.EnumerateArray())
                        {
                            lines.Add(line.GetString()?.Trim() ?? "");
                        }
                        ServerMotd = string.Join(" ", lines);
                    }
                    else
                    {
                        ServerMotd = "Sunucu aktif.";
                    }
                }
                else
                {
                    IsServerOnline = false;
                    ServerPingText = "--";
                    ServerPlayerCount = "0 / 0";
                    ServerMotd = "Sunucu çevrimdışı.";
                }
            }
            else
            {
                IsServerOnline = false;
                ServerMotd = "API yanıt vermedi.";
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Sunucu durumu hatası: {ex.Message}");
            IsServerOnline = false;
            ServerMotd = "Bağlantı kurulamadı.";
        }
        finally
        {
            IsCheckingServer = false;
        }
    }

    [RelayCommand]
    private void SelectTab(string indexStr)
    {
        if (int.TryParse(indexStr, out int index))
        {
            SelectedTabIndex = index;
            SoundService.PlayClick();

            if (index == 1 && ModSearchResults.Count > 0)
            {
                UpdateInstalledModStatuses();
            }
        }
    }

    public bool CanEditUsername => !IsBusy && !IsMicrosoftAccount;

    partial void OnIsBusyChanged(bool value) => OnPropertyChanged(nameof(CanEditUsername));
    partial void OnIsMicrosoftAccountChanged(bool value) => OnPropertyChanged(nameof(CanEditUsername));

    [ObservableProperty]
    private int _allocatedRamMb = 4096;

    public ObservableCollection<string> AvailableVersions { get; } = new();
    public ObservableCollection<ModItem> InstalledMods { get; } = new();

    private readonly ModrinthService _modrinthService = new();

    [ObservableProperty]
    private string _modSearchQuery = "";

    public ObservableCollection<ModSearchResultItem> ModSearchResults { get; } = new();

    [RelayCommand]
    private async Task SearchModsAsync()
    {
        if (string.IsNullOrWhiteSpace(SelectedVersion))
        {
            StatusText = "Mod aramak için lütfen önce bir ana sürüm seçin!";
            return;
        }

        try
        {
            IsBusy = true;
            StatusText = $"Modrinth taranıyor: {ModSearchQuery}...";
            ModSearchResults.Clear();

            var cleanVersion = SelectedVersion;
            if (cleanVersion.Contains("fabric-loader-"))
            {
                var parts = cleanVersion.Split('-');
                if (parts.Length >= 4) cleanVersion = parts[3];
            }

            var results = await _modrinthService.SearchModsAsync(ModSearchQuery, cleanVersion, "fabric");

            foreach (var mod in results)
            {
                ModSearchResults.Add(mod);
                _ = _modrinthService.LoadIconAsync(mod);
            }

            UpdateInstalledModStatuses();
            StatusText = $"{results.Count} mod bulundu.";
        }
        catch (Exception ex)
        {
            StatusText = $"Arama hatası: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task InstallModItemAsync(ModSearchResultItem item)
    {
        if (_launcher == null || item.IsDownloading || item.IsInstalled) return;

        try
        {
            item.IsDownloading = true;
            StatusText = $"{item.Title} indiriliyor...";

            var cleanVersion = SelectedVersion ?? "1.20.1";
            if (cleanVersion.Contains("fabric-loader-"))
            {
                var parts = cleanVersion.Split('-');
                if (parts.Length >= 4) cleanVersion = parts[3];
            }

            var modsDir = Path.Combine(_launcher.MinecraftPath.BasePath, "mods");
            var success = await _modrinthService.DownloadModAsync(item.ProjectId, cleanVersion, modsDir, "fabric");

            if (success)
            {
                item.IsInstalled = true;
                SoundService.PlaySuccess();
                StatusText = $"{item.Title} başarıyla yüklendi!";
                RefreshModsList();
                UpdateInstalledModStatuses();
            }
            else
            {
                StatusText = $"{item.Title} bu sürüme uygun dosya bulunamadı.";
            }
        }
        catch (Exception ex)
        {
            StatusText = $"İndirme hatası: {ex.Message}";
        }
        finally
        {
            item.IsDownloading = false;
        }
    }

    private void UpdateInstalledModStatuses()
    {
        var basePath = _launcher?.MinecraftPath.BasePath ?? GameDirectoryPath;
        if (string.IsNullOrWhiteSpace(basePath))
            return;

        var modsPath = Path.Combine(basePath, "mods");
        if (!Directory.Exists(modsPath))
            return;

        var installedFiles = Directory.GetFiles(modsPath, "*.*")
                                      .Where(f => f.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) ||
                                                  f.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
                                      .Select(f => Path.GetFileName(f).ToLowerInvariant())
                                      .ToHashSet();

        foreach (var mod in ModSearchResults)
        {
            bool exists = installedFiles.Any(f =>
                (!string.IsNullOrEmpty(mod.Slug) && f.Contains(mod.Slug.ToLowerInvariant())) ||
                (!string.IsNullOrEmpty(mod.Title) && f.Contains(mod.Title.ToLowerInvariant().Replace(" ", "-"))) ||
                (!string.IsNullOrEmpty(mod.Title) && f.Contains(mod.Title.ToLowerInvariant().Replace(" ", "_")))
            );

            mod.IsInstalled = exists;
        }
    }

    [ObservableProperty]
    private string? _selectedVersion;

    public MainViewModel()
    {
        _configFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher_config.json");

        LoadConfig();
        _ = CheckServerStatus();
        _ = InitializeLauncherAsync();
        _ = LoadUserAvatarDebouncedAsync(Username);
    }

    partial void OnUsernameChanged(string value)
    {
        _ = LoadUserAvatarDebouncedAsync(value);
        if (!_isInitializing)
            SaveConfig();
    }

    partial void OnSelectedVersionChanged(string? value)
    {
        if (!_isInitializing && !string.IsNullOrEmpty(value))
            SaveConfig();
    }

    partial void OnAllocatedRamMbChanged(int value)
    {
        if (!_isInitializing)
            SaveConfig();
    }

    private void LoadConfig()
    {
        try
        {
            if (File.Exists(_configFilePath))
            {
                var json = File.ReadAllText(_configFilePath);
                var loadedConfig = JsonSerializer.Deserialize<Models.LauncherConfig>(json);
                if (loadedConfig != null)
                {
                    Username = loadedConfig.LastUsername ?? "Steve";
                    _savedVersionFromConfig = loadedConfig.LastVersion;
                    AllocatedRamMb = loadedConfig.AllocatedRamMb > 0 ? loadedConfig.AllocatedRamMb : 4096;
                    GameDirectoryPath = loadedConfig.CustomGameDirectory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), ".minecraft");
                    IsMicrosoftAccount = loadedConfig.IsMicrosoftAccount;

                    if (!string.IsNullOrWhiteSpace(loadedConfig.ServerIp))
                    {
                        ServerIp = loadedConfig.ServerIp;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Config yüklenemedi: {ex.Message}");
        }
    }

    private void SaveConfig()
    {
        try
        {
            var currentConfig = new Models.LauncherConfig
            {
                LastUsername = Username,
                LastVersion = SelectedVersion,
                AllocatedRamMb = AllocatedRamMb,
                CustomGameDirectory = GameDirectoryPath,
                Language = LocalizationService.Instance.CurrentLanguage,
                ServerIp = ServerIp,
                IsMicrosoftAccount = IsMicrosoftAccount,
                SelectedProfileId = SelectedProfile?.Id
            };

            var json = JsonSerializer.Serialize(currentConfig, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_configFilePath, json);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Config kaydedilemedi: {ex.Message}");
        }
    }

    [RelayCommand]
    public void ToggleLanguage()
    {
        var newLang = LocalizationService.Instance.CurrentLanguage == "TR" ? "EN" : "TR";
        LocalizationService.Instance.SetLanguage(newLang);

        OnPropertyChanged(nameof(Loc));
        SaveConfig();

        if (StatusText == "Hazır" || StatusText == "Ready")
        {
            StatusText = LocalizationService.Instance["Ready"];
        }
    }

    public void SetLanguage(string lang)
    {
        CurrentLanguage = lang.ToUpperInvariant();
        OnPropertyChanged("Item[]");
    }

    private async Task LoadUserAvatarDebouncedAsync(string name)
    {
        _avatarCts?.Cancel();
        _avatarCts = new CancellationTokenSource();
        var token = _avatarCts.Token;

        try
        {
            await Task.Delay(400, token);

            var cleanName = string.IsNullOrWhiteSpace(name) ? "Steve" : name.Trim();
            var avatarUrl = $"https://mc-heads.net/avatar/{cleanName}/128";

            var response = await _httpClient.GetAsync(avatarUrl, token);
            if (response.IsSuccessStatusCode)
            {
                var bytes = await response.Content.ReadAsByteArrayAsync(token);
                using var stream = new MemoryStream(bytes);

                if (!token.IsCancellationRequested)
                {
                    UserAvatar = new Bitmap(stream);
                }
            }
        }
        catch (OperationCanceledException) { }
        catch { }
    }

    private async Task InitializeLauncherAsync()
    {
        try
        {
            if (IsMicrosoftAccount)
            {
                try
                {
                    StatusText = "Oturum doğrulanıyor...";
                    var loginHandler = JELoginHandlerBuilder.BuildDefault();
                    _microsoftSession = await loginHandler.AuthenticateSilently();
                    if (_microsoftSession != null)
                    {
                        Username = _microsoftSession.Username;
                        IsMicrosoftAccount = true;
                    }
                    else
                    {
                        IsMicrosoftAccount = false;
                    }
                }
                catch
                {
                    StatusText = "Oturum süresi doldu, lütfen tekrar giriş yapın.";
                    IsMicrosoftAccount = false;
                }
            }

            var path = new MinecraftPath(GameDirectoryPath);
            _launcher = new CmlLib.Core.MinecraftLauncher(path);

            _launcher.FileProgressChanged += (sender, args) =>
            {
                ProgressPercentage = args.ProgressedTasks * 100 / Math.Max(args.TotalTasks, 1);
                StatusText = $"İndiriliyor: {args.Name} ({args.ProgressedTasks}/{args.TotalTasks})";
            };

            _launcher.ByteProgressChanged += (sender, args) =>
            {
                if (args.TotalBytes > 0)
                {
                    ProgressPercentage = (int)(args.ProgressedBytes * 100 / args.TotalBytes);
                }
            };

            AvailableVersions.Clear();
            var versions = await _launcher.GetAllVersionsAsync();
            foreach (var v in versions)
            {
                if (v.Type != "snapshot")
                {
                    AvailableVersions.Add(v.Name);
                }
            }

            if (!string.IsNullOrEmpty(_savedVersionFromConfig) && AvailableVersions.Contains(_savedVersionFromConfig))
            {
                SelectedVersion = _savedVersionFromConfig;
            }
            else if (AvailableVersions.Count > 0)
            {
                SelectedVersion = AvailableVersions[0];
            }

            RefreshModsList();
            LoadProfiles();
            StatusText = "Hazır";
        }
        catch (Exception ex)
        {
            StatusText = $"Hata: {ex.Message}";
        }
        finally
        {
            _isInitializing = false;
        }
    }

    [RelayCommand]
    public void RefreshModsList()
    {
        if (_launcher == null) return;

        InstalledMods.Clear();
        var modsDir = Path.Combine(_launcher.MinecraftPath.BasePath, "mods");
        if (!Directory.Exists(modsDir)) return;

        var files = Directory.GetFiles(modsDir, "*.*")
            .Where(f => f.EndsWith(".jar", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".jar.disabled", StringComparison.OrdinalIgnoreCase))
            .OrderBy(f => Path.GetFileName(f));

        foreach (var file in files)
        {
            InstalledMods.Add(new ModItem(file));
        }
    }

    [RelayCommand]
    public void ToggleMod(ModItem mod)
    {
        SoundService.PlayClick();
        try
        {
            if (mod.IsEnabled)
            {
                if (mod.FullPath.EndsWith(".disabled"))
                {
                    var newPath = mod.FullPath.Substring(0, mod.FullPath.Length - ".disabled".Length);
                    File.Move(mod.FullPath, newPath);
                    mod.FullPath = newPath;
                    mod.FileName = Path.GetFileName(newPath);
                }
            }
            else
            {
                if (!mod.FullPath.EndsWith(".disabled"))
                {
                    var newPath = mod.FullPath + ".disabled";
                    File.Move(mod.FullPath, newPath);
                    mod.FullPath = newPath;
                    mod.FileName = Path.GetFileName(newPath);
                }
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Mod durumu değiştirilemedi: {ex.Message}";
        }
    }

    [ObservableProperty]
    private string _currentLanguage = "TR";

    [RelayCommand]
    private async Task ChangeGameDirectoryAsync()
    {
        if (RequestSelectFolderAsync == null) return;

        var selectedFolder = await RequestSelectFolderAsync.Invoke();
        if (!string.IsNullOrWhiteSpace(selectedFolder) && selectedFolder != GameDirectoryPath)
        {
            GameDirectoryPath = selectedFolder;
            SaveConfig();
            StatusText = "Dizin değiştirildi, taranıyor...";
            _isInitializing = true;
            await InitializeLauncherAsync();
        }
    }

    [RelayCommand]
    private async Task LoginMicrosoftAsync()
    {
        try
        {
            StatusText = "Microsoft giriş ekranı bekleniyor...";
            IsBusy = true;

            var loginHandler = JELoginHandlerBuilder.BuildDefault();
            _microsoftSession = await loginHandler.AuthenticateInteractively();

            if (_microsoftSession != null)
            {
                Username = _microsoftSession.Username;
                IsMicrosoftAccount = true;
                StatusText = $"Giriş yapıldı: {Username}";
                SaveConfig();
            }
        }
        catch (Exception ex)
        {
            StatusText = $"Giriş hatası: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void LogoutMicrosoft()
    {
        _microsoftSession = null;
        IsMicrosoftAccount = false;
        Username = "Steve";
        StatusText = "Çevrimdışı moda geçildi.";
        SaveConfig();
    }

    [RelayCommand]
    private async Task InstallFabricAsync()
    {
        if (_launcher == null || string.IsNullOrWhiteSpace(SelectedVersion))
        {
            StatusText = "Lütfen önce bir sürüm seçin!";
            return;
        }

        try
        {
            IsBusy = true;
            StatusText = $"{SelectedVersion} için Fabric bilgileri alınıyor...";

            var apiUrl = $"https://meta.fabricmc.net/v2/versions/loader/{SelectedVersion}";
            using var response = await _httpClient.GetAsync(apiUrl);

            if (!response.IsSuccessStatusCode)
            {
                StatusText = $"{SelectedVersion} için Fabric desteği bulunamadı.";
                return;
            }

            var jsonString = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(jsonString);
            var root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
            {
                StatusText = $"{SelectedVersion} için uyumlu Fabric sürümü yok.";
                return;
            }

            var latestLoader = root[0].GetProperty("loader").GetProperty("version").GetString();
            if (string.IsNullOrEmpty(latestLoader))
            {
                StatusText = "Fabric loader sürümü okunamadı.";
                return;
            }

            StatusText = $"Fabric profili indiriliyor (v{latestLoader})...";

            var profileUrl = $"https://meta.fabricmc.net/v2/versions/loader/{SelectedVersion}/{latestLoader}/profile/json";
            var profileJson = await _httpClient.GetStringAsync(profileUrl);

            var versionName = $"fabric-loader-{latestLoader}-{SelectedVersion}";
            var versionDir = Path.Combine(_launcher.MinecraftPath.Versions, versionName);

            if (!Directory.Exists(versionDir))
                Directory.CreateDirectory(versionDir);

            var versionJsonPath = Path.Combine(versionDir, $"{versionName}.json");
            await File.WriteAllTextAsync(versionJsonPath, profileJson);

            StatusText = "Fabric kuruldu! Sürümler yenileniyor...";

            AvailableVersions.Clear();
            var versions = await _launcher.GetAllVersionsAsync();
            foreach (var v in versions)
            {
                if (v.Type != "snapshot")
                {
                    AvailableVersions.Add(v.Name);
                }
            }

            if (AvailableVersions.Contains(versionName))
            {
                SelectedVersion = versionName;
            }

            StatusText = $"Hazır: {versionName}";
        }
        catch (Exception ex)
        {
            StatusText = $"Fabric kurulum hatası: {ex.Message}";
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void OpenModsFolder()
    {
        if (_launcher == null) return;

        var modsPath = Path.Combine(_launcher.MinecraftPath.BasePath, "mods");
        if (!Directory.Exists(modsPath))
            Directory.CreateDirectory(modsPath);

        Process.Start(new ProcessStartInfo
        {
            FileName = modsPath,
            UseShellExecute = true
        });

        RefreshModsList();
    }

    [RelayCommand]
    public async Task LaunchGame()
    {
        if (IsBusy) return;

        try
        {
            IsBusy = true;
            StatusText = "Oyun hazırlanıyor...";
            ProgressPercentage = 0;

            if (string.IsNullOrWhiteSpace(SelectedVersion))
            {
                StatusText = "Lütfen önce bir sürüm seçin!";
                IsBusy = false;
                return;
            }

            // Eğer aktif bir profil varsa onun izole klasörünü ApplyProfile üzerinden hazırladığımız _launcher ile kullan
            if (SelectedProfile != null)
            {
                ApplyProfile(SelectedProfile);
            }
            else if (_launcher == null)
            {
                var fallbackPath = new MinecraftPath(GameDirectoryPath);
                _launcher = new CmlLib.Core.MinecraftLauncher(fallbackPath);
            }

            // Orijinal Microsoft oturumu varsa onu, yoksa çevrimdışı oturumu kullan
            var session = (IsMicrosoftAccount && _microsoftSession != null)
                ? _microsoftSession
                : MSession.CreateOfflineSession(string.IsNullOrWhiteSpace(Username) ? "Player" : Username);

            var launchOption = new MLaunchOption
            {
                Session = session,
                MaximumRamMb = AllocatedRamMb,
                MinimumRamMb = Math.Min(1024, AllocatedRamMb / 2)
            };

            // Performans optimizasyon bayrakları (Aikar's G1GC)
            if (UsePerformanceFlags)
            {
                launchOption.ExtraJvmArguments = new MArgument[]
                {
                    new("-XX:+UseG1GC"),
                    new("-XX:+ParallelRefProcEnabled"),
                    new("-XX:MaxGCPauseMillis=200"),
                    new("-XX:+UnlockExperimentalVMOptions"),
                    new("-XX:+DisableExplicitGC"),
                    new("-XX:+AlwaysPreTouch"),
                    new("-XX:G1NewSizePercent=30"),
                    new("-XX:G1MaxNewSizePercent=40"),
                    new("-XX:G1ReservePercent=20"),
                    new("-XX:G1HeapWastePercent=5"),
                    new("-XX:G1MixedGCCountTarget=4"),
                    new("-XX:InitiatingHeapOccupancyPercent=15"),
                    new("-XX:G1MixedGCLiveThresholdPercent=90"),
                    new("-XX:G1RSetUpdatingPauseTimePercent=5"),
                    new("-XX:SurvivorRatio=32"),
                    new("-XX:+PerfDisableSharedMem"),
                    new("-XX:MaxTenuringThreshold=1")
                };
            }

            StatusText = "Minecraft başlatılıyor...";

            var process = await _launcher!.CreateProcessAsync(SelectedVersion, launchOption);

            process.StartInfo.RedirectStandardOutput = true;
            process.StartInfo.RedirectStandardError = true;
            process.StartInfo.UseShellExecute = false;

            process.OutputDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        GameLogs.Add(e.Data);
                    });
                }
            };

            process.ErrorDataReceived += (s, e) =>
            {
                if (!string.IsNullOrEmpty(e.Data))
                {
                    Dispatcher.UIThread.Post(() =>
                    {
                        GameLogs.Add($"[HATA] {e.Data}");
                    });
                }
            };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            StatusText = "Oyun çalışıyor.";
            ProgressPercentage = 100;
            IsBusy = false;
        }
        catch (Exception ex)
        {
            IsBusy = false;
            StatusText = $"Hata: {ex.Message}";
            Dispatcher.UIThread.Post(() =>
            {
                GameLogs.Add($"[KRİTİK HATA] {ex.Message}");
            });
        }
    }
}