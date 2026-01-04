// ============================================================================
// OpenAISettings.cs
// OpenAI API ayarları için configuration sınıfı
// ============================================================================

namespace Chatbot.Domain.Configuration;

/// <summary>
/// OpenAI API ayarları
/// appsettings.json veya UserSecrets'tan yüklenir
/// </summary>
public class OpenAISettings
{
    /// <summary>Configuration section adı</summary>
    public const string SectionName = "OpenAI";
    
    /// <summary>
    /// API Base URL (OpenAI veya uyumlu sağlayıcı)
    /// Örnek: https://api.openai.com
    /// </summary>
    public string BaseUrl { get; set; } = "https://api.openai.com";
    
    /// <summary>
    /// API Key - UserSecrets'ta saklanmalı!
    /// </summary>
    public string ApiKey { get; set; } = string.Empty;
    
    /// <summary>
    /// Kullanılacak model adı
    /// Örnek: gpt-4o-mini, gpt-4, gpt-3.5-turbo
    /// </summary>
    public string Model { get; set; } = "gpt-4o-mini";
    
    /// <summary>
    /// Sıcaklık parametresi (0-2 arası)
    /// Düşük değer = daha tutarlı, yüksek değer = daha yaratıcı
    /// </summary>
    public double Temperature { get; set; } = 0.7;
    
    /// <summary>
    /// Maksimum token sayısı (yanıt için)
    /// </summary>
    public int MaxTokens { get; set; } = 2048;
    
    /// <summary>
    /// İstek zaman aşımı (saniye)
    /// </summary>
    public int TimeoutSeconds { get; set; } = 120;
}

/// <summary>
/// Rate limiting ayarları
/// </summary>
public class RateLimitSettings
{
    /// <summary>Configuration section adı</summary>
    public const string SectionName = "RateLimit";
    
    /// <summary>
    /// Dakikada izin verilen maksimum istek sayısı
    /// </summary>
    public int RequestsPerMinute { get; set; } = 20;
    
    /// <summary>
    /// Pencere süresi (saniye)
    /// </summary>
    public int WindowSeconds { get; set; } = 60;
    
    /// <summary>
    /// Rate limiting aktif mi?
    /// </summary>
    public bool Enabled { get; set; } = true;
}

/// <summary>
/// Konuşma deposu ayarları
/// </summary>
public class ConversationStoreSettings
{
    /// <summary>Configuration section adı</summary>
    public const string SectionName = "ConversationStore";
    
    /// <summary>
    /// Depo tipi: InMemory veya Sqlite
    /// </summary>
    public string Type { get; set; } = "InMemory";
    
    /// <summary>
    /// SQLite veritabanı dosya yolu (Sqlite tipi için)
    /// </summary>
    public string SqliteConnectionString { get; set; } = "Data Source=chatbot.db";
    
    /// <summary>
    /// Oturum başına maksimum mesaj sayısı (bellek tasarrufu için)
    /// </summary>
    public int MaxMessagesPerSession { get; set; } = 100;
    
    /// <summary>
    /// Oturum zaman aşımı (dakika) - Aktif olmayan oturumlar temizlenir
    /// </summary>
    public int SessionTimeoutMinutes { get; set; } = 60;
}
