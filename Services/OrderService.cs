using MySql.Data.MySqlClient;
using remarket_backend.Models;
using System.Data;

namespace remarket_backend.Services
{
    public class OrderService : IOrderService
    {
        private readonly string _connString = "Server=localhost;Database=remarket_database;Uid=root;Pwd=root;";

      //Order from buyer
        public async Task<ApiResponse<object>> PlaceOrder(int buyerId, int postId, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();
            using var transaction = await conn.BeginTransactionAsync();//် for Rollback
            try
            {
               
                string userSql = "SELECT account_type, phone_number FROM user WHERE id = @uid";
                using var userCmd = new MySqlCommand(userSql, conn, transaction);
                userCmd.Parameters.AddWithValue("@uid", buyerId);

               string buyerPhone = "No Phone";
                using var userReader = await userCmd.ExecuteReaderAsync();
                if (await userReader.ReadAsync())
                {
                    string role = userReader.GetString("account_type");
                    if (role != "Buyer")
                    {
                        await userReader.CloseAsync();
                        return new ApiResponse<object>(false, "Order with buyerAccount", null, null, currentPath);
                    }
                    buyerPhone = userReader.IsDBNull(userReader.GetOrdinal("phone_number")) ? "No Phone" : userReader.GetString("phone_number");
                }
                else
                {
                    await userReader.CloseAsync();
                    return new ApiResponse<object>(false, "User not found", null, null, currentPath);
                }
                await userReader.CloseAsync();

                //  Post check 
                string postSql = "SELECT User_Id, Price FROM Post WHERE Post_Id = @pid AND is_deleted = 0";
                using var postCmd = new MySqlCommand(postSql, conn, transaction);
                postCmd.Parameters.AddWithValue("@pid", postId);

                int sellerId;
                decimal price;
                using var postReader = await postCmd.ExecuteReaderAsync();
                if (await postReader.ReadAsync())
                {
                    sellerId = postReader.GetInt32("User_Id");
                   price = postReader.GetDecimal("Price");
                }
                else
                {
                    await postReader.CloseAsync();
                    return new ApiResponse<object>(false, "Not found post", null, null, currentPath);
                }
                await postReader.CloseAsync();

                if (sellerId == buyerId)
                    return new ApiResponse<object>(false, "Don't touch own product?Crazy?", null, null, currentPath);

                //  Insert Order
                string insertSql = @"INSERT INTO Orders (User_Id, Post_Id, Order_Date, Total_Amount, Phone_No, Order_Confirm) 
                             VALUES (@uid, @pid, NOW(), @price, @ph, 'Pending')";

                using var insertCmd = new MySqlCommand(insertSql, conn, transaction);
                insertCmd.Parameters.AddWithValue("@uid", buyerId);
                insertCmd.Parameters.AddWithValue("@pid", postId);
                insertCmd.Parameters.AddWithValue("@price", price);
                insertCmd.Parameters.AddWithValue("@ph", buyerPhone); 

                await insertCmd.ExecuteNonQueryAsync();//for inset to database
                await transaction.CommitAsync();// confirm the process

                return new ApiResponse<object>(true, "Order Successful", null, null, currentPath);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return new ApiResponse<object>(false, "Error: " + ex.Message, null, null, currentPath);
            }
        }

        //show the order
        public async Task<ApiResponse<object>> GetOrdersForSeller(int sellerId, string currentPath)
        {
            try
            {
                using var conn = new MySqlConnection(_connString);
                await conn.OpenAsync();

               //Inner Join same Id show respetive data
                string sql = @"SELECT o.Order_Id, o.Order_Date, o.Order_Confirm, p.Post_Id, p.Item_Name, 
                              u.id AS BuyerId, u.name AS BuyerName, o.Phone_No
                       FROM Orders o
                       JOIN Post p ON o.Post_Id = p.Post_Id
                       JOIN user u ON o.User_Id = u.id
                       WHERE p.User_Id = @sid
                       ORDER BY o.Order_Date DESC";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@sid", sellerId);

                var orderList = new List<object>();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    orderList.Add(new
                    {
                        order_id = "ORD_" + reader.GetInt32("Order_Id"),
                        order_at = reader.GetDateTime("Order_Date"),
                        order_status = reader.GetString("Order_Confirm").ToLower(),
                        post_details = new
                        {
                            post_id = "post_" + reader.GetInt32("Post_Id"),
                            post_name = reader.GetString("Item_Name")
                        },
                        buyer_details = new
                        {
                            buyer_id = "buyerId" + reader.GetInt32("BuyerId"),
                            buyer_name = reader.GetString("BuyerName"),
                            buyer_phone = reader.GetString("Phone_No")
                           
                        }
                    });
                }

