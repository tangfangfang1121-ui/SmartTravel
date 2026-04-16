using SQLite;
using SmartTravel.Maui.Models;

namespace SmartTravel.Maui.Database;

public class LocalDb
{
    private SQLiteAsyncConnection _database;

    public LocalDb()
    {
    }

    async Task Init()
    {
        if (_database is not null)
            return;

        _database = new SQLiteAsyncConnection(Constants.DatabasePath, Constants.Flags);
        var result = await _database.CreateTableAsync<LocalTrip>();
    }

    public async Task<List<LocalTrip>> GetTripsAsync()
    {
        await Init();
        return await _database.Table<LocalTrip>().OrderByDescending(t => t.SavedAt).ToListAsync();
    }

    public async Task<LocalTrip> GetTripAsync(string routeId)
    {
        await Init();
        return await _database.Table<LocalTrip>().Where(i => i.RouteId == routeId).FirstOrDefaultAsync();
    }

    public async Task<int> SaveTripAsync(LocalTrip item)
    {
        await Init();
        var existing = await _database.Table<LocalTrip>().Where(i => i.RouteId == item.RouteId).FirstOrDefaultAsync();

        if (existing != null)
        {
            item.Id = existing.Id;
            return await _database.UpdateAsync(item);
        }
        else
        {
            return await _database.InsertAsync(item);
        }
    }

    public async Task<int> DeleteTripAsync(LocalTrip item)
    {
        await Init();
        return await _database.DeleteAsync(item);
    }
}

public static class Constants
{
    public const string DatabaseFilename = "SmartTravelSQLite.db3";

    public const SQLite.SQLiteOpenFlags Flags =
        // open the database in read/write mode
        SQLite.SQLiteOpenFlags.ReadWrite |
        // create the database if it doesn't exist
        SQLite.SQLiteOpenFlags.Create |
        // enable multi-threaded database access
        SQLite.SQLiteOpenFlags.SharedCache;

    public static string DatabasePath =>
        Path.Combine(FileSystem.AppDataDirectory, DatabaseFilename);
}