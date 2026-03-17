using System.Text.Json;
using Microsoft.JSInterop;
using SportZone_Blazor.Models;
using SportZone.Shared.DTOs;

namespace SportZone_Blazor.Services;

public interface ITokenStore
{
    Task<AuthToken?> GetTokenAsync();
    Task<LoginResponseDTO?> GetUserAsync();
    Task SaveAsync(AuthToken token, LoginResponseDTO user);
    Task ClearAsync();
    event Action? StateChanged;
}

public class TokenStore : ITokenStore
{
    private const string StorageKey = "sportzone.authstate";
    private readonly IJSRuntime _jsRuntime;
    private readonly JsonSerializerOptions _serializerOptions = new(JsonSerializerDefaults.Web);
    private AuthStateSnapshot? _cachedState;
    private readonly SemaphoreSlim _syncRoot = new(1, 1);

    public TokenStore(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
    }

    public event Action? StateChanged;

    public async Task<AuthToken?> GetTokenAsync()
    {
        await EnsureLoadedAsync();
        return _cachedState?.Token;
    }

    public async Task<LoginResponseDTO?> GetUserAsync()
    {
        await EnsureLoadedAsync();
        return _cachedState?.User;
    }

    public async Task SaveAsync(AuthToken token, LoginResponseDTO user)
    {
        await _syncRoot.WaitAsync();
        try
        {
            _cachedState = new AuthStateSnapshot
            {
                Token = token,
                User = user
            };
            await PersistAsync();
        }
        finally
        {
            _syncRoot.Release();
        }

        StateChanged?.Invoke();
    }

    public async Task ClearAsync()
    {
        await _syncRoot.WaitAsync();
        try
        {
            _cachedState = null;
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
        }
        finally
        {
            _syncRoot.Release();
        }

        StateChanged?.Invoke();
    }

    private async Task EnsureLoadedAsync()
    {
        if (_cachedState is not null)
        {
            return;
        }

        await _syncRoot.WaitAsync();
        try
        {
            if (_cachedState is null)
            {
                var json = await _jsRuntime.InvokeAsync<string?>("localStorage.getItem", StorageKey);
                if (!string.IsNullOrWhiteSpace(json))
                {
                    _cachedState = JsonSerializer.Deserialize<AuthStateSnapshot>(json, _serializerOptions);
                }
            }
        }
        finally
        {
            _syncRoot.Release();
        }
    }

    private async Task PersistAsync()
    {
        if (_cachedState is null)
        {
            await _jsRuntime.InvokeVoidAsync("localStorage.removeItem", StorageKey);
            return;
        }

        var json = JsonSerializer.Serialize(_cachedState, _serializerOptions);
        await _jsRuntime.InvokeVoidAsync("localStorage.setItem", StorageKey, json);
    }
}

