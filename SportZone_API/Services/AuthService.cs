using SportZone_API.Models;
using SportZone_API.Services.Interfaces;
using SportZone.Shared.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using SportZone_API.Repositories.Interfaces;
using Microsoft.AspNetCore.SignalR;
using SportZone_API.Hubs;

namespace SportZone_API.Services
{
    public class AuthService : IAuthService
    {
        private readonly IAuthRepository _authRepository;
        private readonly IConfiguration _configuration;
        private readonly PasswordHasher<User> _passwordHasher;
        private readonly IHubContext<NotificationHub> _hubContext;

        public AuthService(IAuthRepository authRepository, IConfiguration configuration, IHubContext<NotificationHub> hubContext)
        {
            _authRepository = authRepository;
            _configuration = configuration;
            _passwordHasher = new PasswordHasher<User>();
            _hubContext = hubContext;
        }

        public enum UserRole
        {
            Customer = 1,
            FieldOwner = 2,
            Admin = 3,
            Staff = 4
        }

        public bool HasRole(User user, UserRole requiredRole)
        {
            if (user?.RoleId == null) return false;
            return user.RoleId == (int)requiredRole;
        }

        public bool IsAdmin(User user)
        {
            return HasRole(user, UserRole.Admin);
        }

        public bool IsCustomer(User user)
        {
            return HasRole(user, UserRole.Customer);
        }

        public bool IsFieldOwner(User user)
        {
            return HasRole(user, UserRole.FieldOwner);
        }

        public bool IsStaff(User user)
        {
            return HasRole(user, UserRole.Staff);
        }

        public async Task<(string token, LoginResponseDTO user, FacilityInfoLoginDTO? facilityInfo)> LoginAsync(LoginDTO loginDto)
        {
            try
            {
                if (loginDto == null || string.IsNullOrEmpty(loginDto.UEmail) || string.IsNullOrEmpty(loginDto.UPassword))
                {
                    throw new ArgumentException("Email v� password l� b?t bu?c");
                }

                User? authenticatedUser = null;

                if (loginDto.UPassword == "GoogleLogin")
                {
                    authenticatedUser = await _authRepository.GetUserByEmailAsync(loginDto.UEmail, isExternalLogin: true);
                }
                else
                {
                    var user = await _authRepository.GetUserByEmailAsync(loginDto.UEmail, isExternalLogin: false);

                    if (user != null)
                    {
                        if (await ValidatePasswordAsync(user, loginDto.UPassword))
                        {
                            authenticatedUser = user;
                        }
                    }
                }

                if (authenticatedUser == null)
                {
                    throw new UnauthorizedAccessException("Email ho?c password kh�ng d�ng");
                }

                var token = GenerateJwtToken(authenticatedUser);
                var facilityInfo = await GetUserFacilityInfoAsync(authenticatedUser);

                // T?o LoginResponseDTO v?i th�ng tin d?y d?
                var loginResponse = CreateLoginResponseDTO(authenticatedUser);

                await _hubContext.Clients.User(authenticatedUser.UId.ToString()).SendAsync("ReceiveNotification", $"Ch�o m?ng b?n d� tr? l?i, {authenticatedUser.UEmail}!");

                return (token, loginResponse, facilityInfo);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi dang nh?p: {ex.Message}", ex);
            }
        }
        private LoginResponseDTO CreateLoginResponseDTO(User user)
        {
            var response = new LoginResponseDTO
            {
                UId = user.UId,
                RoleId = user.RoleId,
                UEmail = user.UEmail,
                UPassword = user.UPassword,
                UStatus = user.UStatus,
                UCreateDate = user.UCreateDate,
                IsExternalLogin = user.IsExternalLogin,
                IsVerify = user.IsVerify,
                RoleName = user.Role?.RoleName,
                Bookings = new List<object>(),
                Notifications = new List<object>(),
                Orders = new List<object>(),
                Payments = new List<object>()
            };

            switch (user.RoleId)
            {
                case 1: // Customer
                    if (user.Customer != null)
                    {
                        response.Name = user.Customer.Name;
                        response.Phone = user.Customer.Phone;
                    }
                    break;
                case 2: // FieldOwner
                    if (user.FieldOwner != null)
                    {
                        response.Name = user.FieldOwner.Name;
                        response.Phone = user.FieldOwner.Phone;
                    }
                    break;
                case 3: // Admin
                    if (user.Admin != null)
                    {
                        response.Name = user.Admin.Name;
                        response.Phone = user.Admin.Phone;
                    }
                    break;
                case 4: // Staff
                    if (user.Staff != null)
                    {
                        response.Name = user.Staff.Name;
                        response.Phone = user.Staff.Phone;
                    }
                    break;
            }

            return response;
        }

