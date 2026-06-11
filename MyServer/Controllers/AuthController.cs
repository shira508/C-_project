using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using BCrypt.Net; 

namespace MyServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        public class LoginRequest
        {
            public string Username { get; set; }
            public string Password { get; set; }
        }

        public class RegisterRequest
        {
            public string Name { get; set; }
            public string Email { get; set; }
            public string Password { get; set; }
        }

        public class PurchaseRequest
        {
            public int UserId { get; set; }
            public int PlanId { get; set; }
        }

        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Username) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { message = "נא להזין שם משתמש וסיסמה" });
            }

            try
            {
                var userFromDb = GetUserFromDatabase(request.Username);

                if (userFromDb == null || !BCrypt.Net.BCrypt.Verify(request.Password, userFromDb.PasswordHash))
                {
                    return Unauthorized(new { message = "שם משתמש או סיסמה שגויים" });
                }

                return Ok(new { 
                    message = "התחברת בהצלחה!", 
                    userId = userFromDb.UserId,
                    userName = userFromDb.UserName,
                    subscriptionName = userFromDb.SubscriptionName 
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "שגיאה פנימית בשרת", details = ex.Message });
            }
        }

        [HttpPost("register")]
        public IActionResult Register([FromBody] RegisterRequest request)
        {
            if (request == null || string.IsNullOrEmpty(request.Name) || string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest(new { message = "נא למלא את כל שדות החובה" });
            }

            string securePasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            string connectionString = @"Server=.\SQLEXPRESS;Database=restoration_db;Trusted_Connection=True;TrustServerCertificate=True;";            
            
            string query = "INSERT INTO Users (user_name, email, password_hash) OUTPUT INSERTED.user_id VALUES (@Username, @Email, @PasswordHash)";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Username", request.Name);
                    command.Parameters.AddWithValue("@Email", request.Email);
                    command.Parameters.AddWithValue("@PasswordHash", securePasswordHash);

                    try
                    {
                        connection.Open();
                        
                        int newUserId = (int)command.ExecuteScalar();

                        return Ok(new { 
                            message = "החשבון נוצר בהצלחה!", 
                            userId = newUserId, 
                            userName = request.Name 
                        });
                    }
                    catch (Exception ex)
                    {
                        return StatusCode(500, new { message = "שגיאה בשמירת הנתונים בדאטה-בייס", details = ex.Message });
                    }
                }
            }
        }

        [HttpPost("purchase")]
        public IActionResult PurchaseSubscription([FromBody] PurchaseRequest request)
        {
            if (request == null || request.UserId <= 0 || request.PlanId <= 0)
            {
                return BadRequest(new { message = "נתוני רכישה לא תקינים" });
            }

            string connectionString = @"Server=.\SQLEXPRESS;Database=restoration_db;Trusted_Connection=True;TrustServerCertificate=True;";
            string query = "UPDATE Users SET subscription_id = @PlanId WHERE user_id = @UserId";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@PlanId", request.PlanId);
                    command.Parameters.AddWithValue("@UserId", request.UserId);

                    try
                    {
                        connection.Open();
                        int rowsAffected = command.ExecuteNonQuery();

                        if (rowsAffected > 0)
                        {
                            return Ok(new { message = "המנוי עודכן בהצלחה בדאטה-בייס!" });
                        }
                        else
                        {
                            return NotFound(new { message = "המשתמש לא נמצא במערכת" });
                        }
                    }
                    catch (Exception ex)
                    {
                        return StatusCode(500, new { message = "שגיאה בעדכון המנוי בדאטה-בייס", details = ex.Message });
                    }
                }
            }
        }

        private UserModel GetUserFromDatabase(string username)
        {
            string connectionString = @"Server=.\SQLEXPRESS;Database=restoration_db;Trusted_Connection=True;TrustServerCertificate=True;";
            
            string query = @"SELECT u.user_id, u.user_name, u.password_hash, s.subscription_name 
                             FROM Users u 
                             LEFT JOIN Subscriptions s ON u.subscription_id = s.subscription_id 
                             WHERE u.user_name = @Username";

            using (SqlConnection connection = new SqlConnection(connectionString))
            {
                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    try
                    {
                        connection.Open();
                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new UserModel
                                {
                                    UserId = Convert.ToInt32(reader["user_id"]),
                                    UserName = reader["user_name"].ToString(),
                                    PasswordHash = reader["password_hash"].ToString(),
                                    SubscriptionName = reader["subscription_name"] != DBNull.Value ? reader["subscription_name"].ToString() : "אורח"
                                };
                            }
                        }
                    }
                    catch { throw; }
                }
            }
            return null;
        }
    }

    public class UserModel
    {
        public int UserId { get; set; }
        public string UserName { get; set; }
        public string PasswordHash { get; set; }
        public string SubscriptionName { get; set; }
    }
}