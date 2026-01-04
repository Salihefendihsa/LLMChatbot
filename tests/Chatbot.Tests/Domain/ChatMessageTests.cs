// ============================================================================
// ChatMessageTests.cs
// Domain entity testleri
// ============================================================================

using Chatbot.Domain.Entities;
using FluentAssertions;
using Xunit;

namespace Chatbot.Tests.Domain;

/// <summary>
/// ChatMessage entity testleri
/// </summary>
public class ChatMessageTests
{
    [Fact]
    public void FromUser_ShouldCreateUserMessage()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        
        // Act
        var message = ChatMessage.FromUser(sessionId, "Test mesajı");
        
        // Assert
        message.Role.Should().Be(MessageRole.User);
        message.SessionId.Should().Be(sessionId);
        message.Content.Should().Be("Test mesajı");
        message.Id.Should().NotBeEmpty();
        message.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
    
    [Fact]
    public void FromAssistant_ShouldCreateAssistantMessage()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        
        // Act
        var message = ChatMessage.FromAssistant(sessionId, "Yanıt");
        
        // Assert
        message.Role.Should().Be(MessageRole.Assistant);
        message.Content.Should().Be("Yanıt");
    }
    
    [Fact]
    public void FromSystem_ShouldCreateSystemMessage()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        
        // Act
        var message = ChatMessage.FromSystem(sessionId, "Sistem talimatı");
        
        // Assert
        message.Role.Should().Be(MessageRole.System);
    }
    
    [Fact]
    public void FromTool_ShouldCreateToolMessage()
    {
        // Arrange
        var sessionId = Guid.NewGuid();
        
        // Act
        var message = ChatMessage.FromTool(sessionId, "get_weather", "call_123", "{\"temp\": 20}");
        
        // Assert
        message.Role.Should().Be(MessageRole.Tool);
        message.ToolName.Should().Be("get_weather");
        message.ToolCallId.Should().Be("call_123");
        message.Content.Should().Contain("temp");
    }
}

/// <summary>
/// ChatSession entity testleri
/// </summary>
public class ChatSessionTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaults()
    {
        // Act
        var session = new ChatSession();
        
        // Assert
        session.Id.Should().NotBeEmpty();
        session.Messages.Should().BeEmpty();
        session.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
        session.LastActivityAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
    
    [Fact]
    public void AddMessage_ShouldAddMessageAndUpdateActivity()
    {
        // Arrange
        var session = new ChatSession();
        var initialActivity = session.LastActivityAt;
        
        // Biraz bekle
        Thread.Sleep(10);
        
        // Act
        session.AddMessage(ChatMessage.FromUser(session.Id, "Test"));
        
        // Assert
        session.Messages.Should().HaveCount(1);
        session.LastActivityAt.Should().BeOnOrAfter(initialActivity);
    }
    
    [Fact]
    public void ClearHistory_ShouldKeepOnlySystemMessages()
    {
        // Arrange
        var session = new ChatSession();
        session.AddMessage(ChatMessage.FromSystem(session.Id, "Sistem"));
        session.AddMessage(ChatMessage.FromUser(session.Id, "Kullanıcı"));
        session.AddMessage(ChatMessage.FromAssistant(session.Id, "Asistan"));
        
        // Act
        session.ClearHistory();
        
        // Assert
        session.Messages.Should().HaveCount(1);
        session.Messages.All(m => m.Role == MessageRole.System).Should().BeTrue();
    }
}
