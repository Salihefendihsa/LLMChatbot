// ============================================================================
// InMemoryConversationStore.cs
// Bellek tabanlı konuşma deposu
// Basit, hızlı ve test edilebilir implementasyon
// ============================================================================

using System.Collections.Concurrent;
using Chatbot.Application.Interfaces;
using Chatbot.Domain.Configuration;
using Chatbot.Domain.Entities;
using Microsoft.Extensions.Options;

namespace Chatbot.Infrastructure.Stores;

/// <summary>
/// Bellek tabanlı konuşma deposu
/// Thread-safe ConcurrentDictionary kullanır
/// Uygulama yeniden başladığında veriler silinir
/// </summary>
public class InMemoryConversationStore : IConversationStore
{
    private readonly ConcurrentDictionary<Guid, ChatSession> _sessions = new();
    private readonly ConversationStoreSettings _settings;
    
    public InMemoryConversationStore(IOptions<ConversationStoreSettings> settings)
    {
        _settings = settings.Value;
    }
    
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    public Task<ChatSession> CreateSessionAsync(string? userId = null, CancellationToken cancellationToken = default)
    {
        var session = new ChatSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow
        };
        
        _sessions.TryAdd(session.Id, session);
        
        // Eski oturumları temizle (arka planda)
        _ = CleanupExpiredSessionsAsync();
        
        return Task.FromResult(session);
    }
    
    /// <summary>
    /// Oturum bilgisini getirir
    /// </summary>
    public Task<ChatSession?> GetSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        _sessions.TryGetValue(sessionId, out var session);
        return Task.FromResult(session);
    }
    
    /// <summary>
    /// Oturuma mesaj ekler
    /// </summary>
    public Task AddMessageAsync(Guid sessionId, ChatMessage message, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            message.SessionId = sessionId;
            session.AddMessage(message);
            
            // Maksimum mesaj sayısı kontrolü
            if (session.Messages.Count > _settings.MaxMessagesPerSession)
            {
                // En eski mesajları sil (sistem mesajı hariç)
                var systemMessages = session.Messages.Where(m => m.Role == MessageRole.System).ToList();
                var otherMessages = session.Messages
                    .Where(m => m.Role != MessageRole.System)
                    .TakeLast(_settings.MaxMessagesPerSession - systemMessages.Count)
                    .ToList();
                
                session.Messages = systemMessages.Concat(otherMessages).ToList();
            }
        }
        
        return Task.CompletedTask;
    }
    
    /// <summary>
    /// Oturum mesaj geçmişini getirir
    /// </summary>
    public Task<List<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            return Task.FromResult(session.Messages.ToList());
        }
        
        return Task.FromResult(new List<ChatMessage>());
    }
    
    /// <summary>
    /// Oturum geçmişini temizler
    /// </summary>
    public Task ClearSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (_sessions.TryGetValue(sessionId, out var session))
        {
            session.ClearHistory();
        }
        
        return Task.CompletedTask;
    }
    
    /// <summary>
    /// Oturumu siler
    /// </summary>
    public Task DeleteSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        _sessions.TryRemove(sessionId, out _);
        return Task.CompletedTask;
    }
    
    /// <summary>
    /// Oturum var mı kontrol eder
    /// </summary>
    public Task<bool> SessionExistsAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return Task.FromResult(_sessions.ContainsKey(sessionId));
    }
    
    /// <summary>
    /// Süresi dolmuş oturumları temizler
    /// </summary>
    private Task CleanupExpiredSessionsAsync()
    {
        var expirationTime = DateTime.UtcNow.AddMinutes(-_settings.SessionTimeoutMinutes);
        
        var expiredSessions = _sessions
            .Where(kvp => kvp.Value.LastActivityAt < expirationTime)
            .Select(kvp => kvp.Key)
            .ToList();
        
        foreach (var sessionId in expiredSessions)
        {
            _sessions.TryRemove(sessionId, out _);
        }
        
        return Task.CompletedTask;
    }
}
