using System.Collections.ObjectModel;
using SmartTravel.Shared.Models;

namespace SmartTravel.Maui;

[QueryProperty(nameof(Photos), "photos")]
[QueryProperty(nameof(Title), "title")]
[QueryProperty(nameof(Details), "details")]
[QueryProperty(nameof(StartIndex), "startIndex")]
public partial class PhotoGalleryPage : ContentPage
{
    private List<string> _photos = new();
    public string Photos
    {
        set 
        {
            _photos = System.Text.Json.JsonSerializer.Deserialize<List<string>>(Uri.UnescapeDataString(value)) ?? new List<string>();
            OnPropertyChanged(nameof(CurrentPhotoUrl));
            OnPropertyChanged(nameof(CounterText));
            UpdateButtons();
        }
    }

    public string StartIndex
    {
        set
        {
            if (int.TryParse(value, out int i) && i >= 0 && i < _photos.Count)
            {
                _currentIndex = i;
                OnPropertyChanged(nameof(CurrentPhotoUrl));
                OnPropertyChanged(nameof(CounterText));
                UpdateButtons();
            }
        }
    }

    private string _title = "";
    public string Title
    {
        get => _title;
        set
        {
            _title = Uri.UnescapeDataString(value);
            OnPropertyChanged();
        }
    }

    private string _details = "";
    public string Details
    {
        set
        {
            _details = Uri.UnescapeDataString(value);
            DetailsLabel.Text = _details;
        }
    }

    private int _currentIndex = 0;

    public string CurrentPhotoUrl => _photos.Count > 0 ? _photos[_currentIndex] : "";
    public string CounterText => _photos.Count > 0 ? $"{_currentIndex + 1} / {_photos.Count}" : "";
    
    private bool _canGoPrev;
    public bool CanGoPrev
    {
        get => _canGoPrev;
        set { _canGoPrev = value; OnPropertyChanged(); }
    }

    private bool _canGoNext;
    public bool CanGoNext
    {
        get => _canGoNext;
        set { _canGoNext = value; OnPropertyChanged(); }
    }

    public PhotoGalleryPage()
    {
        InitializeComponent();
        BindingContext = this;
    }

    private void UpdateButtons()
    {
        CanGoPrev = _currentIndex > 0;
        CanGoNext = _currentIndex < _photos.Count - 1;
    }

    private void OnPrevClicked(object sender, EventArgs e)
    {
        if (_currentIndex > 0)
        {
            _currentIndex--;
            OnPropertyChanged(nameof(CurrentPhotoUrl));
            OnPropertyChanged(nameof(CounterText));
            UpdateButtons();
        }
    }

    private void OnNextClicked(object sender, EventArgs e)
    {
        if (_currentIndex < _photos.Count - 1)
        {
            _currentIndex++;
            OnPropertyChanged(nameof(CurrentPhotoUrl));
            OnPropertyChanged(nameof(CounterText));
            UpdateButtons();
        }
    }

    private void OnToggleDetailsClicked(object sender, EventArgs e)
    {
        DetailsLabel.IsVisible = !DetailsLabel.IsVisible;
    }
}