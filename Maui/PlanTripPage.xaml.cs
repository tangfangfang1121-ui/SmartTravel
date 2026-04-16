using SmartTravel.Shared.Models;
using System.Collections.ObjectModel;
using System.Net.Http.Json;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

using System.Windows.Input;

namespace SmartTravel.Maui;

public partial class PlanTripPage : ContentPage
{
    private readonly HttpClient _httpClient = new HttpClient();
    public ObservableCollection<ItineraryDayGroup> PlannedItinerary { get; set; } = new();

    public ICommand ToggleTagsCommand { get; }
    public ICommand TogglePhotoCommand { get; }
    public ICommand ZoomImageCommand { get; }

    private int _suitabilityScore;
    public int SuitabilityScore
    {
        get => _suitabilityScore;
        set
        {
            _suitabilityScore = value;
            OnPropertyChanged(nameof(SuitabilityScore));
            OnPropertyChanged(nameof(SuitabilityColor));
            OnPropertyChanged(nameof(HasScore));
        }
    }
    public Color SuitabilityColor => SuitabilityScore >= 80 ? Colors.MediumSeaGreen : (SuitabilityScore >= 60 ? Colors.Orange : Colors.IndianRed);
    public bool HasScore => SuitabilityScore > 0;

#if !WINDOWS
    private Microsoft.Maui.Controls.Maps.Map? PlanMap;
#endif

    public PlanTripPage()
    {
        InitializeComponent();
        BindingContext = this;
        ItineraryList.ItemsSource = PlannedItinerary;
        StartDatePicker.Date = DateTime.Today;
        EndDatePicker.Date = DateTime.Today.AddDays(1);
        DailyStartTimePicker.Time = new TimeSpan(9, 0, 0);
        DailyEndTimePicker.Time = new TimeSpan(20, 0, 0);
        LunchTimePicker.Time = new TimeSpan(12, 0, 0);
        DinnerTimePicker.Time = new TimeSpan(18, 30, 0);
        TripStartTimePicker.Time = new TimeSpan(9, 0, 0);
        TripEndTimePicker.Time = new TimeSpan(18, 0, 0);
        TravelModePicker.SelectedIndex = 0; // Default driving

        ToggleTagsCommand = new Command<ItineraryItemDto>((item) =>
        {
            if (item != null)
            {
                item.ShowTags = !item.ShowTags;
            }
        });

        TogglePhotoCommand = new Command<ItineraryItemDto>((item) =>
        {
            if (item != null && item.HasPhoto)
            {
                item.ShowPhoto = !item.ShowPhoto;
            }
        });

        ZoomImageCommand = new Command<string>(async (url) =>
        {
            if (!string.IsNullOrEmpty(url))
            {
                var photosJson = Uri.EscapeDataString(System.Text.Json.JsonSerializer.Serialize(new[] { url }));
                await Shell.Current.GoToAsync($"{nameof(PhotoGalleryPage)}?photos={photosJson}&startIndex={0}");
            }
        });

#if !WINDOWS
        PlanMap = new Microsoft.Maui.Controls.Maps.Map();
        MapContainer.Content = PlanMap;
#endif
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadFolders();
    }

