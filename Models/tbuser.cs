using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace remarket_backend.Models
{
    [Table("user")]
    public class tbuser
    {
        public int id {  get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("phone_number")]
        [Column("phone_number")]
        public string PhoneNumber { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;

        public int is_trusted { get; set; } 
        public int is_verified { get; set; }

        [Column("Address_Id")]
        public int? Address_Id { get; set; }

        [Column("Social_Media_Link_Id")]
        public int? Social_Media_Link_Id { get; set; }

        public tbAccount_type Account_Type { get; set; }
    }
}
