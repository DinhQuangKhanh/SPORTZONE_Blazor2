using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IFieldService
{
    Task<IReadOnlyList<FieldResponseDTO>> GetFieldsAsync(string? search = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FieldResponseDTO>> GetFieldsByFacilityIdAsync(int facId, CancellationToken cancellationToken = default);
    Task<FieldResponseDTO?> GetFieldByIdAsync(int fieldId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<FieldResponseDTO>> GetFieldsByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default);
}

public class FieldService : IFieldService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FieldService> _logger;

    public FieldService(HttpClient httpClient, ILogger<FieldService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<FieldResponseDTO>> GetFieldsAsync(string? search = null, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoint = string.IsNullOrWhiteSpace(search) 
                ? "api/Field" 
                : $"api/Field/GetAllFields/Search/?search={Uri.EscapeDataString(search)}";
            
            var response = await _httpClient.GetAsync(endpoint, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<FieldResponseDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load fields");
            throw;
        }
    }

    public async Task<IReadOnlyList<FieldResponseDTO>> GetFieldsByFacilityIdAsync(int facId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/Field/facility/{facId}", cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<FieldResponseDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load fields for facility {FacId}", facId);
            throw;
        }
    }

    public async Task<FieldResponseDTO?> GetFieldByIdAsync(int fieldId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/Field/{fieldId}", cancellationToken);
            
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
                return null;
            
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<FieldDetailResponse>(cancellationToken: cancellationToken);
            return result?.Data;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load field {FieldId}", fieldId);
            throw;
        }
    }

    public async Task<IReadOnlyList<FieldResponseDTO>> GetFieldsByCategoryIdAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync($"api/Field/category/{categoryId}", cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var result = await response.Content.ReadFromJsonAsync<FieldListResponse>(cancellationToken: cancellationToken);
            return result?.Data ?? new List<FieldResponseDTO>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load fields for category {CategoryId}", categoryId);
            throw;
        }
    }
}

internal class FieldListResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<FieldResponseDTO>? Data { get; set; }
    public int? Count { get; set; }
}

internal class FieldDetailResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public FieldResponseDTO? Data { get; set; }
}

