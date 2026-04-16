using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTravel.Api.Data;      // Reference your DbContext
using SmartTravel.Api.Services;
using SmartTravel.Shared.Entities; // Reference entities
using SmartTravel.Shared.Models;

namespace SmartTravel.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RouteController : ControllerBase
{
    private readonly AppDbContext _context;

    // Inject database context via constructor
    public RouteController(AppDbContext context)
    {
        _context = context;
    }

    [HttpPost("optimize")]
    public async Task<IActionResult> Optimize([FromBody] RouteRequest request, [FromServices] RouteService routeService)
    {
        var locations = request.Locations;

        // If frontend didn't pass Locations, but passed UserId and FolderName, read from database
        if ((locations == null || !locations.Any()) && !string.IsNullOrEmpty(request.UserId) && !string.IsNullOrEmpty(request.FolderName))
        {
            if (Guid.TryParse(request.UserId, out var userIdGuid))
            {
                var favorites = await _context.FavoriteLocations
                    .Where(f => f.UserId == userIdGuid && f.FolderName == request.FolderName)
                    .ToListAsync();

                locations = favorites.Select(f => new LocationDto(
                    f.Name, f.Latitude, f.Longitude, f.Type, f.OpenTime, f.CloseTime, f.StayMinutes, f.Rating, f.RequiresBooking, f.RequiresTicket, f.PhotoUrls
                )).ToList();
            }
        }

        // 1. Basic validation
        if (locations == null || !locations.Any())
            return BadRequest("Please provide at least one location, or provide valid folder information.");

        try
        {
            // 2. Call the new algorithm we just wrote
            // Assume start time is the time in request, if not default to now
            var startTime = request.StartTime ?? DateTime.Now;
            var smartItinerary = await routeService.GenerateSmartItineraryAsync(
                locations, 
                startTime, 
                request.EndTime, 
                request.DailyStartTime,
                request.DailyEndTime,
                request.StartLocation, 
                request.EndLocation,
                request.HotelLocation,
                request.TravelMode,
                request.LunchTime,
                request.DinnerTime
            );

            // 3. (Optional) Here you can save the planned itinerary to database as user's history
            // _context.Itineraries.Add(...);
            // await _context.SaveChangesAsync();

            // Calculate suitability score
            int score = 100;
            var visitedNames = smartItinerary.Where(i => i.Location != null && 
                                (string.IsNullOrEmpty(i.Notes) || (!i.Notes.Contains("cannot visit") && !i.Notes.Contains("continuously closed") && !i.Notes.Contains("Exceeds trip end time"))))
                                .Select(i => i.Location!.Name)
                                .ToHashSet();

            // Deduct for unvisited attractions
            int unvisitedCount = locations.Count(l => !visitedNames.Contains(l.Name) && l.Name != request.StartLocation && l.Name != request.EndLocation && l.Name != request.HotelLocation);
            score -= (unvisitedCount * 15);

            // Deduct for warnings (like closing soon, booking required)
            int warningCount = smartItinerary.Count(i => !string.IsNullOrEmpty(i.Notes) && i.Notes.Contains("⚠️") && !i.Notes.Contains("cannot visit"));
            score -= (warningCount * 5);

            // Bonus for high rated places
            int highRated = smartItinerary.Count(i => i.Location != null && i.Location.Rating >= 4.5 && visitedNames.Contains(i.Location.Name));
            score += (highRated * 2);

            if (score > 100) score = 100;
            if (score < 10) score = 10;

            // 4. Return richer data to frontend
            return Ok(new
            {
                PlanName = $"Trip to {smartItinerary.FirstOrDefault()?.Name} Area",
                GeneratedAt = DateTime.Now,
                Itinerary = smartItinerary,
                SuitabilityScore = score,
                Summary = new
                {
                    TotalStops = smartItinerary.Count,
                    EstimatedFinishTime = smartItinerary.LastOrDefault()?.DepartureTime
                },
                Suggestions = new List<string> {
                "Order optimized based on open hours",
                "Please note some attractions may require advance booking"
            }
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Algorithm execution error: {ex.Message}");
        }
    }
}