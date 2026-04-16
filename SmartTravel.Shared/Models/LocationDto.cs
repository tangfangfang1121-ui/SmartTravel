namespace SmartTravel.Shared.Models;

public record LocationDto(
    string Name,
    double Lat,
    double Lon,
    string Type,
    TimeSpan OpenTime,
    TimeSpan CloseTime,
    int StayMinutes, 
    double Rating,
    bool RequiresBooking,  // Whether booking is required
    bool RequiresTicket,   // Whether ticket is required
    List<string>? PhotoUrls = null // Optional photo URLs
); 

public class LocationSearchResult
{
    public string PlaceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public double Lat { get; set; }
    public double Lng { get; set; }
    public string Type { get; set; } = "Point";
    public TimeSpan OpenTime { get; set; } = new TimeSpan(9, 0, 0);
    public TimeSpan CloseTime { get; set; } = new TimeSpan(18, 0, 0);
    public int StayMinutes { get; set; } = 60;
    public double Rating { get; set; } = 0.0;
    public bool RequiresBooking { get; set; }
    public bool RequiresTicket { get; set; }
    public List<string>? PhotoUrls { get; set; }
}
