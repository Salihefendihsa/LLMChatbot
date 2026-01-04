// ============================================================================
// IConversationStore.cs
// Konuşma deposu arayüzü - çok turlu sohbet için mesaj geçmişi yönetimi
// ============================================================================

using Chatbot.Domain.Entities;

namespace Chatbot.Application.Interfaces;

/// <summary>
/// Konuşma geçmişini yöneten depo arayüzü
/// InMemory veya SQLite implementasyonu kullanılabilir
/// </summary>
public interface IConversationStore
{
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    /// <param name="userId">Kullanıcı kimliği (opsiyonel)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Oluşturulan oturum</returns>
    Task<ChatSession> CreateSessionAsync(string? userId = null, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturum bilgisini getirir
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Oturum veya null</returns>
    Task<ChatSession?> GetSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturuma mesaj ekler
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="message">Eklenecek mesaj</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    Task AddMessageAsync(Guid sessionId, ChatMessage message, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturum mesaj geçmişini getirir
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Mesaj listesi</returns>
    Task<List<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturum geçmişini temizler
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    Task ClearSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturumu siler
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    Task DeleteSessionAsync(Guid sessionId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Oturum var mı kontrol eder
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Varsa true</returns>
    Task<bool> SessionExistsAsync(Guid sessionId, CancellationToken cancellationToken = default);
}
