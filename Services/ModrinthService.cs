using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using MinecraftLauncher.Models;

namespace MinecraftLauncher.Services;

public class ModrinthService
{
    private static readonly HttpClient _http = new()
    {
        DefaultRequestHeaders = { { "User-Agent", "CraftLauncher/1.0" } }
    };

    public async Task<List<ModSearchResultItem>> SearchModsAsync(string query, string gameVersion, string loader = "fabric")
    {
        var results = new List<ModSearchResultItem>();

        try
        {
            // Modrinth Search API v2
            var facets = $"[[\"categories:{loader}\"],[\"versions:{gameVersion}\"],[\"project_type:mod\"]]";
            var url = $"https://api.modrinth.com/v2/search?query={Uri.EscapeDataString(query)}&facets={Uri.EscapeDataString(facets)}&limit=20";

            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return results;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var hits = doc.RootElement.GetProperty("hits");

            foreach (var hit in hits.EnumerateArray())
            {
                var item = new ModSearchResultItem
                {
                    ProjectId = hit.GetProperty("project_id").GetString() ?? "",
                    Title = hit.GetProperty("title").GetString() ?? "",
                    Description = hit.GetProperty("description").GetString() ?? "",
                    Author = hit.GetProperty("author").GetString() ?? "",
                    IconUrl = hit.TryGetProperty("icon_url", out var iconProp) && iconProp.ValueKind == JsonValueKind.String 
                        ? iconProp.GetString() ?? "" 
                        : "",
                    Downloads = hit.TryGetProperty("downloads", out var dlProp) ? dlProp.GetInt32() : 0
                };

                results.Add(item);
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Modrinth arama hatası: {ex.Message}");
        }

        return results;
    }

    public async Task LoadIconAsync(ModSearchResultItem item)
    {
        if (string.IsNullOrWhiteSpace(item.IconUrl)) return;

        try
        {
            var bytes = await _http.GetByteArrayAsync(item.IconUrl);
            using var ms = new MemoryStream(bytes);
            item.IconBitmap = new Bitmap(ms);
        }
        catch
        {
            // İkon yüklenemezse boş kalır
        }
    }

    public async Task<bool> DownloadModAsync(string projectId, string gameVersion, string targetModsFolder, string loader = "fabric")
    {
        try
        {
            // Projeye ait uygun sürüm dosyasını al
            var url = $"https://api.modrinth.com/v2/project/{projectId}/version?loaders=[\"{loader}\"]&game_versions=[\"{gameVersion}\"]";
            using var response = await _http.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return false;

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() == 0)
                return false;

            // En güncel sürümün ilk dosyasını seç
            var files = root[0].GetProperty("files");
            if (files.GetArrayLength() == 0)
                return false;

            var fileObj = files[0];
            var downloadUrl = fileObj.GetProperty("url").GetString();
            var fileName = fileObj.GetProperty("filename").GetString();

            if (string.IsNullOrWhiteSpace(downloadUrl) || string.IsNullOrWhiteSpace(fileName))
                return false;

            if (!Directory.Exists(targetModsFolder))
                Directory.CreateDirectory(targetModsFolder);

            var savePath = Path.Combine(targetModsFolder, fileName);
            var fileBytes = await _http.GetByteArrayAsync(downloadUrl);
            await File.WriteAllBytesAsync(savePath, fileBytes);

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Mod indirme hatası: {ex.Message}");
            return false;
        }
    }
}