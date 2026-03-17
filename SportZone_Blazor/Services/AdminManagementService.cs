using Microsoft.Extensions.Logging;
using SportZone.Shared.DTOs;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace SportZone_Blazor.Services;

public interface IAdminManagementService
{
    Task<IReadOnlyList<UserAccountDto>> GetAllUsersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UserAccountDto>> SearchUsersAsync(SearchUserDto searchDto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<UserAccountDto>> CreateUserAsync(CreateAccountDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<UserAccountDto>> UpdateUserAsync(int userId, UpdateAccountDto dto, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> DeleteUserAsync(int userId, CancellationToken cancellationToken = default);
    Task<CrudServiceResponse<string>> UpdateUserStatusAsync(int userId, string status, CancellationToken cancellationToken = default);
}

public class AdminManagementService : IAdminManagementService
{
    private readonly HttpClient _httpClient;
    private readonly ITokenStore _tokenStore;
    private readonly ILogger<AdminManagementService> _logger;

    public AdminManagementService(HttpClient httpClient, ITokenStore tokenStore, ILogger<AdminManagementService> logger)
    {
        _httpClient = httpClient;
        _tokenStore = tokenStore;
        _logger = logger;
    }

    public async Task<IReadOnlyList<UserAccountDto>> GetAllUsersAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/get-all-account");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("API returned error status {StatusCode}: {ErrorText}", response.StatusCode, errorText);
                
                if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    throw new UnauthorizedAccessException("Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.");
                }
                
                throw new HttpRequestException($"Lỗi khi tải danh sách tài khoản: {response.StatusCode} - {errorText}");
            }
            
            var jsonText = await response.Content.ReadAsStringAsync(cancellationToken);
            _logger.LogDebug("API Response: {Response}", jsonText);
            
            var result = JsonSerializer.Deserialize<AdminApiResponse>(jsonText, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true
            });
            
            if (result == null)
            {
                _logger.LogWarning("Failed to deserialize API response");
                return new List<UserAccountDto>();
            }
            
            if (result.Success && result.Data != null)
            {
                var users = TransformUsers(result.Data);
                _logger.LogInformation("Successfully loaded {Count} users", users.Count);
                return users;
            }
            