        public async Task<(string token, User user)> GoogleLoginAsync(GoogleLoginDTO googleLoginDto)
        {
            try
            {
                if (googleLoginDto == null || string.IsNullOrEmpty(googleLoginDto.Email))
                {
                    throw new ArgumentException("Email l� b?t bu?c cho Google login");
                }

                var existingUser = await _authRepository.GetUserByEmailAsync(googleLoginDto.Email, isExternalLogin: true);
                var roleCustomer = await _authRepository.GetCustomerRoleIdByNameAsync();

                if (roleCustomer == null)
                {
                    throw new Exception("Kh�ng t�m th?y vai tr� kh�ch h�ng");
                }

                if (existingUser == null)
                {
                    existingUser = new User
                    {
                        UEmail = googleLoginDto.Email,
                        UPassword = "GoogleLogin",
                        RoleId = roleCustomer.RoleId,
                        UStatus = "Active",
                        UCreateDate = DateTime.UtcNow,
                        IsExternalLogin = true,
                        IsVerify = true
                    };

                    existingUser = await _authRepository.CreateUserAsync(existingUser);

                    // Tạo Customer record cho user mới
                    var customerName = ExtractNameFromEmail(googleLoginDto.Email);
                    var customer = new Customer
                    {
                        UId = existingUser.UId,
                        Name = customerName,
                        Phone = null // Có thể để null hoặc yêu cầu user cập nhật sau
                    };

                    await _authRepository.CreateCustomerAsync(customer);

                    await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Ngu?i d�ng m?i '{existingUser.UEmail}' d� dang k� qua Google th�nh c�ng.");
                }

                await HandleExternalLoginRecordAsync(existingUser.UId, googleLoginDto);

                var token = GenerateJwtToken(existingUser);

                await _hubContext.Clients.User(existingUser.UId.ToString()).SendAsync("ReceiveNotification", $"Ch�o m?ng b?n d� dang nh?p b?ng Google, {existingUser.UEmail}!");

                return (token, existingUser);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi dang nh?p v?i Google: {ex.Message}", ex);
            }
        }

        public async Task<LogoutResponseDTO> LogoutAsync(LogoutDTO logoutDto)
        {
            try
            {
                if (logoutDto == null || logoutDto.UId <= 0)
                {
                    throw new ArgumentException("User ID l� b?t bu?c");
                }

                var user = await _authRepository.GetUserByIdAsync(logoutDto.UId);
                if (user == null)
                {
                    throw new ArgumentException("User kh�ng t?n t?i");
                }

                var logoutTime = DateTime.UtcNow;

                if (!string.IsNullOrEmpty(logoutDto.Token))
                {
                    await InvalidateTokenAsync(logoutDto.Token);
                }

                await LogLogoutActivityAsync(logoutDto.UId, logoutTime);

                await _hubContext.Clients.User(user.UId.ToString()).SendAsync("ReceiveNotification", $"B?n d� dang xu?t th�nh c�ng.");
                await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"Ngu?i d�ng '{user.UEmail}' d� dang xu?t.");

                return new LogoutResponseDTO
                {
                    Success = true,
                    Message = "�ang xu?t th�nh c�ng",
                    LogoutTime = logoutTime,
                    UserId = logoutDto.UId
                };
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi dang xu?t: {ex.Message}", ex);
            }
        }

