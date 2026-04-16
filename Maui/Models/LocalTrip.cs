using SQLite;

namespace SmartTravel.Maui.Models;

public class LocalTrip
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string RouteId { get; set; }
    public string TripName { get; set; }

    // Store JSON representation of the route data for offline viewing
    public string RouteDataJson { get; set; }

    public DateTime SavedAt { get; set; }
}