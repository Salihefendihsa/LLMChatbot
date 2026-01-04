// ============================================================================
// SlidingWindowRateLimiterTests.cs
// Rate limiter testleri
// ============================================================================

using Chatbot.Domain.Configuration;
using Chatbot.Infrastructure.RateLimiting;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Chatbot.Tests.Infrastructure;

/// <summary>
/// SlidingWindowRateLimiter testleri
/// </summary>
public class SlidingWindowRateLimiterTests
{
    [Fact]
    public async Task IsAllowedAsync_ShouldAllowRequestsWithinLimit()
    {
        // Arrange
        var settings = Options.Create(new RateLimitSettings
        {
            Enabled = true,
            RequestsPerMinute = 5,
            WindowSeconds = 60
        });
        var limiter = new SlidingWindowRateLimiter(settings);
        
        // Act & Assert
        for (int i = 0; i < 5; i++)
        {
            var allowed = await limiter.IsAllowedAsync("client1");
            allowed.Should().BeTrue();
            await limiter.RecordRequestAsync("client1");
        }
    }
    
    [Fact]
    public async Task IsAllowedAsync_ShouldBlockExcessiveRequests()
    {
        // Arrange
        var settings = Options.Create(new RateLimitSettings
        {
            Enabled = true,
            RequestsPerMinute = 3,
            WindowSeconds = 60
        });
        var limiter = new SlidingWindowRateLimiter(settings);
        
        // Act - 3 istek yap (limit'e kadar)
        for (int i = 0; i < 3; i++)
        {
            await limiter.RecordRequestAsync("client1");
        }
        
        // Assert - 4. istek reddedilmeli
        var allowed = await limiter.IsAllowedAsync("client1");
        allowed.Should().BeFalse();
    }
    
    [Fact]
    public async Task IsAllowedAsync_ShouldReturnTrue_WhenDisabled()
    {
        // Arrange
        var settings = Options.Create(new RateLimitSettings
        {
            Enabled = false,
            RequestsPerMinute = 1,
            WindowSeconds = 60
        });
        var limiter = new SlidingWindowRateLimiter(settings);
        
        // Act - çok fazla istek yap
        for (int i = 0; i < 100; i++)
        {
            await limiter.RecordRequestAsync("client1");
        }
        
        // Assert - devre dışı olduğu için izin verilmeli
        var allowed = await limiter.IsAllowedAsync("client1");
        allowed.Should().BeTrue();
    }
    
    [Fact]
    public async Task GetRemainingRequestsAsync_ShouldReturnCorrectCount()
    {
        // Arrange
        var settings = Options.Create(new RateLimitSettings
        {
            Enabled = true,
            RequestsPerMinute = 10,
            WindowSeconds = 60
        });
        var limiter = new SlidingWindowRateLimiter(settings);
        
        // Act
        await limiter.RecordRequestAsync("client1");
        await limiter.RecordRequestAsync("client1");
        await limiter.RecordRequestAsync("client1");
        
        // Assert
        var remaining = await limiter.GetRemainingRequestsAsync("client1");
        remaining.Should().Be(7);
    }
    
    [Fact]
    public async Task ResetAsync_ShouldClearClientLimits()
    {
        // Arrange
        var settings = Options.Create(new RateLimitSettings
        {
            Enabled = true,
            RequestsPerMinute = 3,
            WindowSeconds = 60
        });
        var limiter = new SlidingWindowRateLimiter(settings);
        
        // 3 istek yap (limit'e ulaş)
        for (int i = 0; i < 3; i++)
        {
            await limiter.RecordRequestAsync("client1");
        }
        
        // Act
        await limiter.ResetAsync("client1");
        
        // Assert
        var remaining = await limiter.GetRemainingRequestsAsync("client1");
        remaining.Should().Be(3); // Varsayılan, ama reset sonrası sıfırdan başlamalı
        
        var allowed = await limiter.IsAllowedAsync("client1");
        allowed.Should().BeTrue();
    }
    
    [Fact]
    public async Task DifferentClients_ShouldHaveSeparateLimits()
    {
        // Arrange
        var settings = Options.Create(new RateLimitSettings
        {
            Enabled = true,
            RequestsPerMinute = 2,
            WindowSeconds = 60
        });
        var limiter = new SlidingWindowRateLimiter(settings);
        
        // Act - client1 için 2 istek
        await limiter.RecordRequestAsync("client1");
        await limiter.RecordRequestAsync("client1");
        
        // Assert - client1 bloklanmalı
        (await limiter.IsAllowedAsync("client1")).Should().BeFalse();
        
        // Assert - client2 hala izinli olmalı
        (await limiter.IsAllowedAsync("client2")).Should().BeTrue();
    }
}
