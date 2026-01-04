// ============================================================================
// ChatSession.cs
// Sohbet oturumu entity'si - Bir konuşmayı ve geçmişini temsil eder
// ============================================================================

namespace Chatbot.Domain.Entities;

/// <summary>
/// Bir sohbet oturumunu temsil eder
/// Her oturum benzersiz bir ID'ye ve mesaj geçmişine sahiptir
/// </summary>
public class ChatSession
{
    /// <summary>Benzersiz oturum kimliği</summary>
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>Oturumun oluşturulma zamanı</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>Son aktivite zamanı</summary>
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>Kullanıcı kimliği (opsiyonel, anonim kullanıcılar için null)</summary>
    public string? UserId { get; set; }
    
    /// <summary>Oturum başlığı (ilk mesajdan türetilebilir)</summary>
    public string? Title { get; set; }
    
    /// <summary>Bu oturuma ait tüm mesajlar</summary>
    public List<ChatMessage> Messages { get; set; } = new();
    
    /// <summary>
    /// Oturuma yeni mesaj ekler ve son aktivite zamanını günceller
    /// </summary>
    public void AddMessage(ChatMessage message)
    {
        message.SessionId = Id;
        Messages.Add(message);
        LastActivityAt = DateTime.UtcNow;
    }
    
    /// <summary>
    /// Mesaj geçmişini temizler (sistem mesajı hariç)
    /// </summary>
    public void ClearHistory()
    {
        Messages.RemoveAll(m => m.Role != MessageRole.System);
        LastActivityAt = DateTime.UtcNow;
    }
}
