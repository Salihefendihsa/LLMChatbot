// ============================================================================
// SlidingWindowRateLimiter.cs
// Kayan pencere tabanlı rate limiter
// Kullanıcı başına dakikada istek sınırlaması
// ============================================================================

using System.Collections.Concurrent;
using Chatbot.Application.Interfaces;
using Chatbot.Domain.Configuration;
using Microsoft.Extensions.Options;

namespace Chatbot.Infrastructure.RateLimiting;

/// <summary>
/// Kayan pencere rate limiter
/// Belirli bir zaman penceresi içinde izin verilen istek sayısını sınırlar
/// </summary>
public class SlidingWindowRateLimiter : IRateLimiter
{
    private readonly RateLimitSettings _settings;
    
    // Her istemci için istek zamanlarını tutar
    private readonly ConcurrentDictionary<string, Queue<DateTime>> _requestTimestamps = new();
    
    // Thread-safe kilitleme için
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    
    public SlidingWindowRateLimiter(IOptions<RateLimitSettings> settings)
    {
        _settings = settings.Value;
    }
    
    /// <summary>
    /// İstek yapılabilir mi kontrol eder
    /// </summary>
    public async Task<bool> IsAllowedAsync(string clientId, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
            return true;
        
        var semaphore = _locks.GetOrAdd(clientId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        
        try
        {
            var timestamps = _requestTimestamps.GetOrAdd(clientId, _ => new Queue<DateTime>());
            var now = DateTime.UtcNow;
            var windowStart = now.AddSeconds(-_settings.WindowSeconds);
            
            // Pencere dışındaki eski istekleri temizle
            while (timestamps.Count > 0 && timestamps.Peek() < windowStart)
            {
                timestamps.Dequeue();
            }
            
            // Limit kontrolü
            return timestamps.Count < _settings.RequestsPerMinute;
        }
        finally
        {
            semaphore.Release();
        }
    }
    
    /// <summary>
    /// İstek kaydeder
    /// </summary>
    public async Task RecordRequestAsync(string clientId, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
            return;
        
        var semaphore = _locks.GetOrAdd(clientId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        
        try
        {
            var timestamps = _requestTimestamps.GetOrAdd(clientId, _ => new Queue<DateTime>());
            timestamps.Enqueue(DateTime.UtcNow);
        }
        finally
        {
            semaphore.Release();
        }
    }
    
    /// <summary>
    /// Kalan istek sayısını döner
    /// </summary>
    public async Task<int> GetRemainingRequestsAsync(string clientId, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
            return _settings.RequestsPerMinute;
        
        var semaphore = _locks.GetOrAdd(clientId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        
        try
        {
            var timestamps = _requestTimestamps.GetOrAdd(clientId, _ => new Queue<DateTime>());
            var now = DateTime.UtcNow;
            var windowStart = now.AddSeconds(-_settings.WindowSeconds);
            
            // Pencere dışındaki eski istekleri temizle
            while (timestamps.Count > 0 && timestamps.Peek() < windowStart)
            {
                timestamps.Dequeue();
            }
            
            return Math.Max(0, _settings.RequestsPerMinute - timestamps.Count);
        }
        finally
        {
            semaphore.Release();
        }
    }
    
    /// <summary>
    /// Yeniden deneme için beklenecek süreyi döner
    /// </summary>
    public async Task<int> GetRetryAfterSecondsAsync(string clientId, CancellationToken cancellationToken = default)
    {
        if (!_settings.Enabled)
            return 0;
        
        var semaphore = _locks.GetOrAdd(clientId, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        
        try
        {
            var timestamps = _requestTimestamps.GetOrAdd(clientId, _ => new Queue<DateTime>());
            
            if (timestamps.Count == 0)
                return 0;
            
            var now = DateTime.UtcNow;
            var windowStart = now.AddSeconds(-_settings.WindowSeconds);
            
            // Pencere dışındaki eski istekleri temizle
            while (timestamps.Count > 0 && timestamps.Peek() < windowStart)
            {
                timestamps.Dequeue();
            }
            
            if (timestamps.Count >= _settings.RequestsPerMinute)
            {
                // En eski isteğin pencereden çıkması için gereken süre
                var oldestRequest = timestamps.Peek();
                var timeUntilExpiry = oldestRequest.AddSeconds(_settings.WindowSeconds) - now;
                return (int)Math.Ceiling(Math.Max(1, timeUntilExpiry.TotalSeconds));
            }
            
            return 0;
        }
        finally
        {
            semaphore.Release();
        }
    }
    
    /// <summary>
    /// İstemci için limiti sıfırlar
    /// </summary>
    public Task ResetAsync(string clientId, CancellationToken cancellationToken = default)
    {
        _requestTimestamps.TryRemove(clientId, out _);
        return Task.CompletedTask;
    }
}
