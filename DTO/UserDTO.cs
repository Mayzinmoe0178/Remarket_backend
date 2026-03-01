namespace remarket_backend.DTO
{
    public class UserDTO
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? ImagePath { get; set; }

        public bool IsTrusted { get; set; }
        public bool IsVerified { get; set; }
        public string Address { get; set; } = string.Empty;
        public string SocialLink { get; set; } = string.Empty;
        public int SoldCount { get; set; }
        public int OrderedCount { get; set; }
        public int CancelCount { get; set; }
    }
}