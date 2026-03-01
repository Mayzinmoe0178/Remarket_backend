using System.ComponentModel.DataAnnotations;

namespace remarket_backend.Models
{
    public class tbImage
    {
        [Key]
        public int Image_Id { get; set; }
        public string Image_Path { get; set; }
        public string? Image_Url { get; set; }
        public int Owner_Id { get; set; }
        public string Owner_Type { get; set; } 
    }
}