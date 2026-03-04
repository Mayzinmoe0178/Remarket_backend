using Google.Apis.Auth;
using MailKit.Net.Smtp;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using MimeKit;
using MySql.Data.MySqlClient;
using remarket_backend.DTO;
using remarket_backend.Models;
using System;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace remarket_backend.Services
{
    public class AuthService : IAuthService
    {
        private readonly string _connString;
        private readonly IConfiguration _config;

        public AuthService(IConfiguration config)
        {
            _config = config;
           
            _connString = _config.GetConnectionString("DefaultConnection") ?? "Server=localhost;Database=remarket_database;Uid=root;Pwd=root;";
        }

       

        private async Task SendEmailAsync(string targetEmail, string otp)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Remarket", _config["EmailSettings:SenderEmail"]));
            message.To.Add(MailboxAddress.Parse(targetEmail));
            message.Subject = "Your OTP Code";
            message.Body = new TextPart("plain") { Text = $"Your OTP code is: {otp}" };

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync("smtp.gmail.com", 587, MailKit.Security.SecureSocketOptions.StartTls);
            await smtp.AuthenticateAsync(_config["EmailSettings:SenderEmail"], _config["EmailSettings:AppPassword"]);
            await smtp.SendAsync(message);
            await smtp.DisconnectAsync(true);
        }

        private string GenerateAccessToken(int userId)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_config["Jwt:Key"] ?? "your_very_long_secret_key_remarket_123456789");

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim("id", userId.ToString())
                }),
                Expires = DateTime.UtcNow.AddMinutes(15),
                SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(key), SecurityAlgorithms.HmacSha256Signature),
                Issuer = _config["Jwt:Issuer"],
                Audience = _config["Jwt:Audience"]
            };

            var token = tokenHandler.CreateToken(tokenDescriptor);
            return tokenHandler.WriteToken(token);
        }

        private string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }

        public async Task<ApiResponse<string>> RegisterUser(RegisterRequest request)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            // 1. Email Check
            string checkSql = "SELECT COUNT(*) FROM user WHERE email=@email";
            using (var checkCmd = new MySqlCommand(checkSql, conn))
            {
                checkCmd.Parameters.AddWithValue("@email", request.Email);
                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) > 0)
                    return new ApiResponse<string>(false, "Email is already registered.");
            }

            // 2. Insert User
            string otp = new Random().Next(100000, 999999).ToString();
            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);

            string insertSql = @"INSERT INTO `user` (`name`, `email`, `phone_number`, `password`, `otp_code`, `otp_expiry`, `is_verified`) 
                                 VALUES (@name, @email, @phone, @pass, @otp, @expiry, 0)";

            using (var cmd = new MySqlCommand(insertSql, conn))
            {
                cmd.Parameters.AddWithValue("@name", request.Name);
                cmd.Parameters.AddWithValue("@email", request.Email);
                cmd.Parameters.AddWithValue("@phone", request.PhoneNumber);
                cmd.Parameters.AddWithValue("@pass", hashedPassword);
                cmd.Parameters.AddWithValue("@otp", otp);
                cmd.Parameters.AddWithValue("@expiry", DateTime.UtcNow.AddMinutes(10));
                await cmd.ExecuteNonQueryAsync();
            }

            await SendEmailAsync(request.Email, otp);
            return new ApiResponse<string>(true, "OTP sent to your email.", null, null, "/api/auth/register");
        }

        public async Task<ApiResponse<object>> LoginUser(LoginRequest request)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            string sql = "SELECT id, password, is_verified FROM user WHERE email=@email";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@email", request.Email);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                int userId = reader.GetInt32("id");
                string hashedPassword = reader.GetString("password");
                bool isVerified = reader.GetBoolean("is_verified");

                if (!BCrypt.Net.BCrypt.Verify(request.Password, hashedPassword))
                    return new ApiResponse<object>(false, "Invalid email or password.");

                if (!isVerified)
                    return new ApiResponse<object>(false, "Please verify your email first.");

                reader.Close();

                // Token Generation
                string accessToken = GenerateAccessToken(userId);
                string refreshToken = GenerateRefreshToken();

                // Save Refresh Token
                string saveTokenSql = "INSERT INTO user_refresh_tokens (user_id, token, expiry_date) VALUES (@uid, @token, @expiry)";
                using var saveCmd = new MySqlCommand(saveTokenSql, conn);
                saveCmd.Parameters.AddWithValue("@uid", userId);
                saveCmd.Parameters.AddWithValue("@token", refreshToken);
                saveCmd.Parameters.AddWithValue("@expiry", DateTime.UtcNow.AddDays(7));
                await saveCmd.ExecuteNonQueryAsync();

                return new ApiResponse<object>(true, "Login Successfully", new { AccessToken = accessToken, RefreshToken = refreshToken, UserId = userId }, null, "/api/auth/login");
            }

            return new ApiResponse<object>(false, "User not found.");
        }

        public async Task<ApiResponse<object>> RefreshAccessToken(string refreshToken)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            string sql = "SELECT user_id FROM user_refresh_tokens WHERE token = @token AND expiry_date > @now";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@token", refreshToken);
            cmd.Parameters.AddWithValue("@now", DateTime.UtcNow);

            var userIdObj = await cmd.ExecuteScalarAsync();

            if (userIdObj != null)
            {
                int userId = Convert.ToInt32(userIdObj);
                string newAccessToken = GenerateAccessToken(userId);

                return new ApiResponse<object>(true, "Token refreshed", new { AccessToken = newAccessToken }, null, "/api/auth/refresh-token");
            }

            return new ApiResponse<object>(false, "Invalid or expired refresh token.");
        }

        //forgotpassword

        public async Task<ApiResponse<string>> ForgotPassword(string email)

        {

            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();


            string sql = "SELECT COUNT(*) FROM user WHERE email=@email";

            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@email", email);

            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) == 0)

                return new ApiResponse<string>(false, "User with this email does not exist.");


            string otp = new Random().Next(100000, 999999).ToString();

            string updateSql = "UPDATE user SET otp_code=@otp, otp_expiry=@expiry WHERE email=@email";

            using var upCmd = new MySqlCommand(updateSql, conn);

            upCmd.Parameters.AddWithValue("@otp", otp);

            upCmd.Parameters.AddWithValue("@expiry", DateTime.UtcNow.AddMinutes(10));

            upCmd.Parameters.AddWithValue("@email", email);

            await upCmd.ExecuteNonQueryAsync();


            await SendEmailAsync(email, otp);

            return new ApiResponse<string>(true, "OTP sent to your email.", null, null, "/api/auth/forgot-password");

        }


        //verify Email to send Otp

        public async Task<ApiResponse<string>> VerifyEmail(string email, string otp)

        {

            using var conn = new MySqlConnection(_connString);

            await conn.OpenAsync();


            string sql = "SELECT otp_code, otp_expiry FROM user WHERE email = @email";

            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@email", email);

            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())

            {

                string dbOtp = reader.GetString("otp_code");

                DateTime expiry = reader.GetDateTime("otp_expiry");


                if (dbOtp != otp)

                {

                    return new ApiResponse<string>(false, "Invalid OTP code.");

                }


                if (expiry < DateTime.UtcNow)

                {

                    return new ApiResponse<string>(false, "OTP has expired.");

                }

                reader.Close();


                string updateSql = "UPDATE user SET is_verified = 1, otp_code = NULL WHERE email = @email";

                using var upCmd = new MySqlCommand(updateSql, conn);

                upCmd.Parameters.AddWithValue("@email", email);

                await upCmd.ExecuteNonQueryAsync();

                return new ApiResponse<string>(true, "Email verified successfully.", null, null, "/api/auth/verify-email");

            }

            return new ApiResponse<string>(false, "User not found.");

        }


        //Resend Otp

        public async Task<ApiResponse<string>> ResendOtp(string email)

        {

            using var conn = new MySqlConnection(_connString);

            await conn.OpenAsync();

            //check user with email

            string checkUserSql = "SELECT COUNT(*) FROM user WHERE email = @email";

            using var checkCmd = new MySqlCommand(checkUserSql, conn);

            checkCmd.Parameters.AddWithValue("@email", email);

            if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)

            {

                return new ApiResponse<string>(false, "User not found.");

            }


            string newOtp = new Random().Next(100000, 999999).ToString();

            DateTime newExpiry = DateTime.UtcNow.AddMinutes(10);


            string updateSql = "UPDATE user SET otp_code = @otp, otp_expiry = @expiry WHERE email = @email";

            using var upCmd = new MySqlCommand(updateSql, conn);

            upCmd.Parameters.AddWithValue("@otp", newOtp);

            upCmd.Parameters.AddWithValue("@expiry", newExpiry);

            upCmd.Parameters.AddWithValue("@email", email);

            await upCmd.ExecuteNonQueryAsync();


            try

            {

                await SendEmailAsync(email, newOtp);

                return new ApiResponse<string>(true, "A new OTP has been sent to your email.", null, null, "/api/auth/resend-otp");

            }

            catch (Exception ex)

            {

                return new ApiResponse<string>(false, "Failed to send email. Please try again.");

            }

        }


        //Reset password

        public async Task<ApiResponse<string>> ResetPassword(ResetPasswordRequest request)

        {

            using var conn = new MySqlConnection(_connString);

            await conn.OpenAsync();


            string hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);


            string sql = "UPDATE user SET password = @pass WHERE email = @email";

            using var cmd = new MySqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@pass", hashedPassword);

            cmd.Parameters.AddWithValue("@email", request.Email);

            int result = await cmd.ExecuteNonQueryAsync();//to Update the data

            if (result > 0)//at least one person

                return new ApiResponse<string>(true, "Password has been reset successfully.", null, null, "/api/auth/reset-password");

            return new ApiResponse<string>(false, "Failed to reset password.");

        }


        public async Task<ApiResponse<UserDTO>> GetUserProfile(int userId)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            string sql = @"
            SELECT u.name, u.email, u.phone_number, u.is_trusted, 
                   i.Image_Path,
                   CONCAT(IFNULL(a.Home_Number,''), ' ', IFNULL(a.Street,''), ' ', IFNULL(a.TownShip,''), ' ', IFNULL(a.City,'')) AS FullAddress,
                   s.Social_Media_Link AS Social_Media_Link
            FROM user u 
            LEFT JOIN Image i ON u.id = i.Owner_Id AND i.Owner_Type = 'User'
            LEFT JOIN address a ON u.id = a.User_Id
            LEFT JOIN social_media_link s ON u.id = s.User_Id
            WHERE u.id = @id 
            ORDER BY i.Image_Id DESC LIMIT 1";

            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", userId);

            using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                var userData = new UserDTO
                {
                    Name = reader.IsDBNull("name") ? "User" : reader.GetString("name"),
                    Email = reader.IsDBNull("email") ? "" : reader.GetString("email"),
                    PhoneNumber = reader.IsDBNull("phone_number") ? "" : reader.GetString("phone_number"),
                    ImagePath = reader.IsDBNull("Image_Path") ? null : reader.GetString("Image_Path"),
                    IsTrusted = !reader.IsDBNull("is_trusted") && Convert.ToInt32(reader["is_trusted"]) == 1,
                    Address = reader.IsDBNull("FullAddress") ? "" : reader.GetString("FullAddress"),
                    SocialLink = reader.IsDBNull("Social_Media_Link") ? "" : reader.GetString("Social_Media_Link")
                };
                return new ApiResponse<UserDTO>(true, "Success", userData);
            }
            return new ApiResponse<UserDTO>(false, "User not found");
        }

       
        public async Task<ApiResponse<object>> GoogleLogin(string idToken)
        {
            try
            {
                
                var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, new GoogleJsonWebSignature.ValidationSettings
                {
                   
                    Audience = new[] { _config["Google:ClientId"] ?? "407408718192.apps.googleusercontent.com" }
                });

                using var conn = new MySqlConnection(_connString);
                await conn.OpenAsync();

              
                string checkSql = "SELECT id FROM user WHERE email=@email";
                int userId = 0;
                using (var cmd = new MySqlCommand(checkSql, conn))
                {
                    cmd.Parameters.AddWithValue("@email", payload.Email);
                    var result = await cmd.ExecuteScalarAsync();
                    if (result != null) userId = Convert.ToInt32(result);
                }

               
                if (userId == 0)
                {
                    string insertSql = @"INSERT INTO user (name, email, password, is_verified) 
                                 VALUES (@name, @email, @pass, 1); 
                                 SELECT LAST_INSERT_ID();";
                    using var insCmd = new MySqlCommand(insertSql, conn);
                    insCmd.Parameters.AddWithValue("@name", payload.Name);
                    insCmd.Parameters.AddWithValue("@email", payload.Email);
                   
                    insCmd.Parameters.AddWithValue("@pass", BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()));
                    userId = Convert.ToInt32(await insCmd.ExecuteScalarAsync());
                }

                //  Token 
                string accessToken = GenerateAccessToken(userId);
                string refreshToken = GenerateRefreshToken();

                //  Refresh Token 
                string saveTokenSql = "INSERT INTO user_refresh_tokens (user_id, token, expiry_date) VALUES (@uid, @token, @expiry)";
                using var saveCmd = new MySqlCommand(saveTokenSql, conn);
                saveCmd.Parameters.AddWithValue("@uid", userId);
                saveCmd.Parameters.AddWithValue("@token", refreshToken);
                saveCmd.Parameters.AddWithValue("@expiry", DateTime.UtcNow.AddDays(7));
                await saveCmd.ExecuteNonQueryAsync();

                return new ApiResponse<object>(true, "Google Login Success", new { AccessToken = accessToken, RefreshToken = refreshToken, UserId = userId }, null, "/api/auth/google-login");
            }
            catch (Exception ex)
            {
                return new ApiResponse<object>(false, "Invalid Google Token: " + ex.Message);
            }
        }

        public async Task<ApiResponse<string>> UpdateUserProfile(int userId, UserUpdateDto request)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

          //ှ‌ေSave Image
            if (!string.IsNullOrEmpty(request.Base64Image))
            {
                string imagePath = await SaveImageFromBase64(request.Base64Image, userId, "User");

               
                string imageSql = "INSERT INTO Image (Image_Path, Owner_Id, Owner_Type) VALUES (@path, @id, 'User')";
                using var imgCmd = new MySqlCommand(imageSql, conn);
                imgCmd.Parameters.AddWithValue("@path", imagePath);
                imgCmd.Parameters.AddWithValue("@id", userId);
                await imgCmd.ExecuteNonQueryAsync();
            }

          
            string userSql = "UPDATE user SET name = @name, phone_number = @phone WHERE id = @id";
            using var userCmd = new MySqlCommand(userSql, conn);
            userCmd.Parameters.AddWithValue("@name", request.name);
            userCmd.Parameters.AddWithValue("@phone", request.phoneNumber);
            userCmd.Parameters.AddWithValue("@id", userId);

            int rowsAffected = await userCmd.ExecuteNonQueryAsync();

            if (rowsAffected > 0)
                return new ApiResponse<string>(true, "Profile Updated Successfully", null, null, $"/api/profile/{userId}");

            return new ApiResponse<string>(false, "Failed to update profile.");
        }

       
        private async Task<string> SaveImageFromBase64(string base64String, int ownerId, string type)
        {
            var base64Data = base64String.Contains(",") ? base64String.Split(',')[1] : base64String;
            byte[] imageBytes = Convert.FromBase64String(base64Data);

            string subFolder = type == "User" ? "profiles" : "posts";
            string directoryPath = Path.Combine("wwwroot", "uploads", subFolder);

            if (!Directory.Exists(directoryPath)) Directory.CreateDirectory(directoryPath);

            string fileName = $"{type}_{ownerId}_{Guid.NewGuid()}.jpg";
            string filePath = Path.Combine(directoryPath, fileName);
            await File.WriteAllBytesAsync(filePath, imageBytes);

            return $"uploads/{subFolder}/{fileName}";
        }


        public async Task<ApiResponse<object>> Logout(string accessToken, string refreshToken, string endpoint)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();


            string deleteSql = "DELETE FROM user_refresh_tokens WHERE token = @rToken";
            using var delCmd = new MySqlCommand(deleteSql, conn);
            delCmd.Parameters.AddWithValue("@rToken", refreshToken);
            await delCmd.ExecuteNonQueryAsync();


            string blacklistSql = "INSERT INTO blacklisted_tokens (token, expiry_date) VALUES (@aToken, @expiry)";
            using var blackCmd = new MySqlCommand(blacklistSql, conn);
            blackCmd.Parameters.AddWithValue("@aToken", accessToken);

            //imeZoneInfo mmZone = TimeZoneInfo.FindSystemTimeZoneById("Myanmar Standard Time");
            //DateTime mmTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, mmZone);

            blackCmd.Parameters.AddWithValue("@expiry", DateTime.Now.AddMinutes(15));
            await blackCmd.ExecuteNonQueryAsync();

            return new ApiResponse<object>(true, "logged out Successfully", null, null,
                new ApiMeta { Endpoint = endpoint, Timestamp = DateTime.UtcNow });
        }

        public async Task<bool> IsTokenBlacklisted(string accessToken)
        {
            using var conn = new MySqlConnection(_connString);
            await conn.OpenAsync();

            string sql = "SELECT COUNT(*) FROM blacklisted_tokens WHERE token = @token AND expiry_date > @now";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@token", accessToken);
            cmd.Parameters.AddWithValue("@now", DateTime.UtcNow);

            return Convert.ToInt32(await cmd.ExecuteScalarAsync()) > 0;
        }

    }
}