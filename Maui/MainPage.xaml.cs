using SmartTravel.Shared.Models;
using Microsoft.Maui.Maps;
using System.Net.Http.Json;

namespace SmartTravel.Maui;

public partial class MainPage : ContentPage
{
    private readonly HttpClient _httpClient = new HttpClient { BaseAddress = new Uri(Maui.ApiConfig.BaseUrl+"/") }; // Replace with your actual backend development address
    private LocationSearchResult? _lastResult; // Used to store the last search result

#if !WINDOWS
    private Microsoft.Maui.Controls.Maps.Map? MyMap;
#endif

    public MainPage()
    {
        InitializeComponent();

#if !WINDOWS
        MyMap = new Microsoft.Maui.Controls.Maps.Map
        {
            IsShowingUser = true
        };
        MapContainer.Content = MyMap;
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadFolders();
    }

    private async Task LoadFolders()
    {
        // Remove reference to FolderPicker because we deleted it from XAML
    }

    // Search button clicked
    private async void OnSearchClicked(object sender, EventArgs e)
    {
        string query = LocationEntry.Text;
        if (string.IsNullOrWhiteSpace(query)) return;

        try
        {
            var response = await _httpClient.GetAsync($"api/location/search?query={Uri.EscapeDataString(query)}");
            if (response.IsSuccessStatusCode)
            {
                var results = await response.Content.ReadFromJsonAsync<List<LocationSearchResult>>();
                if (results != null && results.Any())
                {
                    _lastResult = results.First();

                    // Get latitude and longitude
                    var pos = new Location(_lastResult.Lat, _lastResult.Lng);

#if !WINDOWS
                    // If on non-Windows platform, update map display
                    if (MyMap != null)
                    {
                        MyMap.Pins.Clear();
                        MyMap.Pins.Add(new Microsoft.Maui.Controls.Maps.Pin
                        {
                            Label = _lastResult.Name,
                            Address = _lastResult.Address,
                            Location = pos
                        });

                        // Move map
                        MyMap.MoveToRegion(MapSpan.FromCenterAndRadius(pos, Distance.FromKilometers(1)));
                    }
#endif

                    // Show save button
                    SaveBtn.IsVisible = true;

                    // Show details panel
                    DetailsPanel.IsVisible = true;
                    ResultName.Text = _lastResult.Name;
                    ResultAddress.Text = _lastResult.Address;
                    ResultRating.Text = $"⭐ {_lastResult.Rating:F1}";
                    ResultType.Text = $"🏷️ {_lastResult.Type}";
                    ResultOpenHours.Text = $"🕒 Open hours: {_lastResult.OpenTime:hh\\:mm} - {_lastResult.CloseTime:hh\\:mm}";

                    OpenHoursText.Text = $"🕒 Hours: {_lastResult.OpenTime:hh\\:mm} - {_lastResult.CloseTime:hh\\:mm}";
                    BookingText.Text = $"📅 Booking Expected: {(_lastResult.RequiresBooking ? "Required" : "No")}";
                    TicketText.Text = $"🎫 Ticket Policy: {(_lastResult.RequiresTicket ? "Required" : "No")}";

                    PhotosContainer.Children.Clear();
                    if (_lastResult.PhotoUrls != null && _lastResult.PhotoUrls.Any())
                    {
                        var photosJson = Uri.EscapeDataString(System.Text.Json.JsonSerializer.Serialize(_lastResult.PhotoUrls));
                        var details = Uri.EscapeDataString($"🕒 Open Hours: {_lastResult.OpenTime:hh\\:mm} - {_lastResult.CloseTime:hh\\:mm}\n📅 Requires Booking: {(_lastResult.RequiresBooking ? "Yes" : "No")}\n🎫 Requires Ticket: {(_lastResult.RequiresTicket ? "Yes" : "No")}");
                        var title = Uri.EscapeDataString(_lastResult.Name);

                        for (int i = 0; i < _lastResult.PhotoUrls.Count; i++)
                        {
                            var url = _lastResult.PhotoUrls[i];
                            var index = i;
                            var img = new Image
                            {
                                Source = url,
                                HeightRequest = 100,
                                WidthRequest = 100,
                                Aspect = Aspect.AspectFill
                            };
                            var tapGesture = new TapGestureRecognizer();
                            tapGesture.Tapped += async (s, e) => {
                                await Shell.Current.GoToAsync($"{nameof(SmartTravel.Maui.PhotoGalleryPage)}?photos={photosJson}&title={title}&details={details}&startIndex={index}");
                            };
                            img.GestureRecognizers.Add(tapGesture);
                            PhotosContainer.Children.Add(img);
                        }
                    }
                }
                else
                {
                    await DisplayAlertAsync("Prompt", "No related locations found", "OK");
                    DetailsPanel.IsVisible = false;
                    SaveBtn.IsVisible = false;
                }
            }
            else
            {
                await DisplayAlertAsync("Error", "Search request failed", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    // Save to database button clicked
    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (!Maui.AppState.Current.IsLoggedIn)
        {
            var confirm = await DisplayAlert("Authentication Required", "Please log in to save locations to your favorites.", "Log In", "Cancel");
            if (confirm)
            {
                Application.Current.MainPage = new NavigationPage(new LoginPage());
            }
            return;
        }

        if (_lastResult == null) return;

        var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";
        List<string> folders = new List<string> { "Default" };

        try
        {
            var responseFolders = await _httpClient.GetAsync($"api/favorites/folders?userId={userId}");
            if (responseFolders.IsSuccessStatusCode)
            {
                var serverFolders = await responseFolders.Content.ReadFromJsonAsync<List<string>>();
                if (serverFolders != null)
                {
                    var set = new HashSet<string>(serverFolders, StringComparer.OrdinalIgnoreCase);
                    if (!set.Contains("Default")) set.Add("Default");
                    folders = set.OrderBy(x => x).ToList();
                }
            }
        }
        catch { }

        folders.Add("New Folder...");

        string selectedFolder = await DisplayActionSheetAsync("Select Folder", "Cancel", null, folders.ToArray());

        if (string.IsNullOrEmpty(selectedFolder) || selectedFolder == "Cancel")
        {
            return;
        }

        if (selectedFolder == "New Folder...")
        {
            string newFolder = await DisplayPromptAsync("New Folder", "Please enter folder name:");
            if (string.IsNullOrWhiteSpace(newFolder))
            {
                return;
            }
            selectedFolder = newFolder;
        }

        var favorite = new
        {
            PlaceId = _lastResult.PlaceId,
            Name = _lastResult.Name,
            Latitude = _lastResult.Lat,
            Longitude = _lastResult.Lng,
            FormattedAddress = _lastResult.Address,
            FolderName = selectedFolder,
            UserId = Guid.Parse(userId),
            Type = _lastResult.Type,
            OpenTime = _lastResult.OpenTime,
            CloseTime = _lastResult.CloseTime,
            StayMinutes = _lastResult.StayMinutes,
            Rating = _lastResult.Rating,
            RequiresBooking = _lastResult.RequiresBooking,
            RequiresTicket = _lastResult.RequiresTicket,
            PhotoUrls = _lastResult.PhotoUrls
        };

        // Note: This calls the POST method of FavoritesController, not LocationController
        var response = await _httpClient.PostAsJsonAsync("api/location/favorite", favorite);
        if (response.IsSuccessStatusCode)
        {
            await DisplayAlertAsync("Success", "Location saved to database!", "OK");
            SaveBtn.IsVisible = false;
        }
        else
        {
            var err = await response.Content.ReadAsStringAsync();
            await DisplayAlertAsync("Failed", $"Already in favorites or server error: {err}", "OK");
        }
    }

    private new Task DisplayAlertAsync(string title, string message, string cancel)
    {
        return MainThread.IsMainThread 
            ? DisplayAlert(title, message, cancel) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayAlert(title, message, cancel));
    }

    private new Task<string> DisplayActionSheetAsync(string title, string cancel, string? destruction, params string[] buttons)
    {
        return MainThread.IsMainThread 
            ? DisplayActionSheet(title, cancel, destruction, buttons) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayActionSheet(title, cancel, destruction, buttons));
    }

    private new Task<string> DisplayPromptAsync(string title, string message)
    {
        return MainThread.IsMainThread
            ? DisplayPromptAsync(title, message, "OK", "Cancel")
            : MainThread.InvokeOnMainThreadAsync(() => DisplayPromptAsync(title, message, "OK", "Cancel"));
    }
}
