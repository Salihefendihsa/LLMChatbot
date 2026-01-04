// ============================================================================
// ChatbotException.cs
// Özel exception sınıfları
// ============================================================================

namespace Chatbot.Domain.Exceptions;

/// <summary>
/// Chatbot uygulamasının temel exception sınıfı
/// </summary>
public class ChatbotException : Exception
{
    /// <summary>Hata kodu</summary>
    public string ErrorCode { get; }
    
    /// <summary>HTTP status code</summary>
    public int StatusCode { get; }
    
    public ChatbotException(string message, string errorCode = "CHATBOT_ERROR", int statusCode = 500) 
        : base(message)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
    
    public ChatbotException(string message, Exception innerException, string errorCode = "CHATBOT_ERROR", int statusCode = 500) 
        : base(message, innerException)
    {
        ErrorCode = errorCode;
        StatusCode = statusCode;
    }
}

/// <summary>
/// Rate limit aşıldığında fırlatılır
/// </summary>
public class RateLimitExceededException : ChatbotException
{
    /// <summary>Yeniden deneme süresi (saniye)</summary>
    public int RetryAfterSeconds { get; }
    
    public RateLimitExceededException(int retryAfterSeconds = 60) 
        : base($"İstek limiti aşıldı. Lütfen {retryAfterSeconds} saniye sonra tekrar deneyin.", 
               "RATE_LIMIT_EXCEEDED", 429)
    {
        RetryAfterSeconds = retryAfterSeconds;
    }
}

/// <summary>
/// Oturum bulunamadığında fırlatılır
/// </summary>
public class SessionNotFoundException : ChatbotException
{
    public SessionNotFoundException(Guid sessionId) 
        : base($"Oturum bulunamadı: {sessionId}", "SESSION_NOT_FOUND", 404)
    {
    }
}

/// <summary>
/// OpenAI API hatası
/// </summary>
public class OpenAIApiException : ChatbotException
{
    /// <summary>OpenAI hata tipi</summary>
    public string? OpenAIErrorType { get; }
    
    public OpenAIApiException(string message, string? errorType = null, int statusCode = 502) 
        : base(message, "OPENAI_API_ERROR", statusCode)
    {
        OpenAIErrorType = errorType;
    }
}

/// <summary>
/// Prompt injection tespit edildiğinde fırlatılır
/// </summary>
public class PromptInjectionException : ChatbotException
{
    public PromptInjectionException() 
        : base("Güvenlik nedeniyle bu istek reddedildi.", "PROMPT_INJECTION_DETECTED", 400)
    {
    }
}

/// <summary>
/// Tool çalıştırma hatası
/// </summary>
public class ToolExecutionException : ChatbotException
{
    /// <summary>Tool adı</summary>
    public string ToolName { get; }
    
    public ToolExecutionException(string toolName, string message) 
        : base($"Tool '{toolName}' çalıştırılırken hata: {message}", "TOOL_EXECUTION_ERROR", 500)
    {
        ToolName = toolName;
    }
}
