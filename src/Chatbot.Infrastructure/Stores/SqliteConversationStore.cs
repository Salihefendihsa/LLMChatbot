// ============================================================================
// SqliteConversationStore.cs
// SQLite tabanlı kalıcı konuşma deposu
// EF Core kullanarak veritabanı işlemleri
// ============================================================================

using Chatbot.Application.Interfaces;
using Chatbot.Domain.Configuration;
using Chatbot.Domain.Entities;
using Chatbot.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Chatbot.Infrastructure.Stores;

/// <summary>
/// SQLite tabanlı kalıcı konuşma deposu
/// Uygulama yeniden başlasa bile veriler korunur
/// </summary>
public class SqliteConversationStore : IConversationStore
{
    private readonly ChatbotDbContext _context;
    private readonly ConversationStoreSettings _settings;
    
    public SqliteConversationStore(
        ChatbotDbContext context,
        IOptions<ConversationStoreSettings> settings)
    {
        _context = context;
        _settings = settings.Value;
        
        // Veritabanını oluştur (migration olmadan basit yaklaşım)
        _context.Database.EnsureCreated();
    }
    
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    public async Task<ChatSession> CreateSessionAsync(string? userId = null, CancellationToken cancellationToken = default)
    {
        var session = new ChatSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            CreatedAt = DateTime.UtcNow,
            LastActivityAt = DateTime.UtcNow
        };
        
        _context.Sessions.Add(session);
        await _context.SaveChangesAsync(cancellationToken);
        
        // Eski oturumları temizle
        await CleanupExpiredSessionsAsync(cancellationToken);
        
        return session;
    }
    
    /// <summary>
    /// Oturum bilgisini getirir
    /// </summary>
    public async Task<ChatSession?> GetSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await _context.Sessions
            .Include(s => s.Messages.OrderBy(m => m.CreatedAt))
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
    }
    
    /// <summary>
    /// Oturuma mesaj ekler
    /// </summary>
    public async Task AddMessageAsync(Guid sessionId, ChatMessage message, CancellationToken cancellationToken = default)
    {
        var session = await _context.Sessions.FindAsync(new object[] { sessionId }, cancellationToken);
        
        if (session != null)
        {
            message.SessionId = sessionId;
            _context.Messages.Add(message);
            
            session.LastActivityAt = DateTime.UtcNow;
            
            await _context.SaveChangesAsync(cancellationToken);
            
            // Maksimum mesaj sayısı kontrolü
            var messageCount = await _context.Messages
                .CountAsync(m => m.SessionId == sessionId, cancellationToken);
            
            if (messageCount > _settings.MaxMessagesPerSession)
            {
                // En eski mesajları sil (sistem mesajı hariç)
                var messagesToDelete = await _context.Messages
                    .Where(m => m.SessionId == sessionId && m.Role != MessageRole.System)
                    .OrderBy(m => m.CreatedAt)
                    .Take(messageCount - _settings.MaxMessagesPerSession)
                    .ToListAsync(cancellationToken);
                
                _context.Messages.RemoveRange(messagesToDelete);
                await _context.SaveChangesAsync(cancellationToken);
            }
        }
    }
    
    /// <summary>
    /// Oturum mesaj geçmişini getirir
    /// </summary>
    public async Task<List<ChatMessage>> GetMessagesAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await _context.Messages
            .Where(m => m.SessionId == sessionId)
            .OrderBy(m => m.CreatedAt)
            .ToListAsync(cancellationToken);
    }
    
    /// <summary>
    /// Oturum geçmişini temizler
    /// </summary>
    public async Task ClearSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var messagesToDelete = await _context.Messages
            .Where(m => m.SessionId == sessionId && m.Role != MessageRole.System)
            .ToListAsync(cancellationToken);
        
        _context.Messages.RemoveRange(messagesToDelete);
        await _context.SaveChangesAsync(cancellationToken);
    }
    
    /// <summary>
    /// Oturumu siler
    /// </summary>
    public async Task DeleteSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        var session = await _context.Sessions
            .Include(s => s.Messages)
            .FirstOrDefaultAsync(s => s.Id == sessionId, cancellationToken);
        
        if (session != null)
        {
            _context.Sessions.Remove(session);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
    
    /// <summary>
    /// Oturum var mı kontrol eder
    /// </summary>
    public async Task<bool> SessionExistsAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        return await _context.Sessions.AnyAsync(s => s.Id == sessionId, cancellationToken);
    }
    
    /// <summary>
    /// Süresi dolmuş oturumları temizler
    /// </summary>
    private async Task CleanupExpiredSessionsAsync(CancellationToken cancellationToken)
    {
        var expirationTime = DateTime.UtcNow.AddMinutes(-_settings.SessionTimeoutMinutes);
        
        var expiredSessions = await _context.Sessions
            .Where(s => s.LastActivityAt < expirationTime)
            .Include(s => s.Messages)
            .ToListAsync(cancellationToken);
        
        if (expiredSessions.Any())
        {
            _context.Sessions.RemoveRange(expiredSessions);
            await _context.SaveChangesAsync(cancellationToken);
        }
    }
}
