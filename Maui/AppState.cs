using System.Text.Json;

namespace SmartTravel.Maui;

public class AppState
{
    private static readonly Lazy<AppState> _instance = new(() => new AppState());
    public static AppState Current => _instance.Value;

    public string? UserId { get; set; }
    public string? Username { get; set; }
    public string? Email { get; set; }

    public bool IsLoggedIn => !string.IsNullOrEmpty(UserId);

    public void Login(string userId, string username, string email)
    {
        UserId = userId;
        Username = username;
        Email = email;
        Preferences.Set("UserId", userId);
        Preferences.Set("Username", username);
        Preferences.Set("Email", email);
    }

    public void Logout()
    {
        UserId = null;
        Username = null;
        Email = null;
        Preferences.Remove("UserId");
        Preferences.Remove("Username");
        Preferences.Remove("Email");
    }

    public void LoadFromPreferences()
    {
        UserId = Preferences.Get("UserId", null);
        Username = Preferences.Get("Username", null);
        Email = Preferences.Get("Email", null);
    }
}
