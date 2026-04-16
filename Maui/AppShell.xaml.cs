using SmartTravel.Maui;

namespace Maui;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        
        Routing.RegisterRoute(nameof(SmartTravel.Maui.FavoritesPage), typeof(SmartTravel.Maui.FavoritesPage));
        Routing.RegisterRoute(nameof(SmartTravel.Maui.LocalTripsPage), typeof(SmartTravel.Maui.LocalTripsPage));
        Routing.RegisterRoute(nameof(SmartTravel.Maui.OfflineTripDetailsPage), typeof(SmartTravel.Maui.OfflineTripDetailsPage));
        Routing.RegisterRoute(nameof(SmartTravel.Maui.PhotoGalleryPage), typeof(SmartTravel.Maui.PhotoGalleryPage));
        
        this.Navigated += OnNavigated;
    }

    private void OnNavigated(object? sender, ShellNavigatedEventArgs e)
    {
        RefreshAuthUI();
    }

    protected override void OnNavigating(ShellNavigatingEventArgs args)
    {
        base.OnNavigating(args);
        
        // Protect Routes
        if (args.Target.Location.OriginalString.Contains("FavoriteFoldersPage") || 
            args.Target.Location.OriginalString.Contains("PlanTripPage"))
        {
            if (!AppState.Current.IsLoggedIn)
            {
                args.Cancel();
                Application.Current.MainPage.DisplayAlert("Authentication Required", "Please log in to access this feature.", "OK");
                Application.Current.MainPage = new NavigationPage(new LoginPage());
            }
        }
    }

    public void RefreshAuthUI()
    {
        AuthContainer.Children.Clear();
        
        if (AppState.Current.IsLoggedIn)
        {
            var logoutBorder = new Border
            {
                Stroke = Color.FromArgb("#d1d5db"),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(20) },
                BackgroundColor = Colors.Transparent,
                Padding = new Thickness(10, 6),
                VerticalOptions = LayoutOptions.Center
            };

            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += OnLogoutTapped;
            logoutBorder.GestureRecognizers.Add(tapGesture);

            var hStack = new HorizontalStackLayout { Spacing = 5, VerticalOptions = LayoutOptions.Center, HorizontalOptions = LayoutOptions.Center };
            
            var userIcon = new Microsoft.Maui.Controls.Shapes.Path
            {
                Data = (Microsoft.Maui.Controls.Shapes.Geometry)new Microsoft.Maui.Controls.Shapes.PathGeometryConverter().ConvertFromInvariantString("M12 4 C9.79 4 8 5.79 8 8 C8 10.21 9.79 12 12 12 C14.21 12 16 10.21 16 8 C16 5.79 14.21 4 12 4 M4 20 C4 16 7.58 13.5 12 13.5 C16.42 13.5 20 16 20 20"),
                Fill = Color.FromArgb("#374151"),
                Stroke = Color.FromArgb("#374151"),
                StrokeThickness = 1,
                WidthRequest = 16,
                HeightRequest = 16,
                Aspect = Stretch.Uniform,
                VerticalOptions = LayoutOptions.Center
            };

            var logoutLabel = new Label
            {
                Text = "Log Out",
                TextColor = Color.FromArgb("#374151"),
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, -1, 0, 0)
            };

            hStack.Children.Add(userIcon);
            hStack.Children.Add(logoutLabel);
            logoutBorder.Content = hStack;

            AuthContainer.Children.Add(logoutBorder);
        }
        else
        {
            var loginFlex = new HorizontalStackLayout { VerticalOptions = LayoutOptions.Center };
            
            var loginLabel = new Label
            {
                Text = "Log In",
                TextColor = Color.FromArgb("#10B981"),
                FontSize = 16,
                FontAttributes = FontAttributes.Bold,
                VerticalOptions = LayoutOptions.Center,
                Margin = new Thickness(10, 0)
            };

            var tapGesture = new TapGestureRecognizer();
            tapGesture.Tapped += (s, e) => { Application.Current.MainPage = new NavigationPage(new LoginPage()); };
            loginLabel.GestureRecognizers.Add(tapGesture);

            loginFlex.Children.Add(loginLabel);
            AuthContainer.Children.Add(loginFlex);
        }
    }

    private async void OnLogoutTapped(object? sender, EventArgs e)
    {
        var confirm = await Application.Current.MainPage.DisplayAlert("Log Out", "Are you sure you want to log out?", "Yes", "Cancel");
        if (confirm)
        {
            AppState.Current.Logout();
            RefreshAuthUI();
            await GoToAsync("///MainPage");
        }
    }
}