    private async Task LoadFolders()
    {
        try
        {
            var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";
            var response = await _httpClient.GetAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites/folders?userId={userId}");
            if (response.IsSuccessStatusCode)
            {
                var folders = await response.Content.ReadFromJsonAsync<List<string>>();
                FolderPicker.ItemsSource = folders;
                if (folders != null && folders.Count > 0)
                {
                    FolderPicker.SelectedIndex = 0;
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Failed to get folders: {ex.Message}", "OK");
        }
    }

    private async void OnFolderPickerChanged(object sender, EventArgs e)
    {
        if (FolderPicker.SelectedItem == null)
        {
            StartLocationPicker.ItemsSource = null;
            EndLocationPicker.ItemsSource = null;
            HotelLocationPicker.ItemsSource = null;
            return;
        }

        string folderName = FolderPicker.SelectedItem.ToString() ?? "";
        var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";

        try
        {
            var favResponse = await _httpClient.GetAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites?userId={userId}&folder={Uri.EscapeDataString(folderName)}");
            if (favResponse.IsSuccessStatusCode)
            {
                var favorites = await favResponse.Content.ReadFromJsonAsync<List<SmartTravel.Shared.Entities.FavoriteLocation>>();
                if (favorites != null)
                {
                    StartLocationPicker.ItemsSource = favorites;
                    EndLocationPicker.ItemsSource = favorites;
                    HotelLocationPicker.ItemsSource = favorites;
                }
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Failed to get folder locations: {ex.Message}", "OK");
        }
    }

    private async void OnPlanTripClicked(object sender, EventArgs e)
    {
        if (FolderPicker.SelectedItem == null)
        {
            await DisplayAlertAsync("Prompt", "Please select a folder first", "OK");
            return;
        }

        string folderName = FolderPicker.SelectedItem.ToString() ?? "";
        var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";

        LoadingIndicator.IsRunning = true;
        PlannedItinerary.Clear();

        try
        {
            // 1. Get all locations in this folder
            var favResponse = await _httpClient.GetAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites?userId={userId}&folder={Uri.EscapeDataString(folderName)}");
            if (!favResponse.IsSuccessStatusCode)
            {
                await DisplayAlertAsync("Error", "Failed to get folder locations", "OK");
                return;
            }

            var favorites = await favResponse.Content.ReadFromJsonAsync<List<SmartTravel.Shared.Entities.FavoriteLocation>>();
            if (favorites == null || favorites.Count == 0)
            {
                await DisplayAlertAsync("Prompt", "This folder has no locations", "OK");
                return;
            }

            // 2. Construct trip planning request
            var startDateTime = StartDatePicker.Date + TripStartTimePicker.Time;
            var endDateTime = EndDatePicker.Date + TripEndTimePicker.Time;

            var startLocation = StartLocationPicker.SelectedItem as SmartTravel.Shared.Entities.FavoriteLocation;
            var endLocation = EndLocationPicker.SelectedItem as SmartTravel.Shared.Entities.FavoriteLocation;
            var hotelLocation = HotelLocationPicker.SelectedItem as SmartTravel.Shared.Entities.FavoriteLocation;

            int globalStayMinutes = (int)Math.Round(GlobalStaySlider.Value);

            string travelMode = "driving";
            if (TravelModePicker.SelectedIndex == 1) travelMode = "transit";
            else if (TravelModePicker.SelectedIndex == 2) travelMode = "walking";
            else if (TravelModePicker.SelectedIndex == 3) travelMode = "bicycling";

            var request = new RouteRequest
            {
                StartTime = startDateTime,
                EndTime = endDateTime,
                DailyStartTime = DailyStartTimePicker.Time ?? TimeSpan.Zero,
                DailyEndTime = DailyEndTimePicker.Time ?? TimeSpan.Zero,
                LunchTime = LunchTimePicker.Time,
                DinnerTime = DinnerTimePicker.Time,
                StartLocation = startLocation?.Name,
                EndLocation = endLocation?.Name,
                HotelLocation = hotelLocation?.Name,
                UserId = userId,
                FolderName = folderName,
                TravelMode = travelMode,
                Locations = favorites.Select(f => new LocationDto(
                     f.Name, f.Latitude, f.Longitude, f.Type, f.OpenTime, f.CloseTime, globalStayMinutes, f.Rating, f.RequiresBooking, f.RequiresTicket, f.PhotoUrls)).ToList()
            };

            // 3. Call backend planning API
            var planResponse = await _httpClient.PostAsJsonAsync($"{Maui.ApiConfig.BaseUrl}/api/Route/optimize", request);
            if (planResponse.IsSuccessStatusCode)
            {
                var result = await planResponse.Content.ReadFromJsonAsync<PlanResponse>();
                if (result?.Itinerary != null && result.Itinerary.Count > 0)
                {
                    SuitabilityScore = result.SuitabilityScore;
                    var grouped = result.Itinerary.GroupBy(i => i.ArrivalTime.Date);
                    foreach (var group in grouped)
                    {
                        PlannedItinerary.Add(new ItineraryDayGroup(group.Key.ToString("yyyy-MM-dd (dddd)", new System.Globalization.CultureInfo("en-US")), group));
                    }

                    // --- New: Update map link ---
                    UpdateMapDisplay(result.Itinerary);
                }
            }
            else
            {
                var err = await planResponse.Content.ReadAsStringAsync();
                await DisplayAlertAsync("Planning failed", err, "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error occurred", ex.Message, "OK");
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadFolders();
    }

    private async void OnSaveTripOfflineClicked(object sender, EventArgs e)
    {
        if (PlannedItinerary == null || PlannedItinerary.Count == 0)
        {
            await DisplayAlert("Prompt", "No planned trip to save.", "OK");
            return;
        }

        try
        {
            string folderName = FolderPicker.SelectedItem?.ToString() ?? "My Trip";
            string tripName = $"{folderName} ({StartDatePicker.Date:MMM dd})";

            // Flatten groups back to list
            var flatList = PlannedItinerary.SelectMany(g => g).ToList();
            var payload = new PlanResponse {
                SuitabilityScore = SuitabilityScore,
                Itinerary = flatList
            };
            var json = System.Text.Json.JsonSerializer.Serialize(payload);

            var db = new SmartTravel.Maui.Database.LocalDb();
            var newTrip = new SmartTravel.Maui.Models.LocalTrip
            {
                RouteId = Guid.NewGuid().ToString(),
                TripName = tripName,
                RouteDataJson = json,
                SavedAt = DateTime.Now
            };

            await db.SaveTripAsync(newTrip);
            await DisplayAlert("Success", "Trip saved successfully for offline viewing.", "OK");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Could not save offline trip: {ex.Message}", "OK");
        }
    }

    private new Task DisplayAlertAsync(string title, string message, string cancel)
    {
        return Application.Current?.Windows[0].Page?.DisplayAlertAsync(title, message, cancel) ?? Task.CompletedTask;
    }

    private void UpdateMapDisplay(List<ItineraryItemDto> itinerary)
    {
        if (itinerary == null || itinerary.Count == 0) return;

#if !WINDOWS
        // Only operate native Map reference on non-Windows platforms
        if (PlanMap != null)
        {
            PlanMap.Pins.Clear();
            foreach (var item in itinerary)
            {
                if (item.Location != null)
                {
                    PlanMap.Pins.Add(new Pin
                    {
                        Label = item.Name,
                        Location = new Location(item.Location.Lat, item.Location.Lon),
                        Type = PinType.Place,
                        Address = item.ArrivalTime.ToString("HH:mm")
                    });
                }
            }

            // Move map center to the first stop
            var first = itinerary.First().Location;
            if (first != null)
            {
                PlanMap.MoveToRegion(MapSpan.FromCenterAndRadius(new Location(first.Lat, first.Lon), Distance.FromKilometers(3)));
            }
        }
#endif
    }
}

public class PlanResponse
{
    public List<ItineraryItemDto> Itinerary { get; set; } = new();
    public int SuitabilityScore { get; set; }
}

public class ItineraryDayGroup : List<ItineraryItemDto>
{
    public string DateString { get; set; }
    public ItineraryDayGroup(string dateString, IEnumerable<ItineraryItemDto> items) : base(items)
    {
        DateString = dateString;
    }
}
