using Microsoft.AspNetCore.Hosting;
using MySql.Data.MySqlClient;
using remarket_backend.DTO;
using remarket_backend.Models;
using System.Data;
using YourProject.Models;

namespace remarket_backend.Services
{
    public class PostService : IPostService
    {
        private readonly string _connString = "Server=localhost;Database=remarket_database;Uid=root;Pwd=root;";
        private readonly IWebHostEnvironment _env;//််for path

        public PostService(IWebHostEnvironment env)
        {
            _env = env;
        }


        //For Post Image
        public async Task<string> SaveImageFromBase64(string base64String, int ownerId, string type)
        {
            var base64Data = base64String.Contains(",") ? base64String.Split(',')[1] : base64String;
            byte[] imageBytes = Convert.FromBase64String(base64Data);

            string subFolder = type.ToLower() == "post" ? "posts" : "profiles";
            string rootPath = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            string directoryPath = Path.Combine(rootPath, "uploads", subFolder);

            if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);

            string fileName = $"{type}_{ownerId}_{Guid.NewGuid()}.jpg";
            string filePath = Path.Combine(directoryPath, fileName);
            await File.WriteAllBytesAsync(filePath, imageBytes);

            return $"uploads/{subFolder}/{fileName}";
        }

        public async Task<ApiResponse<object>> CreatePost(int userId, PostRequest request, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

           
            string checkUserSql = "SELECT account_type FROM user WHERE id = @uid";
            using var checkUserCmd = new MySqlCommand(checkUserSql, conn);
            checkUserCmd.Parameters.AddWithValue("@uid", userId);
            var role = (await checkUserCmd.ExecuteScalarAsync())?.ToString();

            if (role != "Seller")
                return new ApiResponse<object>(false, "Only sellers can create posts.");

            using var transaction = await conn.BeginTransactionAsync();

         
            try
            {
                string postSql = @"INSERT INTO `Post` (Item_Name, User_Id, Price, Description, Item_Condition, Item_Status) 
                                  VALUES (@name, @userId, @price, @desc, @condition, @status);
                                  SELECT LAST_INSERT_ID();";

                int newPostId;
                using (var cmd = new MySqlCommand(postSql, conn, transaction))
                {
                    cmd.Parameters.AddWithValue("@name", request.ItemName);
                    cmd.Parameters.AddWithValue("@userId", userId);
                    cmd.Parameters.AddWithValue("@price", request.Price);
                    cmd.Parameters.AddWithValue("@desc", request.Description ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@condition", request.ItemCondition ?? "Used");
                    cmd.Parameters.AddWithValue("@status", request.ItemStatus ?? "Active");
                    newPostId = Convert.ToInt32(await cmd.ExecuteScalarAsync());
                }

                if (request.PostImage != null)
                {
                    foreach (var base64 in request.PostImage)
                    {
                        string savedPath = await SaveImageFromBase64(base64, newPostId, "Post");
                        string imgSql = "INSERT INTO Image (Image_Path, Owner_Id, Owner_Type) VALUES (@path, @id, 'Post')";
                        using var imgCmd = new MySqlCommand(imgSql, conn, transaction);
                        imgCmd.Parameters.AddWithValue("@path", savedPath);
                        imgCmd.Parameters.AddWithValue("@id", newPostId);
                        await imgCmd.ExecuteNonQueryAsync();
                    }
                }

                await transaction.CommitAsync();
                return new ApiResponse<object>(true, "Post Created Successfully", new { post_id = newPostId }, null, currentPath);
            }
            catch
            {
                await transaction.RollbackAsync();
                throw; 
            }
        }


        //for Update Post
        public async Task<ApiResponse<object>> UpdatePost(int postId, int userId, PostRequest request, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();
            try
            {
                string checkSql = "SELECT User_Id FROM Post WHERE Post_Id = @postId AND is_deleted = 0";
                using var checkCmd = new MySqlCommand(checkSql, conn);
                checkCmd.Parameters.AddWithValue("@postId", postId);
                var ownerId = await checkCmd.ExecuteScalarAsync();

                if (ownerId == null) return new ApiResponse<object>(false, "Post not found.");
                if (Convert.ToInt32(ownerId) != userId)
                    return new ApiResponse<object>(false, "Unauthorized access.", null, new ApiError { Code = "ACCESS_DENIED", Details = "You can only edit your own posts." }, currentPath);

                string updateSql = "UPDATE Post SET Item_Name = @name, Price = @price, Description = @desc WHERE Post_Id = @postId";
                using var cmd = new MySqlCommand(updateSql, conn);
                cmd.Parameters.AddWithValue("@name", request.ItemName);
                cmd.Parameters.AddWithValue("@price", request.Price);
                cmd.Parameters.AddWithValue("@desc", request.Description);
                cmd.Parameters.AddWithValue("@postId", postId);
                await cmd.ExecuteNonQueryAsync();

                return new ApiResponse<object>(true, "Post updated successfully", new { post_id = postId }, null, currentPath);
            }
            catch (Exception ex) { return new ApiResponse<object>(false, "Database error: " + ex.Message); }
        }


        //For Delete for Post
        public async Task<ApiResponse<object>> DeletePost(int postId, int userId, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();
            try
            {
                string checkSql = "SELECT User_Id FROM Post WHERE Post_Id = @postId AND is_deleted = 0";
                using var checkCmd = new MySqlCommand(checkSql, conn);
                checkCmd.Parameters.AddWithValue("@postId", postId);
                var ownerId = await checkCmd.ExecuteScalarAsync();

                if (ownerId == null) return new ApiResponse<object>(false, "Post not found.");
                if (Convert.ToInt32(ownerId) != userId)
                    return new ApiResponse<object>(false, "Unauthorized access.", null, new ApiError { Code = "ACCESS_DENIED", Details = "Only the owner can delete this post." }, currentPath);

                string deleteSql = "UPDATE Post SET is_deleted = 1 WHERE Post_Id = @postId";
                using var cmd = new MySqlCommand(deleteSql, conn);
                cmd.Parameters.AddWithValue("@postId", postId);
                await cmd.ExecuteNonQueryAsync();

                return new ApiResponse<object>(true, "The post was successfully deleted.", new { post_id = postId }, null, currentPath);
            }
            catch (Exception ex) { return new ApiResponse<object>(false, "Error: " + ex.Message); }
        }


        //Pagination for Post
        public async Task<ApiResponse<object>> GetPagedPosts(int pageNumber, int pageSize, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            int skip = (pageNumber - 1) * pageSize;

          
            string countSql = "SELECT COUNT(*) FROM Post WHERE is_deleted = 0";
            using var countCmd = new MySqlCommand(countSql, conn);
            int totalRecords = Convert.ToInt32(await countCmd.ExecuteScalarAsync());

            
            string dataSql = @"SELECT p.*, GROUP_CONCAT(i.Image_Path) AS ImagePaths
                              FROM Post p
                              LEFT JOIN Image i ON p.Post_Id = i.Owner_Id AND i.Owner_Type = 'Post'
                              WHERE p.is_deleted = 0
                              GROUP BY p.Post_Id
                              ORDER BY p.Created_At DESC
                              LIMIT @limit OFFSET @offset;";

            using var cmd = new MySqlCommand(dataSql, conn);
            cmd.Parameters.AddWithValue("@limit", pageSize);
            cmd.Parameters.AddWithValue("@offset", skip);

            var posts = new List<object>();
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var rawPaths = reader.IsDBNull("ImagePaths") ? "" : reader.GetString("ImagePaths");
                posts.Add(new
                {
                    PostId = reader.GetInt32("Post_Id"),
                    ItemName = reader.GetString("Item_Name"),
                    Price = reader.GetDecimal("Price"),
                    Description = reader.IsDBNull("Description") ? null : reader.GetString("Description"),
                    ItemCondition = reader.IsDBNull("Item_Condition") ? "Used" : reader.GetString("Item_Condition"),
                    ItemStatus = reader.IsDBNull("Item_Status") ? "Active" : reader.GetString("Item_Status"),
                    PostImages = string.IsNullOrEmpty(rawPaths) ? new List<string>() : rawPaths.Split(',').ToList()
                });
            }

            var metadata = new ApiMeta
            {
                TotalRecords = totalRecords,
                PageSize = pageSize,
                CurrentPage = pageNumber,
                TotalPages = (int)Math.Ceiling((double)totalRecords / pageSize),
                Endpoint = currentPath
            };

            return new ApiResponse<object>(true, "Success", posts, null, metadata);
        }

