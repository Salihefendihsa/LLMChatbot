// ============================================================================
// OpenAIDtos.cs
// OpenAI API ile iletişim için kullanılan DTO'lar
// ============================================================================

using System.Text.Json.Serialization;

namespace Chatbot.Domain.DTOs;

/// <summary>
/// OpenAI Chat Completions API isteği
/// </summary>
public class OpenAIChatRequest
{
    /// <summary>Model adı (örn: gpt-4o-mini)</summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;
    
    /// <summary>Mesaj listesi</summary>
    [JsonPropertyName("messages")]
    public List<OpenAIMessage> Messages { get; set; } = new();
    
    /// <summary>Sıcaklık parametresi (0-2 arası, default 1)</summary>
    [JsonPropertyName("temperature")]
    public double Temperature { get; set; } = 0.7;
    
    /// <summary>Streaming aktif mi?</summary>
    [JsonPropertyName("stream")]
    public bool Stream { get; set; }
    
    /// <summary>Maksimum token sayısı (opsiyonel)</summary>
    [JsonPropertyName("max_tokens")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxTokens { get; set; }
    
    /// <summary>Tool tanımları (function calling için)</summary>
    [JsonPropertyName("tools")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<OpenAITool>? Tools { get; set; }
    
    /// <summary>Tool seçimi davranışı</summary>
    [JsonPropertyName("tool_choice")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ToolChoice { get; set; }
}

/// <summary>
/// OpenAI mesaj formatı
/// </summary>
public class OpenAIMessage
{
    /// <summary>Rol: system, user, assistant, tool</summary>
    [JsonPropertyName("role")]
    public string Role { get; set; } = string.Empty;
    
    /// <summary>Mesaj içeriği</summary>
    [JsonPropertyName("content")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Content { get; set; }
    
    /// <summary>Tool çağrıları (assistant mesajlarında)</summary>
    [JsonPropertyName("tool_calls")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<OpenAIToolCall>? ToolCalls { get; set; }
    
    /// <summary>Tool çağrısı kimliği (tool mesajlarında)</summary>
    [JsonPropertyName("tool_call_id")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ToolCallId { get; set; }
}

/// <summary>
/// OpenAI tool tanımı
/// </summary>
public class OpenAITool
{
    /// <summary>Tool tipi (şimdilik sadece "function")</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "function";
    
    /// <summary>Function tanımı</summary>
    [JsonPropertyName("function")]
    public OpenAIFunction Function { get; set; } = new();
}

/// <summary>
/// OpenAI function tanımı
/// </summary>
public class OpenAIFunction
{
    /// <summary>Function adı</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    /// <summary>Function açıklaması</summary>
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
    
    /// <summary>Parametreler (JSON Schema formatında)</summary>
    [JsonPropertyName("parameters")]
    public object Parameters { get; set; } = new { type = "object", properties = new { } };
}

/// <summary>
/// OpenAI tool çağrısı
/// </summary>
public class OpenAIToolCall
{
    /// <summary>Çağrı kimliği</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    /// <summary>Tip (function)</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = "function";
    
    /// <summary>Çağrılan function</summary>
    [JsonPropertyName("function")]
    public OpenAIFunctionCall Function { get; set; } = new();
}

/// <summary>
/// OpenAI function çağrısı detayları
/// </summary>
public class OpenAIFunctionCall
{
    /// <summary>Function adı</summary>
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;
    
    /// <summary>Argümanlar (JSON string)</summary>
    [JsonPropertyName("arguments")]
    public string Arguments { get; set; } = "{}";
}

/// <summary>
/// OpenAI Chat Completions API yanıtı
/// </summary>
public class OpenAIChatResponse
{
    /// <summary>Yanıt kimliği</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
    
    /// <summary>Object tipi</summary>
    [JsonPropertyName("object")]
    public string Object { get; set; } = string.Empty;
    
    /// <summary>Oluşturulma zamanı (Unix timestamp)</summary>
    [JsonPropertyName("created")]
    public long Created { get; set; }
    
    /// <summary>Model adı</summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;
    
    /// <summary>Seçenekler listesi</summary>
    [JsonPropertyName("choices")]
    public List<OpenAIChoice> Choices { get; set; } = new();
    
    /// <summary>Token kullanımı</summary>
    [JsonPropertyName("usage")]
    public OpenAIUsage? Usage { get; set; }
}

/// <summary>
/// OpenAI seçenek
/// </summary>
public class OpenAIChoice
{
    /// <summary>Seçenek indexi</summary>
    [JsonPropertyName("index")]
    public int Index { get; set; }
    
    /// <summary>Mesaj</summary>
    [JsonPropertyName("message")]
    public OpenAIMessage? Message { get; set; }
    
    /// <summary>Delta (streaming için)</summary>
    [JsonPropertyName("delta")]
    public OpenAIDelta? Delta { get; set; }
    
    /// <summary>Bitiş nedeni</summary>
    [JsonPropertyName("finish_reason")]
    public string? FinishReason { get; set; }
}

/// <summary>
/// Streaming delta
/// </summary>
public class OpenAIDelta
{
    /// <summary>Rol (sadece ilk chunk'ta)</summary>
    [JsonPropertyName("role")]
    public string? Role { get; set; }
    
    /// <summary>İçerik parçası</summary>
    [JsonPropertyName("content")]
    public string? Content { get; set; }
    
    /// <summary>Tool çağrıları</summary>
    [JsonPropertyName("tool_calls")]
    public List<OpenAIToolCall>? ToolCalls { get; set; }
}

/// <summary>
/// OpenAI token kullanımı
/// </summary>
public class OpenAIUsage
{
    /// <summary>Prompt token sayısı</summary>
    [JsonPropertyName("prompt_tokens")]
    public int PromptTokens { get; set; }
    
    /// <summary>Completion token sayısı</summary>
    [JsonPropertyName("completion_tokens")]
    public int CompletionTokens { get; set; }
    
    /// <summary>Toplam token</summary>
    [JsonPropertyName("total_tokens")]
    public int TotalTokens { get; set; }
}

/// <summary>
/// OpenAI hata yanıtı
/// </summary>
public class OpenAIErrorResponse
{
    /// <summary>Hata detayları</summary>
    [JsonPropertyName("error")]
    public OpenAIError? Error { get; set; }
}

/// <summary>
/// OpenAI hata detayı
/// </summary>
public class OpenAIError
{
    /// <summary>Hata mesajı</summary>
    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
    
    /// <summary>Hata tipi</summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
    
    /// <summary>Hata kodu</summary>
    [JsonPropertyName("code")]
    public string? Code { get; set; }
}
