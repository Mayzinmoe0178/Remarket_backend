using System.Text.Json.Serialization;

namespace remarket_backend.DTO
{
    public class ResetPasswordRequest
    {
        public string Email { get; set; } = string.Empty;
       // public string Otp { get; set; } = string.Empty;
        [JsonPropertyName("newpassword")]
        public string NewPassword { get; set; } = string.Empty;
    }
}
