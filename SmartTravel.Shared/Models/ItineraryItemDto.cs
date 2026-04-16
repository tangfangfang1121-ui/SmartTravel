using System.Text.Json.Serialization;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SmartTravel.Shared.Models;

public class ItineraryItemDto : INotifyPropertyChanged
{
    public string Name { get; set; } = string.Empty;
    public DateTime ArrivalTime { get; set; }
    public int StayMinutes { get; set; }
    public DateTime DepartureTime { get; set; }
    public string Notes { get; set; } = string.Empty;
    public int TravelTimeMinutes { get; set; }
    public string TravelMode { get; set; } = string.Empty;

    // Include the original location information so the frontend can open it to see details
    public LocationDto? Location { get; set; }

    [JsonIgnore]
    public string PlaceName => Name;

    [JsonIgnore]
    public string FormattedTime => $"{ArrivalTime:HH:mm} - {DepartureTime:HH:mm}";

    [JsonIgnore]
    public bool HasTransit => Notes == "Traffic";

    [JsonIgnore]
    public string TransitInfo => HasTransit ? $"Travel Mode: {TravelMode} | Time: {TravelTimeMinutes} mins" : string.Empty;

    [JsonIgnore]
    public bool HasWarning => !string.IsNullOrEmpty(Notes) && Notes.Contains("⚠️");

    [JsonIgnore]
    public string WarningMessage => HasWarning ? Notes.Replace("⚠️", "").Trim() : string.Empty;

    [JsonIgnore]
    public double Rating => Location?.Rating ?? 0.0;

    [JsonIgnore]
    public bool HasRating => Rating > 0;

    [JsonIgnore]
    public string Tags
    {
        get
        {
            if (Location == null) return string.Empty;
            
            var tags = new List<string>();
            tags.Add(Location.Type);
            
            if (Location.RequiresBooking) tags.Add("Booking Required");
            if (Location.RequiresTicket) tags.Add("Ticket Required");
            
            return string.Join(" | ", tags);
        }
    }

    [JsonIgnore]
    public bool HasTags => !string.IsNullOrEmpty(Tags);

    private bool _showTags;
    [JsonIgnore]
    public bool ShowTags
    {
        get => _showTags;
        set
        {
            if (_showTags != value)
            {
                _showTags = value;
                OnPropertyChanged();
            }
        }
    }

    [JsonIgnore]
    public string? FirstPhotoUrl => Location?.PhotoUrls?.FirstOrDefault();

    [JsonIgnore]
    public bool HasPhoto => !string.IsNullOrEmpty(FirstPhotoUrl);

    private bool _showPhoto;
    [JsonIgnore]
    public bool ShowPhoto
    {
        get => _showPhoto;
        set
        {
            if (_showPhoto != value)
            {
                _showPhoto = value;
                OnPropertyChanged();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}