using System;
using System.Security.Cryptography;
using System.Text;
using MinecraftLauncher.Models;

namespace MinecraftLauncher.Services;

public class OfflineAuthService
{
    public GameSession LoginOffline(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            username = "Player";

        // Minecraft'ın offline modda kullandığı MD5 tabanlı UUID üretimi:
        byte[] hash;
        using (var md5 = MD5.Create())
        {
            hash = md5.ComputeHash(Encoding.UTF8.GetBytes("OfflinePlayer:" + username));
        }

        // UUID versiyon 3 ve variant standardına uyarlama
        hash[6] = (byte)((hash[6] & 0x0f) | 0x30);
        hash[8] = (byte)((hash[8] & 0x3f) | 0x80);

        Guid offlineGuid = new Guid(hash);
        string uuidString = offlineGuid.ToString("N"); // Tireleri kaldırılmış 32 karakter

        return new GameSession(username, uuidString, "0", "legacy");
    }
}