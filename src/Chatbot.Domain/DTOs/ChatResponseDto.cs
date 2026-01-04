// ============================================================================
// ChatResponseDto.cs
// API yanıtları için kullanılan DTO'lar
// ============================================================================

namespace Chatbot.Domain.DTOs;

/// <summary>
/// Chat yanıtı için kullanılan DTO
/// </summary>
public class ChatResponseDto
{
    /// <summary>Oturum kimliği</summary>
    public Guid SessionId { get; set; }
    
    /// <summary>Asistan cevabı</summary>
    public string Response { get; set; } = string.Empty;
    
    /// <summary>Token kullanımı (opsiyonel)</summary>
    public TokenUsageDto? Usage { get; set; }
    
    /// <summary>İşlem süresi (milisaniye)</summary>
    public long ElapsedMs { get; set; }
    
    /// <summary>Tool çağrısı yapıldı mı?</summary>
    public bool ToolCalled { get; set; }
    
    /// <summary>Çağrılan tool adı (varsa)</summary>
    public string? ToolName { get; set; }
}

/// <summary>
/// Token kullanım bilgisi
/// </summary>
public class TokenUsageDto
{
    /// <summary>Prompt token sayısı</summary>
    public int PromptTokens { get; set; }
    
    /// <summary>Completion token sayısı</summary>
    public int CompletionTokens { get; set; }
    
    /// <summary>Toplam token sayısı</summary>
    public int TotalTokens { get; set; }
}

/// <summary>
/// Streaming chunk için DTO
/// </summary>
public class StreamChunkDto
{
    /// <summary>Chunk içeriği (token parçası)</summary>
    public string Content { get; set; } = string.Empty;
    
    /// <summary>Stream tamamlandı mı?</summary>
    public bool IsComplete { get; set; }
    
    /// <summary>Hata mesajı (varsa)</summary>
    public string? Error { get; set; }
}

/// <summary>
/// Oturum sıfırlama yanıtı
/// </summary>
public class ResetSessionResponseDto
{
    /// <summary>İşlem başarılı mı?</summary>
    public bool Success { get; set; }
    
    /// <summary>Mesaj</summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Hata yanıtı DTO'su
/// </summary>
public class ErrorResponseDto
{
    /// <summary>Hata kodu</summary>
    public string Code { get; set; } = string.Empty;
    
    /// <summary>Hata mesajı</summary>
    public string Message { get; set; } = string.Empty;
    
    /// <summary>Detaylı bilgi</summary>
    public string? Details { get; set; }
    
    /// <summary>İstek kimliği (takip için)</summary>
    public string? RequestId { get; set; }
}
