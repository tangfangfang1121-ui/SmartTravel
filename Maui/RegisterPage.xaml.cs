using System.Net.Http.Json;
using Maui;

namespace SmartTravel.Maui;

public partial class RegisterPage : ContentPage
{
    private readonly HttpClient _httpClient;

    public RegisterPage()
    {
        InitializeComponent();
        _httpClient = new HttpClient();
    }

    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        var username = UsernameEntry.Text?.Trim();
        var email = EmailEntry.Text?.Trim();
        var password = PasswordEntry.Text?.Trim();
        var confirmPassword = ConfirmPasswordEntry.Text?.Trim();

        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            await DisplayAlert("Error", "Please fill in all fields.", "OK");
            return;
        }

        if (password != confirmPassword)
        {
            await DisplayAlert("Error", "Passwords do not match.", "OK");
            return;
        }

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;

        var registerRequest = new 
        {
            Username = username,
            Email = email,
            Password = password
        };

        try
        {
            var response = await _httpClient.PostAsJsonAsync($"{ApiConfig.BaseUrl}/api/auth/register", registerRequest);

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
                await DisplayAlert("Registration Failed", errorMsg ?? "Could not create account.", "OK");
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

    private async void OnLoginTapped(object sender, EventArgs e)
    {
        // Navigate back to the LoginPage
        await Navigation.PopAsync();
    }
}
