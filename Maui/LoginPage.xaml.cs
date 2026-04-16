using System.Net.Http.Json;
using Maui;

namespace SmartTravel.Maui;

public partial class LoginPage : ContentPage
{
    private readonly HttpClient _httpClient;

    public LoginPage()
    {
        InitializeComponent();
        _httpClient = new HttpClient();
    }

    private async void OnLoginClicked(object sender, EventArgs e)
    {
        var email = EmailEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            await DisplayAlert("Error", "Please enter both email and password.", "OK");
            return;
        }

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;

        var loginRequest = new 
        {
            Email = email,
            Password = password
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync($"{ApiConfig.BaseUrl}/api/auth/login", loginRequest);

            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResult>();
                if (result != null)
                {
                    AppState.Current.Login(result.UserId.ToString(), result.Username, result.Email);
                    Application.Current.MainPage = new AppShell(); // Navigate to main app
                }
            }
            else
            {
                var errorMsg = await response.Content.ReadAsStringAsync();
                await DisplayAlert("Login Failed", errorMsg ?? "Invalid credentials.", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Network Error", $"Could not connect to the server: {ex.Message}", "OK");
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
        }
    }

    private async void OnRegisterTapped(object sender, EventArgs e)
    {
        // Navigate to the RegisterPage
        await Navigation.PushAsync(new RegisterPage());
    }
}

public class LoginResult
{
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}
