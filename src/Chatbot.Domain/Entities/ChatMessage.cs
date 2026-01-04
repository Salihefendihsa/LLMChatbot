// ============================================================================
// ChatMessage.cs
// Sohbet mesajı entity'si - Her bir mesajı temsil eder
// ============================================================================

namespace Chatbot.Domain.Entities;

/// <summary>
/// Sohbet mesajının rolünü belirler (sistem, kullanıcı, asistan, tool)
/// </summary>
public enum MessageRole
{
    /// <summary>Sistem mesajı - AI'ın davranışını belirler</summary>
    System,
    
    /// <summary>Kullanıcı mesajı</summary>
    User,
    
    /// <summary>AI asistan cevabı</summary>
    Assistant,
    
    /// <summary>Tool/Function çağrısı sonucu</summary>
    Tool
}

/// <summary>
/// Tek bir sohbet mesajını temsil eden entity
/// </summary>
public class ChatMessage
{
    /// <summary>Benzersiz mesaj kimliği</summary>
    public Guid Id { get; set; } = Guid.NewGuid();
    
    /// <summary>Mesajın ait olduğu oturum kimliği</summary>
    public Guid SessionId { get; set; }
    
    /// <summary>Mesajın rolü (system/user/assistant/tool)</summary>
    public MessageRole Role { get; set; }
    
    /// <summary>Mesaj içeriği</summary>
    public string Content { get; set; } = string.Empty;
    
    /// <summary>Tool çağrısı için tool adı (sadece tool mesajları için)</summary>
    public string? ToolName { get; set; }
    
    /// <summary>Tool çağrısı kimliği (OpenAI tool_call_id)</summary>
    public string? ToolCallId { get; set; }
    
    /// <summary>Mesajın oluşturulma zamanı</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Kullanıcı mesajı oluşturur
    /// </summary>
    public static ChatMessage FromUser(Guid sessionId, string content)
    {
        return new ChatMessage
        {
            SessionId = sessionId,
            Role = MessageRole.User,
            Content = content
        };
    }
    
    /// <summary>
    /// Asistan mesajı oluşturur
    /// </summary>
    public static ChatMessage FromAssistant(Guid sessionId, string content)
    {
        return new ChatMessage
        {
            SessionId = sessionId,
            Role = MessageRole.Assistant,
            Content = content
        };
    }
    
    /// <summary>
    /// Sistem mesajı oluşturur
    /// </summary>
    public static ChatMessage FromSystem(Guid sessionId, string content)
    {
        return new ChatMessage
        {
            SessionId = sessionId,
            Role = MessageRole.System,
            Content = content
        };
    }
    
    /// <summary>
    /// Tool mesajı oluşturur
    /// </summary>
    public static ChatMessage FromTool(Guid sessionId, string toolName, string toolCallId, string content)
    {
        return new ChatMessage
        {
            SessionId = sessionId,
            Role = MessageRole.Tool,
            Content = content,
            ToolName = toolName,
            ToolCallId = toolCallId
        };
    }
}