        public async Task<bool> InvalidateAllUserTokensAsync(int userId)
        {
            try
            {
                var user = await _authRepository.GetUserByIdAsync(userId);

                if (user != null)
                {
                    await _hubContext.Clients.User(user.UId.ToString()).SendAsync("ReceiveNotification", $"T?t c? c�c phi�n dang nh?p c?a b?n d� b? v� hi?u h�a.");
                }

                await _hubContext.Clients.Group("Admin").SendAsync("ReceiveNotification", $"T?t c? token c?a ngu?i d�ng ID {userId} d� b? v� hi?u h�a.");

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error invalidating all tokens for user {userId}: {ex.Message}");
                return false;
            }
        }

        public string HashPassword(string plainPassword)
        {
            if (string.IsNullOrEmpty(plainPassword))
                throw new ArgumentException("Password kh�ng du?c d? tr?ng");

            var tempUser = new User();
            return _passwordHasher.HashPassword(tempUser, plainPassword);
        }

        public bool VerifyPassword(User user, string plainPassword, string hashedPassword)
        {
            if (string.IsNullOrEmpty(plainPassword) || string.IsNullOrEmpty(hashedPassword))
                return false;

            try
            {
                var result = _passwordHasher.VerifyHashedPassword(user, hashedPassword, plainPassword);
                return result == PasswordVerificationResult.Success || result == PasswordVerificationResult.SuccessRehashNeeded;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public string GenerateJwtToken(User user)
        {
            try
            {
                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"] ?? "your-256-bit-secret");

                var tokenDescriptor = new SecurityTokenDescriptor
                {
                    Subject = new ClaimsIdentity(new Claim[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.UId.ToString()),
                        new Claim(ClaimTypes.Email, user.UEmail ?? string.Empty),
                        new Claim("Role", user.RoleId?.ToString() ?? "0"),
                    }),
                    Expires = DateTime.UtcNow.AddDays(1),
                    SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature)
                };

                var token = tokenHandler.CreateToken(tokenDescriptor);
                return tokenHandler.WriteToken(token);
            }
            catch (Exception ex)
            {
                throw new Exception($"L?i khi t?o JWT token: {ex.Message}", ex);
            }
        }