                return new ApiResponse<object>(true, "Success", orderList, null, currentPath);
            }
            catch (Exception ex)
            {
                return new ApiResponse<object>(false, "Error: " + ex.Message, null, null, currentPath);
            }
        }

       //Order Status (confirm or reject) from seller
        public async Task<ApiResponse<object>> UpdateOrderStatus(int orderId, int sellerId, string status, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            try
            {
                
                string dbStatus = status.ToLower() == "confirm" ? "Confirmed" : "Rejected";

                //  Update Query 
                string sql = @"UPDATE Orders o 
                       JOIN Post p ON o.Post_Id = p.Post_Id 
                       SET o.Order_Confirm = @status 
                       WHERE o.Order_Id = @oid AND p.User_Id = @sid";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@status", dbStatus);
                cmd.Parameters.AddWithValue("@oid", orderId);
                cmd.Parameters.AddWithValue("@sid", sellerId);

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                {
                  
                    var responseData = new List<object> {
                new {
                    order_id = "ord_" + orderId,
                    order_status = status.ToLower(),
                    updated_at = DateTime.UtcNow
                }
            };
                    return new ApiResponse<object>(true, $"Order has been {status.ToLower()}ed!", responseData, null, currentPath);
                }

               //Error
                var apiError = new ApiError
                {
                    Code = "UNAUTHORIZED_ACTION",
                    Details = "You do not have the authority to update this order."
                };
                return new ApiResponse<object>(false, $"Action not allowed.Token ID: {sellerId}", null, apiError, currentPath);
            }
            catch (Exception ex)
            {
                return new ApiResponse<object>(false, "Error: " + ex.Message, null, null, currentPath);
            }
        }
        

        //Order status for buyer
        public async Task<ApiResponse<object>> CancelOrderByBuyer(int orderId, int buyerId, string currentPath)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            try
            {
                
                string sql = @"UPDATE Orders o 
                       SET o.Order_Confirm = 'Cancelled' 
                       WHERE o.Order_Id = @oid AND o.User_Id = @bid AND o.Order_Confirm = 'Pending'";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@oid", orderId);
                cmd.Parameters.AddWithValue("@bid", buyerId);

                int rows = await cmd.ExecuteNonQueryAsync();

                if (rows > 0)
                {
                    return new ApiResponse<object>(true, "Order cancelled", null, null, currentPath);
                }

                
                var apiError = new ApiError
                {
                    Code = "CANCEL_NOT_ALLOWED",
                    Details = "Can't Cancel"
                };
                return new ApiResponse<object>(false, "Action not allowed.", null, apiError, currentPath);
            }
            catch (Exception ex)
            {
                return new ApiResponse<object>(false, "Error: " + ex.Message, null, null, currentPath);
            }
        }

        //Pagination for order
        public async Task<ApiResponse<object>> GetOrdersForSeller(int sellerId, string path, int page = 1, int size = 10)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            string sql = @"SELECT o.Order_Id, o.Order_Date, o.Order_Confirm, p.Item_Name, u.name as BuyerName 
                           FROM Orders o JOIN Post p ON o.Post_Id = p.Post_Id JOIN user u ON o.User_Id = u.id
                           WHERE p.User_Id = @sid LIMIT @size OFFSET @offset";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@sid", sellerId);
            cmd.Parameters.AddWithValue("@size", size);
            cmd.Parameters.AddWithValue("@offset", (page - 1) * size);

            var list = new List<object>();
            using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync())
            {
                list.Add(new
                {
                    order_id = r.GetInt32(0),
                    date = r.GetDateTime(1),
                    status = r.GetString(2),
                    item = r.GetString(3),
                    buyer = r.GetString(4)
                });
            }
            return new ApiResponse<object>(true, "Success", list, null, new ApiMeta { Endpoint = path });
        }
    



//Pagination for Canecel  
public async Task<ApiResponse<object>> GetCancelledOrdersForBuyer(int buyerId, string currentPath, int pageNumber = 1, int pageSize = 10)
        {
            try
            {
                using var conn = new MySqlConnection(_connString);
                await conn.OpenAsync();

                
                int offset = (pageNumber - 1) * pageSize;

                // Buyer's Cancelled Order
                string sql = @"SELECT o.Order_Id, o.Order_Date, o.Order_Confirm, o.Total_Amount, 
                              p.Post_Id, p.Item_Name
                       FROM Orders o
                       JOIN Post p ON o.Post_Id = p.Post_Id
                       WHERE o.User_Id = @bid AND o.Order_Confirm = 'Cancelled'
                       ORDER BY o.Order_Date DESC
                       LIMIT @pageSize OFFSET @offset";

                using var cmd = new MySqlCommand(sql, conn);
                cmd.Parameters.AddWithValue("@bid", buyerId);
                cmd.Parameters.AddWithValue("@pageSize", pageSize);
                cmd.Parameters.AddWithValue("@offset", offset);

                var cancelledList = new List<object>();
                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    cancelledList.Add(new
                    {
                        order_id = "ORD_" + reader.GetInt32("Order_Id"),
                        order_at = reader.GetDateTime("Order_Date"),
                        order_status = reader.GetString("Order_Confirm").ToLower(),
                        total_amount = reader.GetDecimal("Total_Amount"),
                        post_details = new
                        {
                            post_id = "post_" + reader.GetInt32("Post_Id"),
                            post_name = reader.GetString("Item_Name")
                        }
                    });
                }

                //  Pagination Meta Data 
                var metaData = new
                {
                    current_page = pageNumber,
                    page_size = pageSize,
                    endpoint = currentPath
                };

                return new ApiResponse<object>(true, "Success", cancelledList, null, metaData);
            }
            catch (Exception ex)
            {
                return new ApiResponse<object>(false, "Error: " + ex.Message, null, null, currentPath);
            }
        }
    }
}