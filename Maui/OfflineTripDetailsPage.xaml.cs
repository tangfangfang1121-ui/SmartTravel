using System.Collections.ObjectModel;
using System.Text.Json;
using SmartTravel.Shared.Models;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;
using SmartTravel.Maui.Database;
using System.Windows.Input;

namespace SmartTravel.Maui;

[QueryProperty(nameof(TripId), "tripId")]
[QueryProperty(nameof(TripName), "tripName")]
public partial class OfflineTripDetailsPage : ContentPage
{
    private string _tripDataJson;
    private string _tripId;
    public string TripId
    {
        get => _tripId;
        set
        {
            _tripId = value;
            LoadTripFromDb();
        }
    }
    private string _tripName;
    public string TripName
    {
        get => _tripName;
        set
        {
            _tripName = Uri.UnescapeDataString(value);
            TripTitle.Text = _tripName;
        }
    }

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

    public OfflineTripDetailsPage()
    {
        InitializeComponent();
        BindingContext = this;
        ItineraryList.ItemsSource = PlannedItinerary;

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

    private async void LoadTripFromDb()
    {
        if (int.TryParse(_tripId, out int id))
        {
            LocalDb db = new LocalDb();
            var trips = await db.GetTripsAsync();
            var trip = trips.FirstOrDefault(t => t.Id == id);

            if (trip != null)
            {
                _tripDataJson = trip.RouteDataJson;
                LoadData();
            }
        }
    }

    private void LoadData()
    {
        try
        {
            // First try to deserialize as PlanResponse (new format which has Score and Items)
            PlanResponse planResponse = null;
            try
            {
                planResponse = JsonSerializer.Deserialize<PlanResponse>(_tripDataJson);
            }
            catch
            {
                // Ignored, might be old format
            }

            List<ItineraryItemDto> itinerary = null;

            if (planResponse != null && planResponse.Itinerary != null && planResponse.Itinerary.Count > 0)
            {
                SuitabilityScore = planResponse.SuitabilityScore;
                itinerary = planResponse.Itinerary;
            }
            else
            {
                // Fallback to old format if reading previously saved local trip
                itinerary = JsonSerializer.Deserialize<List<ItineraryItemDto>>(_tripDataJson);
            }

            if (itinerary != null && itinerary.Count > 0)
            {
                PlannedItinerary.Clear();
                var grouped = itinerary.GroupBy(i => i.ArrivalTime.Date);
                foreach (var group in grouped)
                {
                    PlannedItinerary.Add(new ItineraryDayGroup(group.Key.ToString("yyyy-MM-dd (dddd)", new System.Globalization.CultureInfo("en-US")), group));
                }

                UpdateMapDisplay(itinerary);
            }
        }
        catch (Exception ex)
        {
            DisplayAlert("Error", "Failed to deserialize plan.", "OK");
        }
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