// ============================================================================
// IToolRouter.cs
// Tool/Function calling arayüzü
// ============================================================================

using Chatbot.Domain.DTOs;

namespace Chatbot.Application.Interfaces;

/// <summary>
/// Tool çağrısı sonucu
/// </summary>
public class ToolResult
{
    /// <summary>Tool adı</summary>
    public string ToolName { get; set; } = string.Empty;
    
    /// <summary>Tool çağrısı kimliği</summary>
    public string ToolCallId { get; set; } = string.Empty;
    
    /// <summary>Sonuç (JSON string)</summary>
    public string Result { get; set; } = string.Empty;
    
    /// <summary>Başarılı mı?</summary>
    public bool Success { get; set; }
    
    /// <summary>Hata mesajı (varsa)</summary>
    public string? Error { get; set; }
}

/// <summary>
/// Tool router arayüzü
/// Model'in çağırdığı tool'ları yönetir ve çalıştırır
/// </summary>
public interface IToolRouter
{
    /// <summary>
    /// Kullanılabilir tool tanımlarını döner (OpenAI formatında)
    /// </summary>
    /// <returns>Tool listesi</returns>
    List<OpenAITool> GetAvailableTools();
    
    /// <summary>
    /// Tool çağrısını çalıştırır
    /// </summary>
    /// <param name="toolCall">OpenAI tool çağrısı</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Tool sonucu</returns>
    Task<ToolResult> ExecuteToolAsync(OpenAIToolCall toolCall, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Tool var mı kontrol eder
    /// </summary>
    /// <param name="toolName">Tool adı</param>
    /// <returns>Varsa true</returns>
    bool HasTool(string toolName);
}
