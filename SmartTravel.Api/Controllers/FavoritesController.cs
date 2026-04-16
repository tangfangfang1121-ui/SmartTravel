using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartTravel.Api.Data;
using SmartTravel.Shared.Entities;

namespace SmartTravel.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FavoritesController : ControllerBase
{
    private readonly AppDbContext _context;

    public FavoritesController(AppDbContext context)
    {
        _context = context;
    }

    // 1. Get all favorites (GET: api/favorites)
    [HttpGet]
    public async Task<ActionResult<IEnumerable<FavoriteLocation>>> GetFavorites()
    {
        // Can filter by userId and folder via querystring
        var userIdQuery = HttpContext.Request.Query["userId"].FirstOrDefault();
        var folderQuery = HttpContext.Request.Query["folder"].FirstOrDefault();

        var q = _context.FavoriteLocations.AsQueryable();
        if (Guid.TryParse(userIdQuery, out var userId))
            q = q.Where(f => f.UserId == userId);
        if (!string.IsNullOrWhiteSpace(folderQuery))
            q = q.Where(f => f.FolderName == folderQuery);

        return await q.ToListAsync();
    }

    // 1.c Check if a user has favorited a placeId (GET: api/favorites/exists?userId=...&placeId=...)
    [HttpGet("exists")]
    public async Task<ActionResult<bool>> Exists([FromQuery] Guid userId, [FromQuery] string placeId, [FromQuery] string? folder)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(placeId))
            return BadRequest("userId and placeId are required");

        var folderName = string.IsNullOrWhiteSpace(folder) ? "Default" : folder;
        var exists = await _context.FavoriteLocations.AnyAsync(f => f.UserId == userId && f.PlaceId == placeId && f.FolderName == folderName);
        return Ok(exists);
    }

    // 1.b Get single favorite (GET: api/favorites/{id})
    [HttpGet("{id}")]
    public async Task<ActionResult<FavoriteLocation>> GetFavorite(Guid id)
    {
        var favorite = await _context.FavoriteLocations.FindAsync(id);
        if (favorite == null) return NotFound();
        return favorite;
    }

    // 2. Add favorite (POST: api/favorites)
    [HttpPost]
    public async Task<ActionResult<FavoriteLocation>> PostFavorite(FavoriteLocation favorite)
    {
        // Simple duplication check (using the Index you wrote in Context)
        if (favorite == null) return BadRequest("Invalid favorite item");

        // If caller didn't pass UserId, use fixed GUID for demo (should get from Token in production)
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

        if (exists)
            return Conflict("This location is already in favorites");

        _context.FavoriteLocations.Add(favorite);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException dbEx)
        {
            // If unique constraint conflict, return 409; otherwise throw details
            // Check if InnerException messages contain constraint keywords (database specific)
            var msg = dbEx.InnerException?.Message ?? dbEx.Message;
            if (!string.IsNullOrEmpty(msg) && (msg.Contains("unique") || msg.Contains("UNIQUE") || msg.Contains("duplicate") || msg.Contains("violat")))
            {
                return Conflict("This location is already in favorites");
            }

            // Unrecognized database error, return 500 with brief info
            return StatusCode(500, $"Database error occurred while saving favorite: {dbEx.Message}");
        }

        return CreatedAtAction(nameof(GetFavorite), new { id = favorite.Id }, favorite);
    }

    // 3. Delete favorite (DELETE: api/favorites/5)
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFavorite(Guid id)
    {
        var favorite = await _context.FavoriteLocations.FindAsync(id);
        if (favorite == null) return NotFound();

        _context.FavoriteLocations.Remove(favorite);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    // 1.d Get all folder names for a user (GET: api/favorites/folders?userId=...)
    [HttpGet("folders")]
    public async Task<ActionResult<IEnumerable<string>>> GetFolders([FromQuery] Guid userId)
    {
        if (userId == Guid.Empty)
            return BadRequest("userId is required");

        // Request favorite folders from the DbContext
        var folders = await _context.FavoriteFolders
            .Where(f => f.UserId == userId)
            .OrderBy(f => f.Name)
            .Select(f => f.Name)
            .ToListAsync();

        if (!folders.Contains("Default"))
            folders.Insert(0, "Default");

        return Ok(folders);
    }

    // 1.e Create empty folder (POST: api/favorites/folders)
    [HttpPost("folders")]
    public async Task<IActionResult> CreateFolder([FromQuery] Guid userId, [FromQuery] string folderName)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(folderName))
            return BadRequest("Invalid parameters");

        var exists = await _context.FavoriteFolders
            .AnyAsync(f => f.UserId == userId && f.Name == folderName);

        if (exists)
            return Conflict("Folder already exists");

        var folder = new FavoriteFolder
        {
            UserId = userId,
            Name = folderName
        };

        _context.FavoriteFolders.Add(folder);
        await _context.SaveChangesAsync();

        return Ok(folder);
    }

    // 4. Rename folder (PUT: api/favorites/folders/rename)
    [HttpPut("folders/rename")]
    public async Task<IActionResult> RenameFolder([FromQuery] Guid userId, [FromQuery] string oldName, [FromQuery] string newName)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(oldName) || string.IsNullOrWhiteSpace(newName))
            return BadRequest("Invalid parameters");

        var oldFolder = await _context.FavoriteFolders
            .Include(f => f.Locations)
            .FirstOrDefaultAsync(f => f.UserId == userId && f.Name == oldName);

        if (oldFolder == null)
            return NotFound("Folder not found");

        var newFolder = await _context.FavoriteFolders
            .Include(f => f.Locations)
            .FirstOrDefaultAsync(f => f.UserId == userId && f.Name == newName);

        if (newFolder == null)
        {
            // Simple rename
            oldFolder.Name = newName;
            // Update locations' FolderName for consistency (if we keep FolderName property)
            foreach (var loc in oldFolder.Locations)
            {
                loc.FolderName = newName;
            }
        }
        else
        {
            // Merge
            foreach (var loc in oldFolder.Locations)
            {
                // check if newFolder already has this PlaceId
                if (!newFolder.Locations.Any(l => l.PlaceId == loc.PlaceId))
                {
                    loc.FavoriteFolderId = newFolder.Id;
                    loc.FolderName = newName;
                }
                else
                {
                    // Duplicate in target, remove from old
                    _context.FavoriteLocations.Remove(loc);
                }
            }
            // Remove old folder
            _context.FavoriteFolders.Remove(oldFolder);
        }

        await _context.SaveChangesAsync();
        return Ok($"Rename successful");
    }

    // 5. Delete entire folder (DELETE: api/favorites/folders)
    [HttpDelete("folders")]
    public async Task<IActionResult> DeleteFolder([FromQuery] Guid userId, [FromQuery] string folderName)
    {
        if (userId == Guid.Empty || string.IsNullOrWhiteSpace(folderName))
            return BadRequest("Invalid parameters");

        var folder = await _context.FavoriteFolders
            .FirstOrDefaultAsync(f => f.UserId == userId && f.Name == folderName);

        if (folder == null)
            return NotFound("Folder does not exist or is already empty");

        _context.FavoriteFolders.Remove(folder);
        // Cascade delete will remove Locations
        await _context.SaveChangesAsync();

        return Ok($"Deleted folder {folderName}");
    }
}