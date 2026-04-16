using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows.Input;
using SmartTravel.Maui.Database;
using SmartTravel.Maui.Models;
using SmartTravel.Shared.Models;

namespace SmartTravel.Maui;

public partial class LocalTripsPage : ContentPage
{
    private readonly LocalDb _localDb = new();
    public ObservableCollection<LocalTrip> Trips { get; set; } = new();

    public ICommand ViewTripCommand { get; }
    public ICommand DeleteTripCommand { get; }

    public LocalTripsPage()
    {
        InitializeComponent();
        BindingContext = this;
        TripsList.ItemsSource = Trips;

        ViewTripCommand = new Command<LocalTrip>(async (trip) => await ViewTrip(trip));
        DeleteTripCommand = new Command<LocalTrip>(async (trip) => await DeleteTrip(trip));
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadTrips();
    }

    private async Task LoadTrips()
    {
        var savedTrips = await _localDb.GetTripsAsync();
        Trips.Clear();
        foreach (var t in savedTrips)
        {
            Trips.Add(t);
        }
    }

    private async Task ViewTrip(LocalTrip trip)
    {
        try
        {
            await Shell.Current.GoToAsync($"{nameof(OfflineTripDetailsPage)}?tripId={trip.Id}&tripName={Uri.EscapeDataString(trip.TripName)}");
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"Could not load trip data: {ex.Message}", "OK");
        }
    }

    private async Task DeleteTrip(LocalTrip trip)
    {
        bool confirm = await DisplayAlert("Confirm", "Delete this offline trip?", "Yes", "No");
        if (confirm)
        {
            await _localDb.DeleteTripAsync(trip);
            Trips.Remove(trip);
        }
    }
}