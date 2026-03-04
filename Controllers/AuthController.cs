using Microsoft.AspNetCore.Mvc;
using remarket_backend.DTO;
using remarket_backend.Models;
using remarket_backend.Services;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
   

    public AuthController(IAuthService authService)//dependency injection
    {
        _authService = authService ;
      
    }
    //For register
    [HttpPost("v1/register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)//Return type
    {
        if (!ModelState.IsValid)
            return BadRequest(new ApiResponse<string>(false, "Invalid data"));

        var result = await _authService.RegisterUser(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //For Login
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginUser(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    //်refresh Token
    [HttpPost("refresh-token")]
    public async Task<IActionResult> RefreshToken([FromBody] RefreshTokenRequest request)
    {
        if (string.IsNullOrEmpty(request.RefreshToken))
            return BadRequest(new { success = false, message = "Refresh Token is required" });

        var result = await _authService.RefreshAccessToken(request.RefreshToken);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //for forgot-password
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
    {
        if (string.IsNullOrEmpty(request.Email))//Email Null ? fasle: true
            return BadRequest(new { success = false, message = "Email is required" });

       
        var result = await _authService.ForgotPassword(request.Email);//Email parameter
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //for resend-otp
    [HttpPost("resend-otp")]
    public async Task<IActionResult> ResendOtp([FromBody] ResendOTPRequest request)
    {
        if (string.IsNullOrEmpty(request.Email))
            return BadRequest(new { success = false, message = "Email is required." });

       
        var result = await _authService.ResendOtp(request.Email);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //for verify-email
    [HttpPost("verify-email")]
    public async Task<IActionResult> VerifyEmail([FromBody] OtpRequest request)
    {
     
        var result = await _authService.VerifyEmail(request.Email, request.Otp);//Need Email and Otp for Api
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //for reset-password
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
    {
        var result = await _authService.ResetPassword(request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //for profile
    [HttpGet("/api/profile/v1/{userId}")]
    public async Task<IActionResult> GetProfile(int userId)
    {
       
        var result = await _authService.GetUserProfile(userId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    //for profile Update
    [HttpPatch("/api/profile/v1/{userId}")]

    public async Task<IActionResult> UpdateProfile(int userId, [FromBody] UserUpdateDto request)
    {
        var result = await _authService.UpdateUserProfile(userId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    // for google-login
    [HttpPost("google-login")]
    public async Task<IActionResult> GoogleLogin([FromBody] GoogleLoginRequest request)
    {
        // Token check
        if (string.IsNullOrEmpty(request.IdToken))
            return BadRequest(new ApiResponse<object>(false, "Google ID Token is required."));

        // Call GoogleLogin method in Sevice
        var result = await _authService.GoogleLogin(request.IdToken);

        return result.Success ? Ok(result) : BadRequest(result);
    }

    // for logout
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest request)
    {
        // Endpoint path 
        string currentEndpoint = "/api/auth/logout/";


        string authHeader = Request.Headers["Authorization"];

        // ၂။ Token ကို Extract လုပ်ပြီး variable တစ်ခုထဲ သိမ်းမယ်
        string accessToken = null;

        if (!string.IsNullOrEmpty(authHeader) && authHeader.StartsWith("Bearer "))
        {
            accessToken = authHeader.Substring(7);
        }
        if (string.IsNullOrEmpty(request.RefreshToken))
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = "Logout failed.",
                Error = new ApiError { Code = "TOKEN_REQUIRED", Details = "Refresh Token is required." },
                Meta = new ApiMeta { Endpoint = currentEndpoint, Timestamp = DateTime.UtcNow }
            });
        }

        var result = await _authService.Logout(accessToken,request.RefreshToken, currentEndpoint);

        return result.Success ? Ok(result) : BadRequest(result);
    }

}