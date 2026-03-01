//using Microsoft.AspNetCore.Authorization;
//using Microsoft.AspNetCore.Mvc;
//using Microsoft.EntityFrameworkCore;
////using remarket_backend.Data;
//using remarket_backend.DTO;
//using remarket_backend.Models;
//using System.Security.Claims;

//namespace remarket_backend.Controllers
//{
//    [Route("api/profile")]
//    [ApiController]
//    public class ProfileVerifiyController : ControllerBase
//    {
//        private readonly AppDbContext _context;

//        public ProfileVerifiyController(AppDbContext context)
//        {
//            _context = context;
//        }

//        [HttpPatch("v1")]
//        [Authorize]
//        public async Task<IActionResult> VerifyProfile([FromBody] ProfileVerificationRequest request)
//        {
//            try
//            {
//                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value ?? User.FindFirst("id")?.Value;
//                if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized(new { message = "User not found" });
//                int userId = int.Parse(userIdClaim);

//                var user = await _context.user.FirstOrDefaultAsync(u => u.id == userId);
//                if (user == null) return NotFound(new { message = "User not found" });

//              //Address
//                var addressParts = request.street_details.Split('/').Select(p => p.Trim()).ToArray();
//                var newAddress = new tbAddress
//                {
//                    User_Id = userId,
//                    City = request.region,
//                    Home_Number = addressParts.Length > 0 ? addressParts[0] : "N/A",
//                    Street = addressParts.Length > 1 ? addressParts[1] : "Not Specified",
//                    Apt_Number = addressParts.Length > 2 ? addressParts[2] : "N/A",
//                    TownShip = addressParts.Length > 3 ? addressParts[3] : "Not Specified"
//                };
//                _context.tbAddress.Add(newAddress);

//               //link
//                var newSocial = new tbsocial_media_link
//                {
//                    User_Id = userId,
//                    SocialMediaLinkUrl = request.social_link 
//                };
//                _context.social_media_link.Add(newSocial);

//                await _context.SaveChangesAsync();

               
//                user.is_trusted = 1;
//                user.Social_Media_Link_Id = newSocial.SocialMediaLinkId;

               
//                await _context.SaveChangesAsync();

//                return Ok(new
//                {
//                    success = true,
//                    user = new
//                    {
//                        name = user.Name,
//                        IsTrusted = 1,
//                        address = $"{request.region}, {request.street_details}",
//                        link = request.social_link
//                    }
//                });
//            }
//            catch (Exception ex)
//            {
//                return BadRequest(new { success = false, message = ex.Message });
//            }
//        }
//    }
//}