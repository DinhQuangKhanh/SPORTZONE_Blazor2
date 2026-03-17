using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Json;

namespace SportZone_Blazor.Services;

public interface ICategoryFieldService
{
    Task<IReadOnlyList<CategoryFieldDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CategoryFieldDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}

public class CategoryFieldService : ICategoryFieldService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CategoryFieldService> _logger;

    public CategoryFieldService(HttpClient httpClient, ILogger<CategoryFieldService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<CategoryFieldDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("api/CategoryField", cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<List<CategoryFieldDto>>(cancellationToken: cancellationToken);
            return result ?? new List<CategoryFieldDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load category fields");
            throw;
        }
    }

    public async Task<CategoryFieldDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/CategoryField/{id}", cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<CategoryFieldDto>(cancellationToken: cancellationToken);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load category field {Id}", id);
            throw;
        }
    }
}
