// ============================================================================
// ToolRouter.cs
// Tool/Function çağrılarını yöneten router
// ============================================================================

using System.Text.Json;
using System.Text.Json.Nodes;
using Chatbot.Application.Interfaces;
using Chatbot.Domain.DTOs;
using Chatbot.Domain.Exceptions;
using Microsoft.Extensions.Logging;

namespace Chatbot.Infrastructure.Tools;

/// <summary>
/// Tool router
/// Model'in çağırdığı tool'ları yönetir ve çalıştırır
/// </summary>
public class ToolRouter : IToolRouter
{
    private readonly ILogger<ToolRouter> _logger;
    private readonly Dictionary<string, ITool> _tools;
    
    public ToolRouter(ILogger<ToolRouter> logger)
    {
        _logger = logger;
        
        // Mevcut tool'ları kaydet
        _tools = new Dictionary<string, ITool>(StringComparer.OrdinalIgnoreCase)
        {
            { "get_weather", new GetWeatherTool() },
            { "get_current_time", new GetCurrentTimeTool() }
        };
    }
    
    /// <summary>
    /// Kullanılabilir tool tanımlarını döner
    /// </summary>
    public List<OpenAITool> GetAvailableTools()
    {
        return _tools.Values.Select(t => t.GetDefinition()).ToList();
    }
    
    /// <summary>
    /// Tool çağrısını çalıştırır
    /// </summary>
    public async Task<ToolResult> ExecuteToolAsync(OpenAIToolCall toolCall, CancellationToken cancellationToken = default)
    {
        var toolName = toolCall.Function.Name;
        var arguments = toolCall.Function.Arguments;
        
        _logger.LogInformation("Tool çalıştırılıyor: {ToolName}, Args: {Arguments}", toolName, arguments);
        
        if (!_tools.TryGetValue(toolName, out var tool))
        {
            _logger.LogWarning("Tool bulunamadı: {ToolName}", toolName);
            return new ToolResult
            {
                ToolName = toolName,
                ToolCallId = toolCall.Id,
                Success = false,
                Error = $"Tool bulunamadı: {toolName}",
                Result = JsonSerializer.Serialize(new { error = $"Tool bulunamadı: {toolName}" })
            };
        }
        
        try
        {
            var result = await tool.ExecuteAsync(arguments, cancellationToken);
            
            return new ToolResult
            {
                ToolName = toolName,
                ToolCallId = toolCall.Id,
                Success = true,
                Result = result
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tool çalıştırma hatası: {ToolName}", toolName);
            
            return new ToolResult
            {
                ToolName = toolName,
                ToolCallId = toolCall.Id,
                Success = false,
                Error = ex.Message,
                Result = JsonSerializer.Serialize(new { error = ex.Message })
            };
        }
    }
    
    /// <summary>
    /// Tool var mı kontrol eder
    /// </summary>
    public bool HasTool(string toolName)
    {
        return _tools.ContainsKey(toolName);
    }
}

/// <summary>
/// Tool arayüzü
/// </summary>
public interface ITool
{
    /// <summary>Tool tanımını döner</summary>
    OpenAITool GetDefinition();
    
    /// <summary>Tool'u çalıştırır</summary>
    Task<string> ExecuteAsync(string argumentsJson, CancellationToken cancellationToken = default);
}

/// <summary>
/// Hava durumu tool'u (sahte/demo)
/// </summary>
public class GetWeatherTool : ITool
{
    // Sahte hava durumu verileri
    private static readonly Dictionary<string, (string condition, int tempC)> WeatherData = new(StringComparer.OrdinalIgnoreCase)
    {
        { "İstanbul", ("Parçalı bulutlu", 15) },
        { "Ankara", ("Güneşli", 12) },
        { "İzmir", ("Açık", 18) },
        { "Antalya", ("Güneşli", 22) },
        { "Bursa", ("Yağmurlu", 10) },
        { "Trabzon", ("Sisli", 8) },
        { "London", ("Yağmurlu", 8) },
        { "Paris", ("Bulutlu", 12) },
        { "New York", ("Güneşli", 20) },
        { "Tokyo", ("Açık", 16) }
    };
    
    public OpenAITool GetDefinition()
    {
        return new OpenAITool
        {
            Type = "function",
            Function = new OpenAIFunction
            {
                Name = "get_weather",
                Description = "Belirtilen şehir için güncel hava durumu bilgisini getirir. Türkiye ve dünya şehirlerini destekler.",
                Parameters = new
                {
                    type = "object",
                    properties = new
                    {
                        city = new
                        {
                            type = "string",
                            description = "Hava durumu sorgulanacak şehir adı (örn: İstanbul, Ankara, London)"
                        }
                    },
                    required = new[] { "city" }
                }
            }
        };
    }
    
