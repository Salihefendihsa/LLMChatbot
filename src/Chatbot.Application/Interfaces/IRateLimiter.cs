// ============================================================================
// IRateLimiter.cs
// Rate limiting arayüzü - kullanıcı başına istek sınırlaması
// ============================================================================

namespace Chatbot.Application.Interfaces;

/// <summary>
/// Rate limiting arayüzü
/// Kullanıcı başına istek sayısını sınırlar
/// </summary>
public interface IRateLimiter
{
    /// <summary>
    /// İstek yapılabilir mi kontrol eder
    /// </summary>
    /// <param name="clientId">İstemci kimliği (userId, IP, sessionId vb.)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>İzin verilirse true</returns>
    Task<bool> IsAllowedAsync(string clientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// İstek kaydeder (izin verilmişse çağrılmalı)
    /// </summary>
    /// <param name="clientId">İstemci kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    Task RecordRequestAsync(string clientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Kalan istek sayısını döner
    /// </summary>
    /// <param name="clientId">İstemci kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Kalan istek sayısı</returns>
    Task<int> GetRemainingRequestsAsync(string clientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Yeniden deneme için beklenecek süreyi döner (saniye)
    /// </summary>
    /// <param name="clientId">İstemci kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Beklenecek süre (saniye)</returns>
    Task<int> GetRetryAfterSecondsAsync(string clientId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// İstemci için limiti sıfırlar
    /// </summary>
    /// <param name="clientId">İstemci kimliği</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    Task ResetAsync(string clientId, CancellationToken cancellationToken = default);
}
