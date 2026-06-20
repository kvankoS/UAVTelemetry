using Blazored.LocalStorage;

namespace UAVTelemetry.Client.Services;

public class AuthService
{
    private readonly ILocalStorageService _localStorage;

    public AuthService(ILocalStorageService localStorage)
    {
        _localStorage = localStorage;
    }

    public async Task SaveTokenAsync(string token, string role, string fullName)
    {
        await _localStorage.SetItemAsync("access_token", token);
        await _localStorage.SetItemAsync("user_role", role);
        await _localStorage.SetItemAsync("user_name", fullName);
    }

    public async Task<string?> GetTokenAsync()
    {
        return await _localStorage.GetItemAsync<string>("access_token");
    }

    public async Task<string?> GetRoleAsync()
    {
        return await _localStorage.GetItemAsync<string>("user_role");
    }

    public async Task<string?> GetUserNameAsync()
    {
        return await _localStorage.GetItemAsync<string>("user_name");
    }

    public async Task ClearAsync()
    {
        await _localStorage.RemoveItemAsync("access_token");
        await _localStorage.RemoveItemAsync("user_role");
        await _localStorage.RemoveItemAsync("user_name");
    }

    public async Task<bool> IsAuthenticatedAsync()
    {
        var token = await GetTokenAsync();
        return !string.IsNullOrEmpty(token);
    }
}