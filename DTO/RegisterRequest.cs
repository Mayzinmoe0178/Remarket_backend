using System.ComponentModel.DataAnnotations;

namespace remarket_backend.DTO
{
    public class RegisterRequest
    {
       
        public string Name { get; set; } = string.Empty;


        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [MinLength(8)]
        public string Password { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
    }
}