using remarket_backend.Models;

namespace remarket_backend.Services
{
    public interface IOrderService
    {
        // Buyer 
        Task<ApiResponse<object>> PlaceOrder(int buyerId, int postId,string currentPath);

        //်for seller
        Task<ApiResponse<object>> GetOrdersForSeller(int sellerId, string currentPath);

        Task<ApiResponse<object>> UpdateOrderStatus(int orderId, int sellerId, string status, string currentPath);

        Task<ApiResponse<object>> CancelOrderByBuyer(int orderId, int buyerId, string currentPath);

       Task<ApiResponse<object>> GetCancelledOrdersForBuyer(int buyerId, string currentPath, int pageNumber = 1, int pageSize = 10);

        Task<ApiResponse<object>> GetOrdersForSeller(int sellerId, string currentPath, int pageNumber = 1, int pageSize = 10);
    }
}
