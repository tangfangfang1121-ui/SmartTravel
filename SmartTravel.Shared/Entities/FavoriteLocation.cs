using System.ComponentModel.DataAnnotations;

namespace SmartTravel.Shared.Entities;

public class FavoriteLocation
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    // Associated user
    public Guid UserId { get; set; }

    // Unique identifier from Google (very important for deduplication)
    [Required]
    public string PlaceId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;
    public string FormattedAddress { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }

    // Newly added location detail fields
    public string Type { get; set; } = "Point";
    public TimeSpan OpenTime { get; set; } = new TimeSpan(9, 0, 0);
    public TimeSpan CloseTime { get; set; } = new TimeSpan(18, 0, 0);
    public int StayMinutes { get; set; } = 60;
    public double Rating { get; set; } = 0.0;
    public bool RequiresBooking { get; set; }
    public bool RequiresTicket { get; set; }
    public List<string>? PhotoUrls { get; set; }

    // Allow users to group favorites into different folders, e.g.: "Default", "LondonTrip", "Museums"
    // Default is "Default", frontend can pass custom folder name
    public string FolderName { get; set; } = "Default";

    public DateTime SavedAt { get; set; } = DateTime.UtcNow;

    public Guid? FavoriteFolderId { get; set; }

    [System.Text.Json.Serialization.JsonIgnore]
    public FavoriteFolder? Folder { get; set; }
}