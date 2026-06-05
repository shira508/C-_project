using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace YourProjectName.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // נתיב פנייה: api/image
    public class ImageController : ControllerBase
    {
        private readonly IHttpClientFactory _httpClientFactory;

        // קונסטרקטור שמקבל את ה-HttpClient כדי לדבר עם שרת הפייתון
        public ImageController(IHttpClientFactory httpClientFactory)
        {
            _httpClientFactory = httpClientFactory;
        }

        [HttpPost("color-lips")] // api/image/color-lips
        public async Task<IActionResult> ColorLips(IFormFile file)
        {
            // בדיקה שהמשתמש באמת העלה קובץ
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "נא להעלות קובץ תמונה תקין." });
            }

            try
            {
                // 1. יצירת חיבור לשרת הפייתון (Flask) שרץ בפורט 5000
                var client = _httpClientFactory.CreateClient();
                string pythonServerUrl = "http://localhost:5000/api/color-lips";

                // 2. אריזת התמונה לתוך MultipartFormDataContent (כמו טופס HTML)
                using (var content = new MultipartFormDataContent())
                {
                    using (var memoryStream = new MemoryStream())
                    {
                        await file.CopyToAsync(memoryStream);
                        var fileBytes = memoryStream.ToArray();
                        
                        var byteArrayContent = new ByteArrayContent(fileBytes);
                        byteArrayContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(file.ContentType);
                        
                        // השם 'image' חייב להתאים בדיוק למה שפייתון מחפש בקוד: request.files['image']
                        content.Add(byteArrayContent, "image", file.FileName);

                        // 3. שליחת התמונה לפייתון וקבלת התוצאה
                        var response = await client.PostAsync(pythonServerUrl, content);

                        if (response.IsSuccessStatusCode)
                        {
                            // פייתון החזיר את התמונה הצבועה כבייטס (Bytes)
                            var resultBytes = await response.Content.ReadAsByteArrayAsync();

                            // 4. הפיכת התוצאה לשרשרת טקסט מסוג Base64 כדי שריאקט יוכל להציג אותה מיד
                            string base64Image = Convert.ToBase64String(resultBytes);
                            string imageSrc = $"data:image/png;base64,{base64Image}";

                            return Ok(new { restoredImage = imageSrc });
                        }
                        else
                        {
                            return StatusCode((int)response.StatusCode, new { message = "שרת העיבוד (פייתון) נכשל בזיהוי הפנים או בעיבוד התמונה." });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "שגיאה בתקשורת בין שרת #C לשרת פייתון", details = ex.Message });
            }
        }
    }
}