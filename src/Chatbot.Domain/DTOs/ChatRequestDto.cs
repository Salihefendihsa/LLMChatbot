// ============================================================================
// ChatRequestDto.cs
// API istekleri için kullanılan DTO'lar
// ============================================================================

using System.ComponentModel.DataAnnotations;

namespace Chatbot.Domain.DTOs;

/// <summary>
/// Chat isteği için kullanılan DTO
/// </summary>
public class ChatRequestDto
{
    /// <summary>
    /// Oturum kimliği - Yeni oturum için boş bırakılabilir
    /// </summary>
    public Guid? SessionId { get; set; }
    
    /// <summary>
    /// Kullanıcı mesajı
    /// </summary>
    [Required(ErrorMessage = "Mesaj alanı zorunludur")]
    [StringLength(10000, MinimumLength = 1, ErrorMessage = "Mesaj 1-10000 karakter arasında olmalıdır")]
    public string Message { get; set; } = string.Empty;
    
    /// <summary>
    /// Kullanıcı kimliği (rate limiting için)
    /// </summary>
    public string? UserId { get; set; }
}

/// <summary>
/// Streaming chat isteği için query parametreleri
/// </summary>
public class StreamChatRequestDto
{
    /// <summary>Oturum kimliği</summary>
    [Required]
    public Guid SessionId { get; set; }
    
    /// <summary>Kullanıcı mesajı</summary>
    [Required]
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Oturum sıfırlama isteği
/// </summary>
public class ResetSessionRequestDto
{
    /// <summary>Sıfırlanacak oturum kimliği</summary>
    [Required]
    public Guid SessionId { get; set; }
}
