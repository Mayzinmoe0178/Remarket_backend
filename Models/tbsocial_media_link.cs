using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace remarket_backend.Models
{
    [Table("social_media_link")] 
    public class tbsocial_media_link
    {
        [Key] 
        [Column("Social_Media_Link_Id")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SocialMediaLinkId { get; set; }

        [Required]
        [Column("Social_Media_Link")]
        [StringLength(255)]
        public string SocialMediaLinkUrl { get; set; } = string.Empty;

        [Column("User_Id")]
        public int? User_Id { get; set; }

      
    }
}