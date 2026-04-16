namespace SmartTravel.Shared.Models;

public class RouteRequest
{
    public List<LocationDto> Locations { get; set; } = new();

    // Note the question mark here, indicating this time is optional
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }

    public TimeSpan DailyStartTime { get; set; }
    public TimeSpan DailyEndTime { get; set; }

    public TimeSpan? LunchTime { get; set; }
    public TimeSpan? DinnerTime { get; set; }

    public string? StartLocation { get; set; }
    public string? EndLocation { get; set; }
    public string? HotelLocation { get; set; }

    public string? UserId { get; set; }
    public string? FolderName { get; set; }
    public string TravelMode { get; set; } = "driving"; // driving, transit, walking, bicycling
}