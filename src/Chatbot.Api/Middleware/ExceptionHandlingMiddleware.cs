// ============================================================================
// ExceptionHandlingMiddleware.cs
// Global hata yönetimi middleware'i
// ============================================================================

using Chatbot.Domain.DTOs;
using Chatbot.Domain.Exceptions;
using System.Text.Json;

namespace Chatbot.Api.Middleware;

/// <summary>
/// Global exception handling middleware
/// Tüm hataları yakalar ve tutarlı JSON yanıt döner
/// </summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    
    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }
    
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }
    
    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var requestId = context.Items["RequestId"]?.ToString() ?? Guid.NewGuid().ToString("N")[..8];
        
        // Log
        _logger.LogError(exception, "[{RequestId}] Hata oluştu: {Message}", requestId, exception.Message);
        
        // Response hazırla
        var (statusCode, errorResponse) = exception switch
        {
            RateLimitExceededException rateLimitEx => (
                429,
                new ErrorResponseDto
                {
                    Code = rateLimitEx.ErrorCode,
                    Message = rateLimitEx.Message,
                    Details = $"Lütfen {rateLimitEx.RetryAfterSeconds} saniye sonra tekrar deneyin",
                    RequestId = requestId
                }),
            
            SessionNotFoundException sessionEx => (
                404,
                new ErrorResponseDto
                {
                    Code = sessionEx.ErrorCode,
                    Message = sessionEx.Message,
                    RequestId = requestId
                }),
            
            PromptInjectionException injectionEx => (
                400,
                new ErrorResponseDto
                {
                    Code = injectionEx.ErrorCode,
                    Message = injectionEx.Message,
                    Details = "Mesajınız güvenlik kontrolünden geçemedi",
                    RequestId = requestId
                }),
            
            OpenAIApiException apiEx => (
                apiEx.StatusCode,
                new ErrorResponseDto
                {
                    Code = apiEx.ErrorCode,
                    Message = apiEx.Message,
                    Details = apiEx.OpenAIErrorType,
                    RequestId = requestId
                }),
            
            ToolExecutionException toolEx => (
                500,
                new ErrorResponseDto
                {
                    Code = toolEx.ErrorCode,
                    Message = toolEx.Message,
                    Details = $"Tool: {toolEx.ToolName}",
                    RequestId = requestId
                }),
            
            ChatbotException chatbotEx => (
                chatbotEx.StatusCode,
                new ErrorResponseDto
                {
                    Code = chatbotEx.ErrorCode,
                    Message = chatbotEx.Message,
                    RequestId = requestId
                }),
            
            OperationCanceledException => (
                499, // Client Closed Request
                new ErrorResponseDto
                {
                    Code = "REQUEST_CANCELLED",
                    Message = "İstek iptal edildi",
                    RequestId = requestId
                }),
            
            _ => (
                500,
                new ErrorResponseDto
                {
                    Code = "INTERNAL_SERVER_ERROR",
                    Message = "Beklenmeyen bir hata oluştu",
                    Details = context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment() 
                        ? exception.Message 
                        : null,
                    RequestId = requestId
                })
        };
        
        // Response headers
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";
        
        // Rate limit için Retry-After header
        if (exception is RateLimitExceededException rle)
        {
            context.Response.Headers.Append("Retry-After", rle.RetryAfterSeconds.ToString());
        }
        
        // JSON response
        var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        await context.Response.WriteAsync(JsonSerializer.Serialize(errorResponse, jsonOptions));
    }
}