        public async Task<ApiResponse<object>> HandlePostView(int postId, int userId, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            string checkPostSql = "SELECT is_deleted FROM post WHERE Post_Id = @postId";
            using var postCmd = new MySqlCommand(checkPostSql, conn);
            postCmd.Parameters.AddWithValue("@postId", postId);

            var isDeletedResult = await postCmd.ExecuteScalarAsync();

            if (isDeletedResult == null || Convert.ToInt32(isDeletedResult) == 1)
            {
             
                return new ApiResponse<object>(false, "Post not found ");
            }
            string checkUserSql = "SELECT account_type FROM user WHERE id = @uid";
            using var checkCmd = new MySqlCommand(checkUserSql, conn);
            checkCmd.Parameters.AddWithValue("@uid", userId);
            var role = (await checkCmd.ExecuteScalarAsync())?.ToString();

            if (role != "Buyer")
            {
                return new ApiResponse<object>(true, "Only buyer can view of post ");
            }

            string updateSql = "UPDATE Post SET View_Count = View_Count + 1 WHERE Post_Id = @postId";
            using var updateCmd = new MySqlCommand(updateSql, conn);
            updateCmd.Parameters.AddWithValue("@postId", postId);
            await updateCmd.ExecuteNonQueryAsync();

            return new ApiResponse<object>(true, "View count updated successfully.");
        }
    }
}