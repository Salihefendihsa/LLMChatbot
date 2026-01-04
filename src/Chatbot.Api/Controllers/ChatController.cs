// ============================================================================
// ChatController.cs
// Chat API controller'ı
// Tüm chat endpoint'lerini içerir
// ============================================================================

using Chatbot.Application.Interfaces;
using Chatbot.Domain.DTOs;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace Chatbot.Api.Controllers;

/// <summary>
/// Chat API Controller
/// Chatbot ile iletişim için kullanılan endpoint'leri sağlar
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;
    private readonly ILogger<ChatController> _logger;
    
    public ChatController(IChatService chatService, ILogger<ChatController> logger)
    {
        _chatService = chatService;
        _logger = logger;
    }
    
    /// <summary>
    /// Mesaj gönderir ve yanıt alır (non-streaming)
    /// </summary>
    /// <param name="request">Chat isteği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Chat yanıtı</returns>
    /// <response code="200">Başarılı yanıt</response>
    /// <response code="400">Geçersiz istek</response>
    /// <response code="404">Oturum bulunamadı</response>
    /// <response code="429">Rate limit aşıldı</response>
    /// <response code="500">Sunucu hatası</response>
    [HttpPost("send")]
    [ProducesResponseType(typeof(ChatResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<ChatResponseDto>> SendMessage(
        [FromBody] ChatRequestDto request,
        CancellationToken cancellationToken)
    {
        var requestId = HttpContext.Items["RequestId"]?.ToString() ?? "unknown";
        _logger.LogInformation("[{RequestId}] Mesaj alındı, SessionId: {SessionId}", 
            requestId, request.SessionId);
        
        var response = await _chatService.SendMessageAsync(request, cancellationToken);
        
        return Ok(response);
    }
    
    /// <summary>
    /// Streaming mesaj gönderir (Server-Sent Events)
    /// Token token yanıt döner
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="message">Kullanıcı mesajı</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>SSE stream</returns>
    [HttpGet("stream")]
    [Produces("text/event-stream")]
    public async Task StreamMessage(
        [FromQuery] Guid sessionId,
        [FromQuery] string message,
        CancellationToken cancellationToken)
    {
        var requestId = HttpContext.Items["RequestId"]?.ToString() ?? "unknown";
        _logger.LogInformation("[{RequestId}] Streaming başladı, SessionId: {SessionId}", 
            requestId, sessionId);
        
        // SSE header'ları
        Response.ContentType = "text/event-stream";
        Response.Headers.Append("Cache-Control", "no-cache");
        Response.Headers.Append("Connection", "keep-alive");
        Response.Headers.Append("X-Accel-Buffering", "no"); // Nginx için
        
        await Response.Body.FlushAsync(cancellationToken);
        
        try
        {
            await foreach (var chunk in _chatService.StreamMessageAsync(sessionId, message, cancellationToken))
            {
                if (cancellationToken.IsCancellationRequested)
                    break;
                
                // SSE formatı: data: {json}\n\n
                var sseData = $"data: {System.Text.Json.JsonSerializer.Serialize(chunk)}\n\n";
                await Response.Body.WriteAsync(Encoding.UTF8.GetBytes(sseData), cancellationToken);
                await Response.Body.FlushAsync(cancellationToken);
                
                if (chunk.IsComplete)
                    break;
            }
            
            // SSE sonlandırma
            await Response.Body.WriteAsync("data: [DONE]\n\n"u8.ToArray(), cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            _logger.LogInformation("[{RequestId}] Streaming iptal edildi", requestId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{RequestId}] Streaming hatası", requestId);
            
            var errorData = $"data: {System.Text.Json.JsonSerializer.Serialize(new { error = ex.Message })}\n\n";
            await Response.Body.WriteAsync(Encoding.UTF8.GetBytes(errorData), cancellationToken);
            await Response.Body.FlushAsync(cancellationToken);
        }
    }
    
    /// <summary>
    /// Oturum geçmişini sıfırlar
    /// </summary>
    /// <param name="request">Sıfırlama isteği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Sıfırlama sonucu</returns>
    [HttpPost("reset")]
    [ProducesResponseType(typeof(ResetSessionResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ResetSessionResponseDto>> ResetSession(
        [FromBody] ResetSessionRequestDto request,
        CancellationToken cancellationToken)
    {
        var requestId = HttpContext.Items["RequestId"]?.ToString() ?? "unknown";
        _logger.LogInformation("[{RequestId}] Oturum sıfırlama, SessionId: {SessionId}", 
            requestId, request.SessionId);
        
        var response = await _chatService.ResetSessionAsync(request.SessionId, cancellationToken);
        
        if (!response.Success)
        {
            return NotFound(new ErrorResponseDto
            {
                Code = "SESSION_NOT_FOUND",
                Message = response.Message,
                RequestId = requestId
            });
        }
        
        return Ok(response);
    }
    
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    /// <param name="userId">Kullanıcı kimliği (opsiyonel)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Yeni oturum kimliği</returns>
    [HttpPost("session")]
    [ProducesResponseType(typeof(object), StatusCodes.Status201Created)]
    public async Task<ActionResult> CreateSession(
        [FromQuery] string? userId,
        CancellationToken cancellationToken)
    {
        var sessionId = await _chatService.CreateSessionAsync(userId, cancellationToken);
        
        return CreatedAtAction(
            nameof(CreateSession),
            new { sessionId },
            new { SessionId = sessionId, Message = "Oturum başarıyla oluşturuldu" });
    }
}