        private async Task<FacilityInfoLoginDTO?> GetUserFacilityInfoAsync(User user)
        {
            try
            {
                if (IsStaff(user))
                {
                    var staff = await _authRepository.GetStaffByUserIdAsync(user.UId);
                    if (staff?.FacId != null)
                    {
                        return new FacilityInfoLoginDTO
                        {
                            FacId = staff.FacId,
                            FacilityName = staff.Fac?.Name
                        };
                    }
                }
                else if (IsFieldOwner(user))
                {
                    var fieldOwner = await _authRepository.GetFieldOwnerByUserIdAsync(user.UId);
                    if (fieldOwner?.Facilities != null && fieldOwner.Facilities.Any())
                    {
                        var facilityList = fieldOwner.Facilities.Select(f => new FacilityBasicDTO
                        {
                            FacId = f.FacId,
                            Name = f.Name,
                            Address = f.Address,
                            Description = f.Description
                        }).ToList();

                        return new FacilityInfoLoginDTO
                        {
                            Facilities = facilityList
                        };
                    }
                }

                return null;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"L?i khi l?y facility info: {ex.Message}");
                return null;
            }
        }

        private async Task<bool> ValidatePasswordAsync(User user, string plainPassword)
        {
            try
            {
                if (IsPasswordHashed(user.UPassword))
                {
                    if (VerifyPassword(user, plainPassword, user.UPassword))
                    {
                        var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.UPassword, plainPassword);
                        if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
                        {
                            user.UPassword = HashPassword(plainPassword);
                            await _authRepository.UpdateUserAsync(user);
                        }
                        return true;
                    }
                }
                else
                {
                    if (user.UPassword == plainPassword)
                    {
                        user.UPassword = HashPassword(plainPassword);
                        await _authRepository.UpdateUserAsync(user);
                        return true;
                    }
                }
                return false;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private bool IsPasswordHashed(string password)
        {
            if (string.IsNullOrEmpty(password))
                return false;

            return password.Length >= 50 && !password.Contains(" ") &&
                    password.All(c => char.IsLetterOrDigit(c) || c == '+' || c == '/' || c == '=');
        }

        private string ExtractNameFromEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "Khách hàng";

            var emailParts = email.Split('@');
            if (emailParts.Length > 0)
            {
                var namePart = emailParts[0];
                // Chuyển đổi từ dạng "firstname.lastname" hoặc "firstname_lastname" thành tên
                namePart = namePart.Replace('.', ' ').Replace('_', ' ');
                // Viết hoa chữ cái đầu
                var words = namePart.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Length > 0)
                    {
                        words[i] = char.ToUpper(words[i][0]) + words[i].Substring(1).ToLower();
                    }
                }
                return string.Join(" ", words);
            }

            return "Khách hàng";
        }

        private async Task HandleExternalLoginRecordAsync(int userId, GoogleLoginDTO googleLoginDto)
        {
            try
            {
                var existingExternalLogin = await _authRepository.GetExternalLoginAsync(userId, "Google");

                if (existingExternalLogin == null)
                {
                    var externalLogin = new ExternalLogin
                    {
                        UId = userId,
                        ExternalProvider = "Google",
                        ExternalUserId = googleLoginDto.GoogleUserId,
                        AccessToken = googleLoginDto.AccessToken
                    };
                    await _authRepository.CreateExternalLoginAsync(externalLogin);
                }
                else
                {
                    existingExternalLogin.AccessToken = googleLoginDto.AccessToken;
                    existingExternalLogin.ExternalUserId = googleLoginDto.GoogleUserId;
                    await _authRepository.UpdateExternalLoginAsync(existingExternalLogin);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"L?i khi x? l� External login: {ex.Message}");
            }
        }

        private static readonly HashSet<string> _blacklistedTokens = new HashSet<string>();
        private static readonly Dictionary<string, DateTime> _tokenExpirations = new Dictionary<string, DateTime>();

        private async Task AddTokenToBlacklistAsync(string token, DateTime expiration)
        {
            await Task.Run(() =>
            {
                lock (_blacklistedTokens)
                {
                    _blacklistedTokens.Add(token);
                    _tokenExpirations[token] = expiration;
                }
            });

            await CleanupExpiredTokensAsync();
        }

        private async Task<bool> IsTokenBlacklistedAsync(string token)
        {
            return await Task.Run(() =>
            {
                lock (_blacklistedTokens)
                {
                    return _blacklistedTokens.Contains(token);
                }
            });
        }

        private async Task CleanupExpiredTokensAsync()
        {
            await Task.Run(() =>
            {
                lock (_blacklistedTokens)
                {
                    var now = DateTime.UtcNow;
                    var expiredTokens = _tokenExpirations
                        .Where(kvp => kvp.Value < now)
                        .Select(kvp => kvp.Key)
                        .ToList();

                    foreach (var expiredToken in expiredTokens)
                    {
                        _blacklistedTokens.Remove(expiredToken);
                        _tokenExpirations.Remove(expiredToken);
                    }
                }
            });
        }

        private async Task LogLogoutActivityAsync(int userId, DateTime logoutTime)
        {
            try
            {
                Console.WriteLine($"User {userId} logged out at {logoutTime}");
                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error logging logout activity: {ex.Message}");
            }
        }

        public async Task<bool> InvalidateTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                    return false;

                var tokenHandler = new JwtSecurityTokenHandler();
                if (!tokenHandler.CanReadToken(token))
                    return false;

                var jwtToken = tokenHandler.ReadJwtToken(token);
                var userId = jwtToken.Claims.FirstOrDefault(x => x.Type == ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId))
                    return false;

                await AddTokenToBlacklistAsync(token, jwtToken.ValidTo);

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error invalidating token: {ex.Message}");
                return false;
            }
        }

        public async Task<bool> ValidateTokenAsync(string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                    return false;

                if (await IsTokenBlacklistedAsync(token))
                    return false;

                var tokenHandler = new JwtSecurityTokenHandler();
                var key = Encoding.ASCII.GetBytes(_configuration["Jwt:Key"] ?? "your-256-bit-secret");

                var validationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = false,
                    ValidateAudience = false,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };

                var principal = tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
