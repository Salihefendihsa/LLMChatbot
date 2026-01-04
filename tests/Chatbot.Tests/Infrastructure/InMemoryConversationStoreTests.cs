// ============================================================================
// InMemoryConversationStoreTests.cs
// InMemory konuşma deposu testleri
// ============================================================================

using Chatbot.Domain.Configuration;
using Chatbot.Domain.Entities;
using Chatbot.Infrastructure.Stores;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Chatbot.Tests.Infrastructure;

/// <summary>
/// InMemoryConversationStore testleri
/// </summary>
public class InMemoryConversationStoreTests
{
    private readonly InMemoryConversationStore _store;
    
    public InMemoryConversationStoreTests()
    {
        var settings = Options.Create(new ConversationStoreSettings
        {
            MaxMessagesPerSession = 10,
            SessionTimeoutMinutes = 60
        });
        
        _store = new InMemoryConversationStore(settings);
    }
    
    [Fact]
    public async Task CreateSessionAsync_ShouldCreateNewSession()
    {
        // Act
        var session = await _store.CreateSessionAsync("user123");
        
        // Assert
        session.Should().NotBeNull();
        session.Id.Should().NotBeEmpty();
        session.UserId.Should().Be("user123");
        session.Messages.Should().BeEmpty();
    }
    
    [Fact]
    public async Task GetSessionAsync_ShouldReturnExistingSession()
    {
        // Arrange
        var session = await _store.CreateSessionAsync();
        
        // Act
        var retrieved = await _store.GetSessionAsync(session.Id);
        
        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Id.Should().Be(session.Id);
    }
    
    [Fact]
    public async Task GetSessionAsync_ShouldReturnNull_WhenSessionNotExists()
    {
        // Act
        var result = await _store.GetSessionAsync(Guid.NewGuid());
        
        // Assert
        result.Should().BeNull();
    }
    
    [Fact]
    public async Task AddMessageAsync_ShouldAddMessageToSession()
    {
        // Arrange
        var session = await _store.CreateSessionAsync();
        var message = ChatMessage.FromUser(session.Id, "Merhaba!");
        
        // Act
        await _store.AddMessageAsync(session.Id, message);
        
        // Assert
        var messages = await _store.GetMessagesAsync(session.Id);
        messages.Should().HaveCount(1);
        messages[0].Content.Should().Be("Merhaba!");
        messages[0].Role.Should().Be(MessageRole.User);
    }
    
    [Fact]
    public async Task AddMessageAsync_ShouldEnforceMaxMessages()
    {
        // Arrange
        var session = await _store.CreateSessionAsync();
        
        // Act - 15 mesaj ekle (max 10)
        for (int i = 0; i < 15; i++)
        {
            await _store.AddMessageAsync(session.Id, ChatMessage.FromUser(session.Id, $"Mesaj {i + 1}"));
        }
        
        // Assert
        var messages = await _store.GetMessagesAsync(session.Id);
        messages.Count.Should().BeLessOrEqualTo(10);
        // Son mesaj en yeni olmalı
        messages.Last().Content.Should().Be("Mesaj 15");
    }
    
    [Fact]
    public async Task ClearSessionAsync_ShouldRemoveAllNonSystemMessages()
    {
        // Arrange
        var session = await _store.CreateSessionAsync();
        await _store.AddMessageAsync(session.Id, ChatMessage.FromSystem(session.Id, "Sistem"));
        await _store.AddMessageAsync(session.Id, ChatMessage.FromUser(session.Id, "Kullanıcı"));
        await _store.AddMessageAsync(session.Id, ChatMessage.FromAssistant(session.Id, "Asistan"));
        
        // Act
        await _store.ClearSessionAsync(session.Id);
        
        // Assert
        var messages = await _store.GetMessagesAsync(session.Id);
        messages.Should().HaveCount(1); // Sadece sistem mesajı kalmalı
        messages[0].Role.Should().Be(MessageRole.System);
    }
    
    [Fact]
    public async Task DeleteSessionAsync_ShouldRemoveSession()
    {
        // Arrange
        var session = await _store.CreateSessionAsync();
        
        // Act
        await _store.DeleteSessionAsync(session.Id);
        
        // Assert
        var exists = await _store.SessionExistsAsync(session.Id);
        exists.Should().BeFalse();
    }
    
    [Fact]
    public async Task SessionExistsAsync_ShouldReturnCorrectValue()
    {
        // Arrange
        var session = await _store.CreateSessionAsync();
        
        // Assert - var olan oturum
        (await _store.SessionExistsAsync(session.Id)).Should().BeTrue();
        
        // Assert - olmayan oturum
        (await _store.SessionExistsAsync(Guid.NewGuid())).Should().BeFalse();
    }
}