            _logger.LogWarning("API returned success=false or null data. Message: {Message}", result.Message);
            return new List<UserAccountDto>();
        }
        catch (HttpRequestException)
        {
            throw;
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load users");
            throw new Exception($"Lỗi khi tải danh sách tài khoản: {ex.Message}", ex);
        }
    }

    public async Task<IReadOnlyList<UserAccountDto>> SearchUsersAsync(SearchUserDto searchDto, CancellationToken cancellationToken = default)
    {
        try
        {
            var queryParams = new List<string>();
            if (searchDto.RoleId.HasValue)
                queryParams.Add($"roleId={searchDto.RoleId.Value}");
            if (!string.IsNullOrWhiteSpace(searchDto.Email))
                queryParams.Add($"email={Uri.EscapeDataString(searchDto.Email)}");
            
            var queryString = queryParams.Count > 0 ? "?" + string.Join("&", queryParams) : "";
            var request = new HttpRequestMessage(HttpMethod.Get, $"/search-users{queryString}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
            
            var jsonText = await response.Content.ReadAsStringAsync(cancellationToken);
            var result = JsonSerializer.Deserialize<AdminApiResponse>(jsonText, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true
            });
            
            if ((result?.Success ?? false) && result.Data != null)
            {
                return TransformUsers(result.Data);
            }
            return new List<UserAccountDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to search users");
            throw;
        }
    }

    public async Task<CrudServiceResponse<UserAccountDto>> CreateUserAsync(CreateAccountDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/create-account")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var jsonText = await response.Content.ReadAsStringAsync(cancellationToken);
                var result = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                
                // Parse the created user from response
                UserAccountDto? createdUser = null;
                if (result?.ContainsKey("data") == true && result["data"] is Dictionary<string, object> userData)
                {
                    createdUser = new UserAccountDto
                    {
                        UId = userData.ContainsKey("uId") && int.TryParse(userData["uId"]?.ToString(), out var uid) ? uid :
                              userData.ContainsKey("UId") && int.TryParse(userData["UId"]?.ToString(), out var uid2) ? uid2 : 0,
                        RoleId = userData.ContainsKey("roleId") && int.TryParse(userData["roleId"]?.ToString(), out var rid) ? rid :
                                 userData.ContainsKey("RoleId") && int.TryParse(userData["RoleId"]?.ToString(), out var rid2) ? rid2 : null,
                        UEmail = userData.ContainsKey("uEmail") ? userData["uEmail"]?.ToString() :
                                 userData.ContainsKey("UEmail") ? userData["UEmail"]?.ToString() : ""
                    };
                }
                
                return new CrudServiceResponse<UserAccountDto>
                {
                    Success = true,
                    Data = createdUser,
                    Message = (result?.ContainsKey("message") == true) ? result["message"]?.ToString() : "Tạo tài khoản thành công"
                };
            }

            var errorText = await response.Content.ReadAsStringAsync(cancellationToken);
            return new CrudServiceResponse<UserAccountDto>
            {
                Success = false,
                Message = ParseError(errorText) ?? $"Không thể tạo tài khoản. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create user");
            return new CrudServiceResponse<UserAccountDto>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    private async Task AttachTokenAsync(HttpRequestMessage request)
    {
        var token = await _tokenStore.GetTokenAsync();
        if (!string.IsNullOrWhiteSpace(token?.AccessToken))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }
    }

    private List<UserAccountDto> TransformUsers(List<object> userList)
    {
        var users = new List<UserAccountDto>();
        var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        
        if (userList == null || userList.Count == 0)
        {
            _logger.LogWarning("User list is null or empty");
            return users;
        }
        
        foreach (var user in userList)
        {
            try
            {
                // Serialize back to JSON then deserialize to UserAccountDto
                var userJson = JsonSerializer.Serialize(user, jsonOptions);
                var userDoc = JsonDocument.Parse(userJson);
                var root = userDoc.RootElement;

                var name = "";
                var phone = "";
                int? facilityId = null;
                Dictionary<string, object>? customerObj = null;
                Dictionary<string, object>? fieldOwnerObj = null;
                Dictionary<string, object>? staffObj = null;
                Dictionary<string, object>? roleObj = null;

                // Extract role-specific data
                if (root.TryGetProperty("customer", out var customer))
                {
                    customerObj = JsonSerializer.Deserialize<Dictionary<string, object>>(customer.GetRawText(), jsonOptions);
                    if (customerObj != null)
                    {
                        name = customerObj.ContainsKey("name") ? customerObj["name"]?.ToString() ?? "" : "";
                        phone = customerObj.ContainsKey("phone") ? customerObj["phone"]?.ToString() ?? "" : "";
                    }
                }
                else if (root.TryGetProperty("fieldOwner", out var fieldOwner))
                {
                    fieldOwnerObj = JsonSerializer.Deserialize<Dictionary<string, object>>(fieldOwner.GetRawText(), jsonOptions);
                    if (fieldOwnerObj != null)
                    {
                        name = fieldOwnerObj.ContainsKey("name") ? fieldOwnerObj["name"]?.ToString() ?? "" : "";
                        phone = fieldOwnerObj.ContainsKey("phone") ? fieldOwnerObj["phone"]?.ToString() ?? "" : "";
                    }
                }
                else if (root.TryGetProperty("staff", out var staff))
                {
                    staffObj = JsonSerializer.Deserialize<Dictionary<string, object>>(staff.GetRawText(), jsonOptions);
                    if (staffObj != null)
                    {
                        name = staffObj.ContainsKey("name") ? staffObj["name"]?.ToString() ?? "" : "";
                        phone = staffObj.ContainsKey("phone") ? staffObj["phone"]?.ToString() ?? "" : "";
                        if (staffObj.ContainsKey("facilityId") && int.TryParse(staffObj["facilityId"]?.ToString(), out var fid))
                            facilityId = fid;
                    }
                }

                if (root.TryGetProperty("roleInfo", out var roleInfo))
                {
                    roleObj = JsonSerializer.Deserialize<Dictionary<string, object>>(roleInfo.GetRawText(), jsonOptions);
                }

                users.Add(new UserAccountDto
                {
                    UId = root.TryGetProperty("uId", out var uid) ? uid.GetInt32() :
                          root.TryGetProperty("UId", out var uid2) ? uid2.GetInt32() : 0,
                    RoleId = root.TryGetProperty("roleId", out var rid) ? rid.GetInt32() :
                             root.TryGetProperty("RoleId", out var rid2) ? rid2.GetInt32() : null,
                    UEmail = root.TryGetProperty("uEmail", out var email) ? email.GetString() :
                             root.TryGetProperty("UEmail", out var email2) ? email2.GetString() : "",
                    UStatus = root.TryGetProperty("uStatus", out var status) ? status.GetString() :
                              root.TryGetProperty("UStatus", out var status2) ? status2.GetString() : "",
                    UCreateDate = root.TryGetProperty("uCreateDate", out var date) && DateTime.TryParse(date.GetString(), out var d1) ? d1 :
                                  root.TryGetProperty("UCreateDate", out var date2) && DateTime.TryParse(date2.GetString(), out var d2) ? d2 : null,
                    Name = name,
                    Phone = phone,
                    FacilityId = facilityId,
                    Customer = customerObj,
                    FieldOwner = fieldOwnerObj,
                    Staff = staffObj,
                    RoleInfo = roleObj
                });
            }
            catch (Exception ex)
            {
                // Skip invalid users but log the error
                _logger.LogWarning(ex, "Failed to transform user: {UserJson}", JsonSerializer.Serialize(user, jsonOptions));
                continue;
            }
        }
        
        _logger.LogInformation("Transformed {Count} users from {Total} items", users.Count, userList.Count);
        return users;
    }

    private static string? ParseError(string errorText)
    {
        try
        {
            var errorResponse = JsonSerializer.Deserialize<Dictionary<string, object>>(errorText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (errorResponse?.ContainsKey("message") == true)
                return errorResponse["message"]?.ToString();
            if (errorResponse?.ContainsKey("Message") == true)
                return errorResponse["Message"]?.ToString();
        }
        catch { }
        return errorText.Length > 200 ? errorText.Substring(0, 200) : errorText;
    }

    public async Task<CrudServiceResponse<UserAccountDto>> UpdateUserAsync(int userId, UpdateAccountDto dto, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Put, $"/update-account/{userId}")
            {
                Content = JsonContent.Create(dto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var jsonText = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                
                return new CrudServiceResponse<UserAccountDto>
                {
                    Success = true,
                    Message = result?.ContainsKey("message") == true ? result["message"]?.ToString() : "Cập nhật tài khoản thành công"
                };
            }

            return new CrudServiceResponse<UserAccountDto>
            {
                Success = false,
                Message = ParseError(jsonText) ?? $"Không thể cập nhật tài khoản. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update user");
            return new CrudServiceResponse<UserAccountDto>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> DeleteUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, $"/delete-account/{userId}");
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var jsonText = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.ContainsKey("message") == true ? result["message"]?.ToString() : "Xóa tài khoản thành công"
                };
            }

            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(jsonText) ?? $"Không thể xóa tài khoản. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete user");
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }

    public async Task<CrudServiceResponse<string>> UpdateUserStatusAsync(int userId, string status, CancellationToken cancellationToken = default)
    {
        try
        {
            var statusDto = new UpdateAccountStatusDto { Status = status };
            var request = new HttpRequestMessage(HttpMethod.Put, $"/update-account-status/{userId}")
            {
                Content = JsonContent.Create(statusDto)
            };
            await AttachTokenAsync(request);
            
            var response = await _httpClient.SendAsync(request, cancellationToken);
            var jsonText = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<Dictionary<string, object>>(jsonText, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                
                return new CrudServiceResponse<string>
                {
                    Success = true,
                    Message = result?.ContainsKey("message") == true ? result["message"]?.ToString() : (status == "Active" ? "Gỡ chặn tài khoản thành công" : "Chặn tài khoản thành công")
                };
            }

            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = ParseError(jsonText) ?? $"Không thể cập nhật trạng thái tài khoản. Status: {(int)response.StatusCode}"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update user status");
            return new CrudServiceResponse<string>
            {
                Success = false,
                Message = $"Lỗi: {ex.Message}"
            };
        }
    }
}

internal class AdminApiResponse
{
    public bool Success { get; set; }
    public string? Message { get; set; }
    public List<object>? Data { get; set; }
    public int Count { get; set; }
}

public class UserAccountDto
{
    public int UId { get; set; }
    public int? RoleId { get; set; }
    public string? UEmail { get; set; }
    public string? UStatus { get; set; }
    public DateTime? UCreateDate { get; set; }
    public string? Name { get; set; }
    public string? Phone { get; set; }
    public int? FacilityId { get; set; }
    public Dictionary<string, object>? Customer { get; set; }
    public Dictionary<string, object>? FieldOwner { get; set; }
    public Dictionary<string, object>? Staff { get; set; }
    public Dictionary<string, object>? RoleInfo { get; set; }
}

