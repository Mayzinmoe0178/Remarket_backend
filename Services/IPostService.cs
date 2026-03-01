using remarket_backend.DTO;
using remarket_backend.Models;

namespace remarket_backend.Services
{
    public interface IPostService
    {
        Task<ApiResponse<object>> GetPagedPosts(int pageNumber, int pageSize,string currentPath);
        Task<ApiResponse<object>> CreatePost(int userId, PostRequest request, string currentPath);
        Task<ApiResponse<object>> UpdatePost(int postId, int userId, PostRequest request, string currentPath);
        Task<ApiResponse<object>> DeletePost(int postId, int userId, string currentPath);

       // Task<ApiResponse<object>> IncrementViewCount(int postId); 
        Task<string> SaveImageFromBase64(string base64String, int ownerId, string type);

        Task<ApiResponse<object>> HandlePostView(int postId, int userId, string currentPath);
    }
}
