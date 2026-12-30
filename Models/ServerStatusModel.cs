using System.Text.Json.Serialization;

namespace MinecraftLauncher.Models;

public class ServerStatusModel
{
    [JsonPropertyName("online")]
    public bool Online { get; set; }

    [JsonPropertyName("ip")]
    public string? Ip { get; set; }

    [JsonPropertyName("port")]
    public int Port { get; set; }

    [JsonPropertyName("motd")]
    public MotdInfo? Motd { get; set; }

    [JsonPropertyName("players")]
    public PlayersInfo? Players { get; set; }

    [JsonPropertyName("version")]
    public string? Version { get; set; }

    [JsonPropertyName("icon")]
    public string? IconBase64 { get; set; }
}

public class MotdInfo
{
    [JsonPropertyName("clean")]
    public string[]? Clean { get; set; }
}

public class PlayersInfo
{
    [JsonPropertyName("online")]
    public int Online { get; set; }

    [JsonPropertyName("max")]
    public int Max { get; set; }
}