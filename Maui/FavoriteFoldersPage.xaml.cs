using System.Collections.ObjectModel;
using System.Net.Http.Json;
using System.Windows.Input;

namespace SmartTravel.Maui;

public partial class FavoriteFoldersPage : ContentPage
{
    private readonly HttpClient _httpClient = new HttpClient();
    public ObservableCollection<string> Folders { get; set; } = new();

    public ICommand RefreshCommand { get; }
    
    private bool _isRefreshing;
    public bool IsRefreshing
    {
        get => _isRefreshing;
        set
        {
            _isRefreshing = value;
            OnPropertyChanged();
        }
    }

    private bool _isEmpty;
    public bool IsEmpty
    {
        get => _isEmpty;
        set
        {
            _isEmpty = value;
            OnPropertyChanged();
        }
    }

    public FavoriteFoldersPage()
    {
        InitializeComponent();
        BindingContext = this;
        RefreshCommand = new Command(async () => await LoadFolders());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadFolders();
    }

    private async Task LoadFolders()
    {
        try
        {
            IsRefreshing = true;
            // Fixed user ID for demo
            var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";
            var response = await _httpClient.GetAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites/folders?userId={userId}");

            if (response.IsSuccessStatusCode)
            {
                var serverFolders = await response.Content.ReadFromJsonAsync<List<string>>() ?? new List<string>();

                // Temporary debug
                System.Diagnostics.Debug.WriteLine($"[LoadFolders] Fetched: {string.Join(",", serverFolders)}");
                // await DisplayAlert("Debug", $"API Returned {serverFolders.Count} folders: " + string.Join(", ", serverFolders), "OK");

                // Merge Default and remove duplicates
                var allFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Default" };
                foreach (var f in serverFolders)
                {
                    if (!string.IsNullOrWhiteSpace(f))
                        allFolders.Add(f);
                }

                Folders.Clear();
                foreach (var f in allFolders)
                {
                    Folders.Add(f);
                }

                IsEmpty = Folders.Count == 0;
                FoldersList.ItemsSource = Folders;
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to get favorites list", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Connection failed: {ex.Message}", "OK");
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async void OnFolderSelected(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is string folderName)
        {
            // Clear selection immediately
            if (sender is CollectionView cv) cv.SelectedItem = null;

            // Navigate to details page and pass parameters
            var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";
            
            if (MainThread.IsMainThread)
            {
                await Shell.Current.GoToAsync($"{nameof(FavoritesPage)}?folder={Uri.EscapeDataString(folderName)}&userId={userId}");
            }
            else
            {
                await MainThread.InvokeOnMainThreadAsync(async () => 
                {
                    await Shell.Current.GoToAsync($"{nameof(FavoritesPage)}?folder={Uri.EscapeDataString(folderName)}&userId={userId}");
                });
            }
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadFolders();
    }

    private async void OnMoreOptionsClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is string folderName)
        {
            var action = await DisplayActionSheetAsync($"Action: {folderName}", "Cancel", null, "Rename", "Delete");
            if (action == "Rename")
            {
                await RenameFolder(folderName);
            }
            else if (action == "Delete")
            {
                await DeleteFolder(folderName);
            }
        }
    }

    private async Task RenameFolder(string oldName)
    {
        string newName = await DisplayPromptAsync("Rename", $"Rename '{oldName}' to:", initialValue: oldName);
        if (string.IsNullOrWhiteSpace(newName) || newName == oldName) return;

        try
        {
            var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";
            var response = await _httpClient.PutAsync(
$"{Maui.ApiConfig.BaseUrl}/api/favorites/folders/rename?userId={userId}&oldName={Uri.EscapeDataString(oldName)}&newName={Uri.EscapeDataString(newName)}", 
                null);

            if (response.IsSuccessStatusCode)
            {
                await LoadFolders(); // Refresh list
            }
            else
            {
                var err = await response.Content.ReadAsStringAsync();
                await DisplayAlertAsync("Error", $"Rename failed: {err}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    private async Task DeleteFolder(string folderName)
    {
        bool confirm = await DisplayAlertAsync("Confirm Delete", $"Are you sure you want to delete the folder '{folderName}'?\nThis action will delete all favorite locations in it!", "Delete", "Cancel");
        if (!confirm) return;

        try
        {
            var userId = Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001";
            var response = await _httpClient.DeleteAsync(
$"{Maui.ApiConfig.BaseUrl}/api/favorites/folders?userId={userId}&folderName={Uri.EscapeDataString(folderName)}");

            if (response.IsSuccessStatusCode)
            {
                await LoadFolders(); // Refresh list
            }
            else
            {
                var err = await response.Content.ReadAsStringAsync();
                await DisplayAlertAsync("Error", $"Delete failed: {err}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", ex.Message, "OK");
        }
    }

    private new Task DisplayAlertAsync(string title, string message, string cancel)
    {
        return MainThread.IsMainThread 
            ? DisplayAlert(title, message, cancel) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayAlert(title, message, cancel));
    }

    private new Task<bool> DisplayAlertAsync(string title, string message, string accept, string cancel)
    {
        return MainThread.IsMainThread 
            ? DisplayAlert(title, message, accept, cancel) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayAlert(title, message, accept, cancel));
    }

    private new Task<string> DisplayActionSheetAsync(string title, string cancel, string? destruction, params string[] buttons)
    {
        return MainThread.IsMainThread 
            ? DisplayActionSheet(title, cancel, destruction, buttons) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayActionSheet(title, cancel, destruction, buttons));
    }
}
