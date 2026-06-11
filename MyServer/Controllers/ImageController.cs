using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace MyServer.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ImageController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string connectionString = @"Server=.\SQLEXPRESS;Database=restoration_db;Trusted_Connection=True;TrustServerCertificate=True;";

        public ImageController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost("color-lips")]
        public async Task<IActionResult> ColorLips(IFormFile file, [FromForm] string userId)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "נא להעלות קובץ תמונה תקין." });

            try
            {
                var client = _httpClientFactory.CreateClient();
                string pythonServerUrl = "http://localhost:5000/api/color-lips";

                using (var content = new MultipartFormDataContent())
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await file.CopyToAsync(memoryStream);
                        var fileBytes = memoryStream.ToArray();

                        var byteArrayContent = new ByteArrayContent(fileBytes);
                        byteArrayContent.Headers.ContentType =
                            new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);

                        content.Add(byteArrayContent, "image", file.FileName);

                        var response = await client.PostAsync(pythonServerUrl, content);

                        if (response.IsSuccessStatusCode)
                        {
                            var resultBytes = await response.Content.ReadAsByteArrayAsync();
                            string base64Image = Convert.ToBase64String(resultBytes);
                            string imageSrc = $"data:image/png;base64,{base64Image}";
                            return Ok(new { restoredImage = imageSrc, imageId = 0 });
                        }
                        else
                        {
                            return StatusCode((int)response.StatusCode,
                                new { message = "שרת העיבוד (פייתון) נכשל." });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new {
                    message = "שגיאה בתקשורת בין שרת C# לשרת פייתון",
                    details = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }
    }
}