// ============================================================================
// IPromptBuilder.cs
// Prompt oluşturucu arayüzü - sistem mesajı ve güvenlik kontrolü
// ============================================================================

using Chatbot.Domain.DTOs;
using Chatbot.Domain.Entities;

namespace Chatbot.Application.Interfaces;

/// <summary>
/// Prompt validation sonucu
/// </summary>
public class PromptValidationResult
{
    /// <summary>Geçerli mi?</summary>
    public bool IsValid { get; set; }
    
    /// <summary>Reddedilme nedeni (geçersizse)</summary>
    public string? RejectionReason { get; set; }
    
    /// <summary>Sanitize edilmiş mesaj</summary>
    public string SanitizedMessage { get; set; } = string.Empty;
    
    /// <summary>
    /// Geçerli sonuç oluşturur
    /// </summary>
    public static PromptValidationResult Valid(string sanitizedMessage) => new()
    {
        IsValid = true,
        SanitizedMessage = sanitizedMessage
    };
    
    /// <summary>
    /// Geçersiz sonuç oluşturur
    /// </summary>
    public static PromptValidationResult Invalid(string reason) => new()
    {
        IsValid = false,
        RejectionReason = reason
    };
}

/// <summary>
/// Prompt oluşturucu arayüzü
/// Sistem mesajı ekler ve prompt injection koruması sağlar
/// </summary>
public interface IPromptBuilder
{
    /// <summary>
    /// Sistem mesajını döner
    /// </summary>
    /// <returns>Sistem mesajı içeriği</returns>
    string GetSystemPrompt();
    
    /// <summary>
    /// Kullanıcı mesajını doğrular ve sanitize eder
    /// Prompt injection koruması uygular
    /// </summary>
    /// <param name="userMessage">Kullanıcı mesajı</param>
    /// <returns>Doğrulama sonucu</returns>
    PromptValidationResult ValidateAndSanitize(string userMessage);
    
    /// <summary>
    /// Konuşma geçmişinden OpenAI mesaj listesi oluşturur
    /// </summary>
    /// <param name="sessionId">Oturum kimliği</param>
    /// <param name="history">Mesaj geçmişi</param>
    /// <param name="newMessage">Yeni kullanıcı mesajı</param>
    /// <returns>OpenAI formatında mesaj listesi</returns>
    List<OpenAIMessage> BuildMessages(Guid sessionId, List<ChatMessage> history, string newMessage);
}
