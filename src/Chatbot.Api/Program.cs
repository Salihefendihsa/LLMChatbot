// ============================================================================
// Program.cs
// ASP.NET Core Web API başlatıcı
// ============================================================================

using Chatbot.Api.Middleware;
using Chatbot.Application;
using Chatbot.Infrastructure;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ============================================================================
// SERVİS KAYITLARI
// ============================================================================

// Infrastructure katmanı (tüm servisler)
builder.Services.AddInfrastructure(builder.Configuration);

// Application katmanı
builder.Services.AddApplication();

// Controller'lar
builder.Services.AddControllers();

// Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LLM Chatbot API",
        Version = "v1",
        Description = """
            OpenAI uyumlu LLM Chatbot API'si.
            
            ## Özellikler
            - Çok turlu sohbet (conversation memory)
            - Streaming cevap (SSE)
            - Rate limiting
            - Tool/Function calling
            - Prompt injection koruması
            
            ## Kullanım
            1. `/api/chat/send` endpoint'ine POST isteği gönderin
            2. Streaming için `/api/chat/stream` GET endpoint'ini kullanın
            3. Oturum sıfırlamak için `/api/chat/reset` endpoint'ini kullanın
            """,
        Contact = new OpenApiContact
        {
            Name = "NTP Ödev 9",
            Email = "ornek@email.com"
        }
    });
    
    // XML yorum dosyası (opsiyonel)
    var xmlFilename = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFilename);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// CORS (Console client için)
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Logging
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// ============================================================================
// MIDDLEWARE PIPELINE
// ============================================================================

// Hata yönetimi
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Swagger (sadece Development'ta değil, her zaman açık)
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "LLM Chatbot API v1");
    options.RoutePrefix = "swagger";
});

// CORS
app.UseCors();

// Request logging
app.Use(async (context, next) =>
{
    var requestId = Guid.NewGuid().ToString("N")[..8];
    context.Items["RequestId"] = requestId;
    
    var logger = context.RequestServices.GetRequiredService<ILogger<Program>>();
    var startTime = DateTime.UtcNow;
    
    logger.LogInformation("[{RequestId}] {Method} {Path} başladı", 
        requestId, context.Request.Method, context.Request.Path);
    
    await next();
    
    var elapsed = (DateTime.UtcNow - startTime).TotalMilliseconds;
    logger.LogInformation("[{RequestId}] {Method} {Path} tamamlandı - {StatusCode} ({ElapsedMs}ms)", 
        requestId, context.Request.Method, context.Request.Path, context.Response.StatusCode, elapsed);
});

// Routing & Controllers
app.MapControllers();

// Root endpoint
app.MapGet("/", () => Results.Ok(new
{
    Application = "LLM Chatbot API",
    Version = "1.0.0",
    Documentation = "/swagger",
    Endpoints = new
    {
        Chat = "/api/chat/send",
        Stream = "/api/chat/stream",
        Reset = "/api/chat/reset"
    }
}));

// Health check
app.MapGet("/health", () => Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow }));

app.Run();
