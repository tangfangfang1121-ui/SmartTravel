using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTravel.Api.Data;
using SmartTravel.Shared.Entities;
using System.Net.Http.Json;

namespace SmartTravel.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LocationController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly string _googleApiKey = "AIzaSyArvNewQ82fdVUMy7mfr6Kuzgz0B3VGOO4"; // Your API key

    public LocationController(AppDbContext context)
    {
        _context = context;
    }

    // 1. Real search function: Call Google Places API
    [HttpGet("search")]
    public async Task<IActionResult> Search(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return BadRequest("Query is empty");

        // Build request URL (Text Search)
        string url = $"https://maps.googleapis.com/maps/api/place/textsearch/json?query={Uri.EscapeDataString(query)}&key={_googleApiKey}&language=en";

        try
        {
            using var client = new HttpClient();
            var response = await client.GetAsync(url);

            if (!response.IsSuccessStatusCode) return StatusCode(500, "Google API Error");

            var data = await response.Content.ReadFromJsonAsync<GooglePlaceResponse>();

            if (data?.Results == null || !data.Results.Any())
                return Ok(new List<object>());

            var topResult = data.Results.First();

            // Make a follow-up call to Place Details to get up to 10 photos
            string detailsUrl = $"https://maps.googleapis.com/maps/api/place/details/json?place_id={topResult.Place_Id}&fields=photos&key={_googleApiKey}&language=en";
            var detailsResponse = await client.GetAsync(detailsUrl);
            if (detailsResponse.IsSuccessStatusCode)
            {
                var detailsData = await detailsResponse.Content.ReadFromJsonAsync<GooglePlaceDetailsResponse>();
                if (detailsData?.Result?.Photos != null)
                {
                    topResult.Photos = detailsData.Result.Photos;
                }
            }

            // Convert to concise DTO to return to frontend
            var results = data.Results.Select(r => new SmartTravel.Shared.Models.LocationSearchResult
            {
                PlaceId = r.Place_Id,
                Name = r.Name,
                Lat = r.Geometry.Location.Lat,
                Lng = r.Geometry.Location.Lng,
                Address = r.Formatted_Address,
                Rating = r.Rating ?? 0.0,
                Type = r.Types != null && r.Types.Any() ? r.Types.First() : "Point",
                OpenTime = new TimeSpan(9, 0, 0),
                CloseTime = new TimeSpan(18, 0, 0),
                StayMinutes = 60,
                RequiresBooking = false,
                RequiresTicket = false,
                PhotoUrls = r.Photos != null ? r.Photos.Take(5).Select(p => $"https://maps.googleapis.com/maps/api/place/photo?maxwidth=400&photo_reference={p.Photo_Reference}&key={_googleApiKey}").ToList() : new List<string>()
            }).ToList();

            return Ok(results);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"Internal server error: {ex.Message}");
        }
    }

    // 2. Favorite function: Keep unchanged, save data to database
    [HttpPost("favorite")]
    public async Task<IActionResult> SaveToFavorite([FromBody] FavoriteLocation favorite)
    {
        if (favorite.UserId == Guid.Empty)
            favorite.UserId = Guid.Parse("00000000-0000-0000-0000-000000000001");

        if (string.IsNullOrWhiteSpace(favorite.FolderName))
            favorite.FolderName = "Default";

        // Find or create folder in FavoriteFolders table
        var folder = await _context.FavoriteFolders
            .FirstOrDefaultAsync(f => f.UserId == favorite.UserId && f.Name == favorite.FolderName);

        if (folder == null)
        {
            folder = new FavoriteFolder
            {
                UserId = favorite.UserId,
                Name = favorite.FolderName
            };
            _context.FavoriteFolders.Add(folder);
            await _context.SaveChangesAsync(); // Save to get Id
        }

        favorite.FavoriteFolderId = folder.Id;

        var exists = await _context.FavoriteLocations
            .AnyAsync(f => f.UserId == favorite.UserId && f.PlaceId == favorite.PlaceId && f.FolderName == favorite.FolderName);

        if (exists) return BadRequest("This location is already in your favorites.");

        _context.FavoriteLocations.Add(favorite);
        await _context.SaveChangesAsync();
        return Ok(favorite);
    }
}

// Define classes to receive Google JSON
public class GooglePlaceResponse { public List<GoogleResult> Results { get; set; } }
public class GoogleResult
{
    [System.Text.Json.Serialization.JsonPropertyName("place_id")]
    public string Place_Id { get; set; }
    public string Name { get; set; }
    [System.Text.Json.Serialization.JsonPropertyName("formatted_address")]
    public string Formatted_Address { get; set; }
    public Geometry Geometry { get; set; }
    public double? Rating { get; set; }
    public List<string>? Types { get; set; }
    public List<GooglePhoto>? Photos { get; set; }
}
public class GooglePhoto { 
    [System.Text.Json.Serialization.JsonPropertyName("photo_reference")]
    public string Photo_Reference { get; set; } 
}
public class Geometry { public LocationData Location { get; set; } }
public class LocationData { public double Lat { get; set; } public double Lng { get; set; } }

public class GooglePlaceDetailsResponse { public GoogleDetailsResult Result { get; set; } }
public class GoogleDetailsResult { public List<GooglePhoto>? Photos { get; set; } }