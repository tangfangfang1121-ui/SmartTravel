

namespace SmartTravel.Maui;

public partial class ProfilePage : ContentPage
{
    public ProfilePage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UsernameLabel.Text = AppState.Current.Username ?? "Unknown";
        EmailLabel.Text = AppState.Current.Email ?? "Unknown";
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        bool confirm = await DisplayAlert("Log Out", "Are you sure you want to log out?", "Yes", "Cancel");
        if (confirm)
        {
            AppState.Current.Logout();
            Application.Current.MainPage = new NavigationPage(new LoginPage());
        }
    }
}
