using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;


namespace remarket_backend.Models
{
    [Table("Post")]
    public class tbPost
    {
        [Key]
        [Column("Post_Id")]
        public int PostId { get; set; }

        [Column("Item_Name")]
        public string ItemName { get; set; } = string.Empty;

        [Column("User_Id")]
        public int UserId { get; set; }

        [Column("Price")]
        public decimal Price { get; set; }

        [Column("Description")]
        public string? Description { get; set; }

        [Column("Item_Condition")]
        public string ItemCondition { get; set; } = "Used";

        [Column("Item_Status")]
        public string ItemStatus { get; set; } = "Active";

        [Column("Created_At")]
        public DateTime? CreatedAt { get; set; }

        [Column("Updated_At")]
        public DateTime? UpdatedAt { get; set; }

        [Column("View_Count")]
        public int ViewCount { get; set; } = 0;


        [JsonPropertyName("post_image")]
        public List<string> PostImage { get; set; } = new List<string>();
    }
}