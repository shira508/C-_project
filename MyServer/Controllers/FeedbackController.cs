using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using MyServer.Models;

namespace MyServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class FeedbackController : ControllerBase
    {
        private readonly string connectionString = @"Server=.\SQLEXPRESS;Database=restoration_db;Trusted_Connection=True;TrustServerCertificate=True;";

        [HttpPost("submit-feedback")]
        public IActionResult SubmitFeedback([FromBody] Feedback data)
        {
            if (data == null)
            {
                return BadRequest(new { message = "לא התקבלו נתוני משוב תקינים." });
            }

            string insertFeedbackQuery = "INSERT INTO Feedback (image_id, rating, opinion, created_at) VALUES (@ImageId, @Rating, @Opinion, @CreatedAt)";
            
            string updateImageQuery = "UPDATE Images SET is_public = 1 WHERE image_id = @ImageId";

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();

                    using (SqlCommand insertCmd = new SqlCommand(insertFeedbackQuery, connection))
                    {
                        insertCmd.Parameters.AddWithValue("@ImageId", data.ImageId);
                        insertCmd.Parameters.AddWithValue("@Rating", data.Rating);
                        insertCmd.Parameters.AddWithValue("@Opinion", data.Opinion ?? (object)DBNull.Value);
                        insertCmd.Parameters.AddWithValue("@CreatedAt", DateTime.Now);

                        insertCmd.ExecuteNonQuery();
                    }

                    using (SqlCommand updateCmd = new SqlCommand(updateImageQuery, connection))
                    {
                        updateCmd.Parameters.AddWithValue("@ImageId", data.ImageId);
                        
                        updateCmd.ExecuteNonQuery();
                    }
                }

                return Ok(new { message = "המשוב נשמר והתמונה עודכנה כציבורית בהצלחה!" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "שגיאה פנימית בשמירת הנתונים", details = ex.Message });
            }
        }
    }
}