namespace MinecraftLauncher.Models;

public class GameSession
{
    public string Username { get; set; }
    public string Uuid { get; set; }
    public string AccessToken { get; set; }
    public string UserType { get; set; }

    public GameSession(string username, string uuid, string accessToken, string userType)
    {
        Username = username;
        Uuid = uuid;
        AccessToken = accessToken;
        UserType = userType;
    }
}