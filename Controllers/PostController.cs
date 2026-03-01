using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using remarket_backend.DTO;
using remarket_backend.Services;
using System.Security.Claims;

namespace remarket_backend.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class PostController : ControllerBase
    {
        private readonly IPostService _postService;

        public PostController(IPostService postService)
        {
            _postService = postService;
        }


        //To Create Post
        [HttpPost]
        public async Task<IActionResult> CreatePost([FromBody] PostRequest request)
        {
            string currentPath = Request.Path.Value ?? "/api/post";
            var userIdClaim = User.FindFirst("id")?.Value;

            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

          
            var result = await _postService.CreatePost(int.Parse(userIdClaim), request, currentPath);
            return result.Success ? Ok(result) : BadRequest(result);
        }


        //Update Post

        [HttpPatch("{postId}")]
        public async Task<IActionResult> UpdatePost(int postId, [FromBody] PostRequest request)
        {
            try
            {
                string currentPath = Request.Path.Value ?? "/api/post/update";
                var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userIdClaim))
                    return Unauthorized(new { success = false, message = "Session expired." });

                var result = await _postService.UpdatePost(postId, int.Parse(userIdClaim), request, currentPath);

                if (result.Success) return Ok(result);
                return BadRequest(result);
            }
            catch (Exception)
            {
                return StatusCode(500, new { success = false, message = "Internal server error." });
            }
        }

        // Delete Post
        [HttpDelete("{postId}")]
        public async Task<IActionResult> DeletePost(int postId) 
        {
            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { success = false, message = "Session expired." });

            string currentPath = Request.Path.Value ?? "";

            
            var result = await _postService.DeletePost(postId, int.Parse(userIdClaim), currentPath);

            if (result.Success) return Ok(result);
            return BadRequest(result);
        }


        //pagination for Post
        [HttpGet("me/posts/{userId}")]
        public async Task<IActionResult> GetAllPosts([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {


            string currentPath = Request.Path;
            // Service ,Pagination method
            var response = await _postService.GetPagedPosts(pageNumber, pageSize, currentPath);

            if (response.Success)
            {
                return Ok(response); // Status 200 OK
            }

            return BadRequest(response); // Status 400 Bad Request
        }


        [HttpPost("view/{postId}")]
        public async Task<IActionResult> RecordView(int postId)
        {

            var userIdClaim = User.FindFirst("id");

            if (userIdClaim == null)
            {
                return Unauthorized(new { message = "Invalid token." });
            }

            int userId = int.Parse(userIdClaim.Value);
            //viewed_post_1
            string cookieKey = $"viewed_post_{postId}";
            
            //post cookie in browser
            if (Request.Cookies.ContainsKey(cookieKey))
            {
                return Ok(new { message = "Already viewed recently." });
            }

            var result = await _postService.HandlePostView(postId, userId, Request.Path.Value);

            if (result.Success)
            {
               
                var options = new CookieOptions { Expires = DateTime.Now.AddDays(1) };
                Response.Cookies.Append(cookieKey, "true", options);
            }

            return Ok(result);
        }
    }
}