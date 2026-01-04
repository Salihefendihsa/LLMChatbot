// ============================================================================
// ToolRouterTests.cs
// Tool router testleri
// ============================================================================

using Chatbot.Domain.DTOs;
using Chatbot.Infrastructure.Tools;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Chatbot.Tests.Infrastructure;

/// <summary>
/// ToolRouter testleri
/// </summary>
public class ToolRouterTests
{
    private readonly ToolRouter _toolRouter;
    
    public ToolRouterTests()
    {
        var logger = Mock.Of<ILogger<ToolRouter>>();
        _toolRouter = new ToolRouter(logger);
    }
    
    [Fact]
    public void GetAvailableTools_ShouldReturnToolList()
    {
        // Act
        var tools = _toolRouter.GetAvailableTools();
        
        // Assert
        tools.Should().NotBeEmpty();
        tools.Should().Contain(t => t.Function.Name == "get_weather");
        tools.Should().Contain(t => t.Function.Name == "get_current_time");
    }
    
    [Fact]
    public void HasTool_ShouldReturnTrue_ForExistingTool()
    {
        // Assert
        _toolRouter.HasTool("get_weather").Should().BeTrue();
        _toolRouter.HasTool("get_current_time").Should().BeTrue();
    }
    
    [Fact]
    public void HasTool_ShouldReturnFalse_ForNonExistingTool()
    {
        // Assert
        _toolRouter.HasTool("non_existing_tool").Should().BeFalse();
    }
    
    [Fact]
    public void HasTool_ShouldBeCaseInsensitive()
    {
        // Assert
        _toolRouter.HasTool("GET_WEATHER").Should().BeTrue();
        _toolRouter.HasTool("Get_Weather").Should().BeTrue();
        _toolRouter.HasTool("get_weather").Should().BeTrue();
    }
    
    [Fact]
    public async Task ExecuteToolAsync_GetWeather_ShouldReturnWeatherData()
    {
        // Arrange
        var toolCall = new OpenAIToolCall
        {
            Id = "call_123",
            Type = "function",
            Function = new OpenAIFunctionCall
            {
                Name = "get_weather",
                Arguments = "{\"city\": \"İstanbul\"}"
            }
        };
        
        // Act
        var result = await _toolRouter.ExecuteToolAsync(toolCall);
        
        // Assert
        result.Success.Should().BeTrue();
        result.ToolName.Should().Be("get_weather");
        result.ToolCallId.Should().Be("call_123");
        result.Result.Should().Contain("city");
        result.Result.Should().Contain("temperature");
    }
    
    [Fact]
    public async Task ExecuteToolAsync_GetCurrentTime_ShouldReturnTimeData()
    {
        // Arrange
        var toolCall = new OpenAIToolCall
        {
            Id = "call_456",
            Type = "function",
            Function = new OpenAIFunctionCall
            {
                Name = "get_current_time",
                Arguments = "{}"
            }
        };
        
        // Act
        var result = await _toolRouter.ExecuteToolAsync(toolCall);
        
        // Assert
        result.Success.Should().BeTrue();
        result.Result.Should().Contain("utc_time");
    }
    
    [Fact]
    public async Task ExecuteToolAsync_NonExistingTool_ShouldReturnError()
    {
        // Arrange
        var toolCall = new OpenAIToolCall
        {
            Id = "call_789",
            Type = "function",
            Function = new OpenAIFunctionCall
            {
                Name = "non_existing_tool",
                Arguments = "{}"
            }
        };
        
        // Act
        var result = await _toolRouter.ExecuteToolAsync(toolCall);
        
        // Assert
        result.Success.Should().BeFalse();
        result.Error.Should().Contain("bulunamadı");
    }
    
    [Fact]
    public void GetAvailableTools_ShouldHaveValidToolDefinitions()
    {
        // Act
        var tools = _toolRouter.GetAvailableTools();
        
        // Assert
        foreach (var tool in tools)
        {
            tool.Type.Should().Be("function");
            tool.Function.Name.Should().NotBeNullOrWhiteSpace();
            tool.Function.Description.Should().NotBeNullOrWhiteSpace();
            tool.Function.Parameters.Should().NotBeNull();
        }
    }
}
