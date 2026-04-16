using SmartTravel.Shared.Entities;
using System.Collections.ObjectModel;
using System.Net.Http.Json;

namespace SmartTravel.Maui;

[QueryProperty(nameof(FolderName), "folder")]
[QueryProperty(nameof(UserIdString), "userId")]
public partial class FavoritesPage : ContentPage
{
    private readonly HttpClient _httpClient = new HttpClient();
    public ObservableCollection<FavoriteLocation> Favorites { get; set; } = new();
    
    // Data source bound to Picker
    public ObservableCollection<string> FolderList { get; set; } = new();

    private string _folderName = "Default";
    public string FolderName
    {
        get => _folderName;
        set
        {
            _folderName = Uri.UnescapeDataString(value ?? "Default");
            OnPropertyChanged();
        }
    }

    private string _userIdString = "";
    public string UserIdString
    {
        get => _userIdString;
        set => _userIdString = value;
    }

    public FavoritesPage()
    {
        InitializeComponent();
        FavoritesList.ItemsSource = Favorites;
        FolderPicker.ItemsSource = FolderList;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // 1. Load all folders to populate Picker first
        await LoadFolderList();

        // 2. If navigated from outside with folder parameter, set Picker to select it
        // Note: Changing Picker's SelectedItem triggers SelectedIndexChanged -> LoadFavorites
        // So we just need to set Picker, if Picker doesn't change, we manually load
        if (FolderList.Contains(FolderName))
        {
            FolderPicker.SelectedItem = FolderName;
        }
        else
        {
            // If not found or default, manually load once
            await LoadFavorites();
        }
    }

    private async Task LoadFolderList()
    {
        try
        {
            var userId = !string.IsNullOrEmpty(UserIdString) ? UserIdString : (Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001");
            var response = await _httpClient.GetAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites/folders?userId={userId}");
            if (response.IsSuccessStatusCode)
            {
                var folders = await response.Content.ReadFromJsonAsync<List<string>>();
                FolderList.Clear();
                if (folders != null)
                {
                    // Ensure Default exists
                    var set = new HashSet<string>(folders, StringComparer.OrdinalIgnoreCase);
                    if (!set.Contains("Default")) set.Add("Default");

                    foreach (var f in set.OrderBy(x => x)) // Sort so Default might not be first, or you can specifically sort it
                    {
                        FolderList.Add(f);
                    }
                    FolderList.Add("âž?New Folder...");
                }
            }
        }
        catch { }
    }

    private async void OnFolderPickerChanged(object sender, EventArgs e)
    {
        if (FolderPicker.SelectedItem is string selectedFolder)
        {
            if (selectedFolder == "âž?New Folder...")
            {
                NewFolderLayout.IsVisible = true;
                Favorites.Clear();
            }
            else
            {
                NewFolderLayout.IsVisible = false;
                FolderName = selectedFolder; // Update current selection
                await LoadFavorites();
            }
        }
    }

    private async void OnCreateFolderClicked(object sender, EventArgs e)
    {
        var newFolderName = NewFolderEntry.Text;
        if (string.IsNullOrWhiteSpace(newFolderName)) return;

        try
        {
            var userId = !string.IsNullOrEmpty(UserIdString) ? UserIdString : (Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001");
            var response = await _httpClient.PostAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites/folders?userId={userId}&folderName={Uri.EscapeDataString(newFolderName)}", null);

            if (response.IsSuccessStatusCode || response.StatusCode == System.Net.HttpStatusCode.Conflict)
            {
                if (!FolderList.Contains(newFolderName))
                {
                    FolderList.Insert(FolderList.Count - 1, newFolderName);
                }
                FolderPicker.SelectedItem = newFolderName;
                NewFolderEntry.Text = "";
                NewFolderLayout.IsVisible = false;
            }
            else
            {
                await DisplayAlertAsync("Error", "Failed to create folder", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Failed to create folder: {ex.Message}", "OK");
        }
    }

    private async Task LoadFavorites()
    {
        try
        {
            var userId = !string.IsNullOrEmpty(UserIdString) ? UserIdString : (Maui.AppState.Current.UserId ?? "00000000-0000-0000-0000-000000000001");
            // Use current FolderName (might be from Picker selection or page parameter)
            var folder = FolderName;

            var response = await _httpClient.GetAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites?userId={userId}&folder={Uri.EscapeDataString(folder)}");
            if (response.IsSuccessStatusCode)
            {
                var list = await response.Content.ReadFromJsonAsync<List<FavoriteLocation>>();
                Favorites.Clear();
                if (list != null)
                {
                    foreach (var f in list)
                        Favorites.Add(f);
                }
                Title = $"{folder} Favorites"; 
            }
            else
            {
                var err = await response.Content.ReadAsStringAsync();
                await DisplayAlertAsync("Error", $"Failed to get favorites: {err}", "OK");
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Error", $"Failed to connect to API: {ex.Message}", "OK");
        }
    }

    private async void OnDeleteFavoriteClicked(object sender, EventArgs e)
    {
        if (sender is Button btn && btn.BindingContext is FavoriteLocation fav)
        {
            var confirm = await DisplayAlertAsync("Confirm", $"Delete {fav.Name} ?", "Yes", "No");
            if (!confirm) return;

            try
            {
                var resp = await _httpClient.DeleteAsync($"{Maui.ApiConfig.BaseUrl}/api/favorites/{fav.Id}");
                if (resp.IsSuccessStatusCode)
                {
                    Favorites.Remove(fav);
                }
                else
                {
                    var err = await resp.Content.ReadAsStringAsync();
                    await DisplayAlertAsync("Error", $"Delete failed: {err}", "OK");
                }
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Error", $"Delete failed: {ex.Message}", "OK");
            }
        }
    }

    private async void OnRefreshClicked(object sender, EventArgs e)
    {
        await LoadFavorites();
    }

    private new Task<bool> DisplayAlertAsync(string title, string message, string accept, string cancel)
    {
        return MainThread.IsMainThread 
            ? DisplayAlert(title, message, accept, cancel) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayAlert(title, message, accept, cancel));
    }

    private new Task DisplayAlertAsync(string title, string message, string cancel)
    {
        return MainThread.IsMainThread 
            ? DisplayAlert(title, message, cancel) 
            : MainThread.InvokeOnMainThreadAsync(() => DisplayAlert(title, message, cancel));
    }
}
