using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SportZone_API.Models;
using Microsoft.EntityFrameworkCore;
using SportZone_API.Services.Interfaces;
using SportZone.Shared.DTOs;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Google;
using Newtonsoft.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using System.Collections.Generic;
using Microsoft.AspNetCore.WebUtilities;

namespace SportZone_API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuthenticationController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly string _frontendBaseUrl;
        private const string DefaultFrontendUrl = "https://localhost:7179";

        public AuthenticationController(IAuthService authService, IConfiguration configuration)
        {
            _authService = authService;
            if (configuration is null)
            {
                throw new ArgumentNullException(nameof(configuration));
            }

            _frontendBaseUrl = NormalizeFrontendBaseUrl(configuration["FrontendUrl"]);
        }

        [HttpPost("Login")]
        public async Task<IActionResult> Login([FromBody] LoginDTO user)
        {
            try
            {
                var (token, loggedInUser, facilityInfo) = await _authService.LoginAsync(user);
                return Ok(new
                {
                    success = true,
                    message = "�ang nh?p th�nh c�ng",
                    token = token,
                    user = loggedInUser,
                    facilityInfo = facilityInfo
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"L?i server: {ex.Message}"
                });
            }
        }

        [HttpGet("googlelogin")]
        public IActionResult Login()
        {
            Console.WriteLine(">> Login() called");
            var redirectUrl = $"{Request.Scheme}://{Request.Host}/api/Authentication/google-response";
            var properties = new AuthenticationProperties
            {
                RedirectUri = redirectUrl
            };
            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        [HttpPost("google-login")]
        [AllowAnonymous]
        public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginDTO googleLoginDto)
        {
            try
            {
                if (googleLoginDto == null || string.IsNullOrEmpty(googleLoginDto.Email))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Email là bắt buộc"
                    });
                }

                // Gọi GoogleLoginAsync để tạo user mới nếu cần và lưu external login info
                var (token, user) = await _authService.GoogleLoginAsync(googleLoginDto);

                // Sau đó sử dụng LoginAsync để lấy đầy đủ thông tin (LoginResponseDTO và FacilityInfo)
                var loginDto = new LoginDTO
                {
                    UEmail = googleLoginDto.Email,
                    UPassword = "GoogleLogin"
                };

                var (_, loggedInUser, facilityInfo) = await _authService.LoginAsync(loginDto);

                return Ok(new
                {
                    success = true,
                    message = "Đăng nhập Google thành công",
                    token = token,
                    user = loggedInUser,
                    facilityInfo = facilityInfo
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"Lỗi server: {ex.Message}"
                });
            }
        }


        [HttpGet("google-response")]
        public async Task<IActionResult> GoogleResponse()
        {
            try
            {
                var result = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);

                if (!result.Succeeded)
                {
                    var failureUrl = BuildFrontendUrl("google-auth-callback", new Dictionary<string, string?>
                    {
                        ["error"] = "XacThucThatBai"
                    });
                    return Redirect(failureUrl);
                }

                var email = result.Principal.FindFirst(ClaimTypes.Email)?.Value;
                var name = result.Principal.FindFirst(ClaimTypes.Name)?.Value;
                var googleUserId = result.Principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var accessToken = result.Properties.GetTokenValue("access_token");

                var googleLoginDto = new GoogleLoginDTO
                {
                    Email = email,
                    GoogleUserId = googleUserId,
                    AccessToken = accessToken
                };

                var (token, loggedInUser) = await _authService.GoogleLoginAsync(googleLoginDto);

                // Serialize user th�ng tin n?u b?n c?n g?i v? frontend
                var userJson = System.Text.Json.JsonSerializer.Serialize(loggedInUser);

                // Redirect v? frontend c�ng token v� user
                var redirectUrl = BuildFrontendUrl("google-auth-callback", new Dictionary<string, string?>
                {
                    ["token"] = token,
                    ["user"] = userJson
                });
                return Redirect(redirectUrl);
            }
            catch (Exception ex)
            {
                var errorUrl = BuildFrontendUrl("google-auth-callback", new Dictionary<string, string?>
                {
                    ["error"] = ex.Message
                });
                return Redirect(errorUrl);
            }
        }

        [HttpPost("Logout")]
        public async Task<IActionResult> Logout([FromBody] LogoutDTO logoutDto)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "D? li?u kh�ng h?p l?",
                        errors = ModelState
                    });
                }

                var result = await _authService.LogoutAsync(logoutDto);

                if (result.Success)
                {
                    return Ok(new
                    {
                        success = true,
                        message = result.Message,
                        logoutTime = result.LogoutTime,
                        userId = result.UserId
                    });
                }
                else
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = result.Message
                    });
                }
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"L?i server: {ex.Message}"
                });
            }
        }

        [HttpPost("ValidateToken")]
        public async Task<IActionResult> ValidateToken([FromBody] string token)
        {
            try
            {
                if (string.IsNullOrEmpty(token))
                {
                    return BadRequest(new
                    {
                        success = false,
                        message = "Token l� b?t bu?c"
                    });
                }

                var isValid = await _authService.ValidateTokenAsync(token);

                return Ok(new
                {
                    success = true,
                    isValid = isValid,
                    message = isValid ? "Token h?p l?" : "Token kh�ng h?p l? ho?c d� h?t h?n"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(StatusCodes.Status500InternalServerError, new
                {
                    success = false,
                    message = $"L?i server: {ex.Message}"
                });
            }
        }

        private static string NormalizeFrontendBaseUrl(string? configuredUrl)
        {
            if (string.IsNullOrWhiteSpace(configuredUrl))
            {
                return DefaultFrontendUrl;
            }

            return configuredUrl.TrimEnd('/');
        }

        private string BuildFrontendUrl(string relativePath, IDictionary<string, string?>? queryParameters = null)
        {
            var path = relativePath?.TrimStart('/') ?? string.Empty;
            var url = $"{_frontendBaseUrl}/{path}";

            if (queryParameters is { Count: > 0 })
            {
                var filtered = new Dictionary<string, string?>();
                foreach (var kvp in queryParameters)
                {
                    if (!string.IsNullOrEmpty(kvp.Value))
                    {
                        filtered[kvp.Key] = kvp.Value;
                    }
                }

                if (filtered.Count > 0)
                {
                    url = QueryHelpers.AddQueryString(url, filtered);
                }
            }

            return url;
        }
    }
}
