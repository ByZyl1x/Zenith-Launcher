namespace MinecraftLauncher.Models;

public class LauncherConfig
{
    public string? LastUsername { get; set; } = "Steve";
    public string? LastVersion { get; set; }
    public int AllocatedRamMb { get; set; } = 4096;
    public string? CustomGameDirectory { get; set; }
    public string Language { get; set; } = "TR";
    public string ServerIp { get; set; } = "31.42.127.93";
    public string? SelectedProfileId { get; set; } // Yeni eklenen alan
    public bool IsMicrosoftAccount { get; set; } // Bu satırı ekle
}