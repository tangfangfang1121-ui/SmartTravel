using Microsoft.JSInterop;

namespace SmartTravel.Web.Services;

public class WebAppState
{
    private readonly IJSRuntime _jsRuntime;

    public string? UserId { get; private set; }
    public string? Username { get; private set; }
    public string? Email { get; private set; }

    public event Action? OnStateChanged;

    public bool IsLoggedIn => !string.IsNullOrEmpty(UserId);

    public WebAppState(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public async Task InitializeAsync()
    {
        try 
        {
            var uid = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "UserId");
            if (!string.IsNullOrEmpty(uid)) 
            {
                UserId = uid;
                Username = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "Username");
                Email = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "Email");
            }
        }
        catch { } // Ignore JS init errors during prerendering
        NotifyStateChanged();
    }

    public async Task LoginAsync(string userId, string username, string email)
    {
        UserId = userId;
        Username = username;
        Email = email;

        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "UserId", userId);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "Username", username);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", "Email", email);

        NotifyStateChanged();
    }

    public async Task LogoutAsync()
    {
        UserId = null;
        Username = null;
        Email = null;

        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "UserId");
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "Username");
        await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", "Email");

        NotifyStateChanged();
    }

    private void NotifyStateChanged() => OnStateChanged?.Invoke();
}