    public Task<string> ExecuteAsync(string argumentsJson, CancellationToken cancellationToken = default)
    {
        try
        {
            string city = "İstanbul";
            
            if (!string.IsNullOrWhiteSpace(argumentsJson))
            {
                try 
                {
                    var node = JsonNode.Parse(argumentsJson);
                    if (node is JsonObject obj && obj.ContainsKey("city"))
                    {
                        city = obj["city"]?.ToString() ?? "İstanbul";
                    }
                }
                catch
                {
                    // JSON parse hatası veya düz string gelebilir, varsayılanı kullan
                }
            }
            
            // Şehir verisini bul veya varsayılan döndür
            if (WeatherData.TryGetValue(city, out var weather))
            {
                var result = new
                {
                    city = city,
                    condition = weather.condition,
                    temperature_celsius = weather.tempC,
                    temperature_fahrenheit = (weather.tempC * 9 / 5) + 32,
                    humidity = Random.Shared.Next(40, 80),
                    wind_speed_kmh = Random.Shared.Next(5, 30),
                    timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC")
                };
                
                return Task.FromResult(JsonSerializer.Serialize(result));
            }
            else
            {
                // Bilinmeyen şehir için rastgele veri
                var conditions = new[] { "Güneşli", "Bulutlu", "Parçalı bulutlu", "Yağmurlu", "Açık" };
                var result = new
                {
                    city = city,
                    condition = conditions[Random.Shared.Next(conditions.Length)],
                    temperature_celsius = Random.Shared.Next(5, 30),
                    humidity = Random.Shared.Next(40, 80),
                    wind_speed_kmh = Random.Shared.Next(5, 30),
                    timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss UTC"),
                    note = "Bu şehir için gerçek veri bulunamadığından tahmini değerler gösterilmektedir."
                };
                
                return Task.FromResult(JsonSerializer.Serialize(result));
            }
        }
        catch (Exception ex)
        {
            return Task.FromResult(JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }
}

/// <summary>
/// Güncel saat tool'u
/// </summary>
public class GetCurrentTimeTool : ITool
{
    public OpenAITool GetDefinition()
    {
        return new OpenAITool
        {
            Type = "function",
            Function = new OpenAIFunction
            {
                Name = "get_current_time",
                Description = "Belirtilen saat dilimi için güncel saat bilgisini getirir.",
                Parameters = new
                {
                    type = "object",
                    properties = new
                    {
                        timezone = new
                        {
                            type = "string",
                            description = "Saat dilimi (örn: Europe/Istanbul, America/New_York). Belirtilmezse UTC kullanılır."
                        }
                    }
                }
            }
        };
    }
    
    public Task<string> ExecuteAsync(string argumentsJson, CancellationToken cancellationToken = default)
    {
        try
        {
            string? timezoneStr = null;
            
            if (!string.IsNullOrWhiteSpace(argumentsJson))
            {
                try 
                {
                    var node = JsonNode.Parse(argumentsJson);
                    if (node is JsonObject obj && obj.ContainsKey("timezone"))
                    {
                        timezoneStr = obj["timezone"]?.ToString();
                    }
                }
                catch
                {
                    // Yoksay
                }
            }
            
            var result = new Dictionary<string, object>
            {
                { "utc_time", DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") },
                { "timezone", "UTC" }
            };
            
            try
            {
                if (!string.IsNullOrEmpty(timezoneStr))
                {
                    TimeZoneInfo tz;
                    try 
                    {
                        tz = TimeZoneInfo.FindSystemTimeZoneById(timezoneStr);
                    }
                    catch (TimeZoneNotFoundException)
                    {
                        // Windows/Linux uyumluluğu için basit mapping denemesi
                        if (timezoneStr == "Europe/Istanbul")
                            tz = TimeZoneInfo.FindSystemTimeZoneById("Turkey Standard Time");
                        else if (timezoneStr == "Turkey Standard Time")
                            tz = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
                        else
                            throw;
                    }

                    var localTime = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
                    result["local_time"] = localTime.ToString("yyyy-MM-dd HH:mm:ss");
                    result["timezone"] = timezoneStr;
                }
                else
                {
                    // Türkiye saati (varsayılan)
                    // Hata almamak için UTC
                    result["local_time"] = DateTime.UtcNow.AddHours(3).ToString("yyyy-MM-dd HH:mm:ss"); // Yaklaşık TR saati
                    result["timezone"] = "Europe/Istanbul (Approx)";
                }
            }
            catch (Exception)
            {
                result["error"] = "Geçersiz saat dilimi veya konfigürasyon";
            }
            
            return Task.FromResult(JsonSerializer.Serialize(result));
        }
        catch (Exception ex)
        {
            return Task.FromResult(JsonSerializer.Serialize(new { error = ex.Message }));
        }
    }
}
