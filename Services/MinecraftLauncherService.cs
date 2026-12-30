using System.Diagnostics;
using System.IO;
using MinecraftLauncher.Models;

namespace MinecraftLauncher.Services;

public class MinecraftLauncherService
{
    public void LaunchGame(GameSession session, string gameDirectory, string version)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "java", // Veya Java'nın tam yolu: @"C:\Program Files\Java\...\bin\java.exe"
            WorkingDirectory = gameDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };

        // Kütüphane / classpath parametreleri eklendikten sonra oyun argümanları:
        startInfo.ArgumentList.Add("net.minecraft.client.main.Main");
        startInfo.ArgumentList.Add("--username");
        startInfo.ArgumentList.Add(session.Username);
        startInfo.ArgumentList.Add("--uuid");
        startInfo.ArgumentList.Add(session.Uuid);
        startInfo.ArgumentList.Add("--accessToken");
        startInfo.ArgumentList.Add(session.AccessToken);
        startInfo.ArgumentList.Add("--userType");
        startInfo.ArgumentList.Add(session.UserType);
        startInfo.ArgumentList.Add("--version");
        startInfo.ArgumentList.Add(version);
        startInfo.ArgumentList.Add("--gameDir");
        startInfo.ArgumentList.Add(gameDirectory);
        startInfo.ArgumentList.Add("--assetsDir");
        startInfo.ArgumentList.Add(Path.Combine(gameDirectory, "assets"));

        Process.Start(startInfo);
    }
}