using System.Text.Json.Serialization;

namespace remarket_backend.Models
{
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public T Data { get; set; }//User also post data
        public ApiError Error { get; set; } 
        public object Meta { get; set; }



        public ApiResponse()
        {
            
        }

        public ApiResponse(bool success, string message, T data = default, ApiError error = null,string currentEndpoint="/api/posts")
        {
            Success = success;
            Message = message;
            Data = data;
            Error = error;
            Meta = new ApiMeta
            {
                Timestamp = DateTime.UtcNow,
                Endpoint = currentEndpoint
            };
        }
        public ApiResponse(bool success, string message, T data, ApiError error, object metaData)
        {
            Success = success;
            Message = message;
            Data = data;
            Error = error;
            Meta = metaData; 
        }
    }

    public class ApiError
    {
        public string Code { get; set; }
        public string Details { get; set; }
    }

    public class ApiMeta
    {
        public string Endpoint { get; set; }
        public DateTime Timestamp { get; set; }


        // for pagination


        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? TotalRecords { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? TotalPages { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? PageSize { get; set; }

        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public int? CurrentPage { get; set; }
    }
    
}