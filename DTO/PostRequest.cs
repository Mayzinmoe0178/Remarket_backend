using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace remarket_backend.DTO
{
    public class PostRequest
    {
        [JsonPropertyName("post_id")]
        public int PostId { get; set; }

        [JsonPropertyName("item_name")]
        public string ItemName { get; set; } = string.Empty;

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("description")]
        public string? Description { get; set; }

        [JsonPropertyName("item_condition")]
        public string ItemCondition { get; set; } = "Used";

        [JsonPropertyName("item_status")]
        public string ItemStatus { get; set; } = "Active";

        [JsonPropertyName("post_image")]
        public List<string> PostImage { get; set; } = new List<string>();
    }
}