// ============================================================================
// IChatService.cs
// Ana chat servisi arayüzü
// ============================================================================

using Chatbot.Domain.DTOs;

namespace Chatbot.Application.Interfaces;

/// <summary>
/// Ana chat servisi arayüzü
/// Tüm chat işlemlerini koordine eder
/// </summary>
public interface IChatService
{
    /// <summary>
    /// Mesaj gönderir ve yanıt alır (non-streaming)
    /// </summary>
    /// <param name="request">Chat isteği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Chat yanıtı</returns>
    Task<ChatResponseDto> SendMessageAsync(ChatRequestDto request, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Streaming mesaj gönderir
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="message">Kullanıcı mesajı</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Token chunk'ları async stream olarak</returns>
    IAsyncEnumerable<StreamChunkDto> StreamMessageAsync(
        Guid sessionId, 
        string message, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturum geçmişini sıfırlar
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Sıfırlama sonucu</returns>
    Task<ResetSessionResponseDto> ResetSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    /// <param name="userId">Kullanıcı kimliği (opsiyonel)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Yeni oturum kimliği</returns>
    Task<Guid> CreateSessionAsync(string? userId = null, CancellationToken cancellationToken = default);
}
