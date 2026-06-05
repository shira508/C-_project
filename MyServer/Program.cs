var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHttpClient(); // 🌟 מאפשר ל-#C לבצע בקשות HTTP לשרתים אחרים
// 1. הוספת שירות CORS בתוך ה-Builder
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowReact", policy =>
    {
        policy.WithOrigins("http://localhost:3000") // הכתובת של הריאקט שלך
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

builder.Services.AddControllers();
var app = builder.Build();

// 2. הפעלת ה-CORS (חובה לשים את זה לפני App.MapControllers)
app.UseCors("AllowReact");

app.UseAuthorization();
app.MapControllers();
app.Run();