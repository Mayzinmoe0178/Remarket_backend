using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Org.BouncyCastle.Asn1.Ocsp;
using remarket_backend.Services;
using System.Security.Claims;
using remarket_backend.DTO;

namespace remarket_backend.Controllers
{
    [Authorize]
    [Route("api/orders")]
    [ApiController]
    public class OrderController : ControllerBase
    {
        private readonly IOrderService _orderService;

        public OrderController(IOrderService orderService)
        {
            _orderService = orderService;
        }

        //Place_Order from buyer
        [HttpPost("place-order/{postId}")]
        public async Task<IActionResult> PlaceOrder(int postId)
        {
            // currentPath 
            string currentPath = Request.Path.Value ?? "/api/orders/place-order";

            var userIdClaim = User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

            // 3-parameter  to the service
            var result = await _orderService.PlaceOrder(int.Parse(userIdClaim), postId, currentPath);

            if (result.Success) return Ok(result);
            return BadRequest(result);
        }

        //the order view from seller
        [HttpGet("seller-dashboard")]
        public async Task<IActionResult> GetSellerOrders()
        {
            // currentPath variable 
            string currentPath = Request.Path.Value ?? "/api/orders/seller-dashboard";

            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

           
            var result = await _orderService.GetOrdersForSeller(int.Parse(userIdClaim), currentPath);

            if (result.Success) return Ok(result);
            return BadRequest(result);
        }

        // Order for pagination
       [ HttpGet("seller-dashboard/pagination")]
           public async Task<IActionResult> GetSellerOrders([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            string currentPath = Request.Path.Value ?? "/api/orders/seller-dashboard";

           
            var userIdClaim = User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

            var result = await _orderService.GetOrdersForSeller(int.Parse(userIdClaim), currentPath, pageNumber, pageSize);
            return result.Success ? Ok(result) : BadRequest(result);
        }


        //Order Confirm or Reject from seller
        [HttpPatch("{orderId}")]
        public async Task<IActionResult> UpdateOrder(int orderId, [FromBody] StatusUpdateRequest request)
        {
            
            string currentPath = Request.Path.Value ?? $"/api/orders/{orderId}";

            // Login Seller "s ID get from Claim 
            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

            // Service to orderId, sellerId and status (confirm/reject) 
            var result = await _orderService.UpdateOrderStatus(orderId, int.Parse(userIdClaim), request.order_status, currentPath);

            if (result.Success) return Ok(result);

           //error
            if (result.Error?.Code == "UNAUTHORIZED_ACTION") return StatusCode(403, result);
            return BadRequest(result);
        }
       
        //Cancel Order from Buyer
        [HttpPatch("cancel-order/{orderId}")]//from buyer
        public async Task<IActionResult> CancelOrder(int orderId)
        {
            string currentPath = Request.Path.Value ?? $"/api/orders/cancel-order/{orderId}";

            // Login with buyerId
            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;//select id from JWT
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();//not found 404 error

            var result = await _orderService.CancelOrderByBuyer(orderId, int.Parse(userIdClaim), currentPath);// To service

            if (result.Success) return Ok(result);
            return BadRequest(result);
        }

       //Pagination for cancel
        [HttpGet("buyer/cancelled-orders")]
        public async Task<IActionResult> GetBuyerCancelledOrders([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 10)
        {
            string currentPath = Request.Path.Value ?? "/api/orders/buyer/cancelled-orders";


            //select BuyerId
            var userIdClaim = User.FindFirst("id")?.Value ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();

           
            var result = await _orderService.GetCancelledOrdersForBuyer(int.Parse(userIdClaim), currentPath, pageNumber, pageSize);

            if (result.Success) return Ok(result);
            return BadRequest(result);
        }
    }
}