using remarket_backend.DTO;
using remarket_backend.Models;

namespace remarket_backend.Services
{
    public interface IAuthService
    {
        // Registration & Login
        Task<ApiResponse<string>> RegisterUser(RegisterRequest request);
        Task<ApiResponse<object>> LoginUser(LoginRequest request);
        Task<ApiResponse<object>> GoogleLogin(string idToken);

        // Token Management
        Task<ApiResponse<object>> RefreshAccessToken(string refreshToken);
        Task<ApiResponse<object>> Logout(string accessToken,string refreshToken, string endpoint);

        Task<bool> IsTokenBlacklisted(string accessToken);

        // OTP & Verification
        Task<ApiResponse<string>> VerifyEmail(string email, string otp);
        Task<ApiResponse<string>> ForgotPassword(string email);
        Task<ApiResponse<string>> ResendOtp(string email);
        Task<ApiResponse<string>> ResetPassword(ResetPasswordRequest request);

        // Profile Management
        Task<ApiResponse<UserDTO>> GetUserProfile(int userId);
        Task<ApiResponse<string>> UpdateUserProfile(int userId, UserUpdateDto request);
    }
}