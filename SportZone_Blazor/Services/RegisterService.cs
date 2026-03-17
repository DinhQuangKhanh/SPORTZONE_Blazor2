using Microsoft.AspNetCore.Components.Forms;
using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IRegisterService
{
    Task<RegisterResult> RegisterAsync(RegisterDto dto, IBrowserFile? imageFile = null, CancellationToken cancellationToken = default);
}

public class RegisterService : IRegisterService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<RegisterService> _logger;

    public RegisterService(HttpClient httpClient, ILogger<RegisterService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<RegisterResult> RegisterAsync(RegisterDto dto, IBrowserFile? imageFile = null, CancellationToken cancellationToken = default)
    {
        try
        {
            using var content = new MultipartFormDataContent();
            
            content.Add(new StringContent(dto.RoleName), "RoleName");
            content.Add(new StringContent(dto.Name), "Name");
            content.Add(new StringContent(dto.Phone), "Phone");
            content.Add(new StringContent(dto.Email), "Email");
            content.Add(new StringContent(dto.Password), "Password");
            content.Add(new StringContent(dto.ConfirmPassword), "ConfirmPassword");
            
            if (dto.Dob.HasValue)
                content.Add(new StringContent(dto.Dob.Value.ToString("yyyy-MM-dd")), "Dob");
            
            if (dto.FacId.HasValue)
                content.Add(new StringContent(dto.FacId.Value.ToString()), "FacId");
            
            if (dto.StartTime.HasValue)
                content.Add(new StringContent(dto.StartTime.Value.ToString("yyyy-MM-dd")), "StartTime");
            
            if (dto.EndTime.HasValue)
                content.Add(new StringContent(dto.EndTime.Value.ToString("yyyy-MM-dd")), "EndTime");

            // Add image file if provided
            if (imageFile is not null)
            {
                using var stream = imageFile.OpenReadStream(maxAllowedSize: 5 * 1024 * 1024); // 5MB max
                var fileContent = new StreamContent(stream);
                fileContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(imageFile.ContentType);
                content.Add(fileContent, "ImageFile", imageFile.Name);
            }

            var request = new HttpRequestMessage(HttpMethod.Post, "api/Register")
            {
                Content = content
            };
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                // API returns: { message }
                var jsonContent = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = JsonSerializer.Deserialize<RegisterSuccessResponse>(jsonContent, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                
                return new RegisterResult
                {
                    Success = true,
                    Message = result?.Message ?? "Đăng ký thành công"
                };
            }

            // Handle error response
            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            string? errorMessage = null;
            
            try
            {
                // Try to parse as { error } or { message }
                var errorResponse = JsonSerializer.Deserialize<RegisterApiErrorResponse>(errorText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                errorMessage = errorResponse?.Error ?? errorResponse?.Message;
            }
            catch
            {
                try
                {
                    // Try as ModelState errors
                    var modelStateErrors = JsonSerializer.Deserialize<Dictionary<string, object>>(errorText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (modelStateErrors?.ContainsKey("errors") == true)
                    {
                        errorMessage = modelStateErrors["errors"]?.ToString();
                    }
                    else if (modelStateErrors?.ContainsKey("Error") == true)
                    {
                        errorMessage = modelStateErrors["Error"]?.ToString();
                    }
                    else
                    {
                        errorMessage = errorText;
                    }
                }
                catch
                {
                    errorMessage = errorText;
                }
            }
            
            return new RegisterResult
            {
                Success = false,
                Message = errorMessage ?? $"Không thể đăng ký. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register user");
            return new RegisterResult
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }
}

public class RegisterResult
{
    public bool Success { get; set; }
    public string? Message { get; set; }
}

internal class RegisterSuccessResponse
{
    public string? Message { get; set; }
}

internal class RegisterApiErrorResponse
{
    public string? Error { get; set; }
    public string? Message { get; set; }
}

