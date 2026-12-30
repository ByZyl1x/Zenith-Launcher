using System;

namespace MinecraftLauncher.Models;

public class InstanceProfile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "Yeni Profil";
    public string Version { get; set; } = "1.20.1";
    public string LoaderType { get; set; } = "Vanilla"; // "Vanilla" veya "Fabric"
    public string FolderName { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public override string ToString() => $"{Name} ({Version})";
}