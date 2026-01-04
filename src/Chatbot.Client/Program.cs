// ============================================================================
// Program.cs
// Console Chatbot İstemcisi
// Hem normal hem streaming modunu destekler
// ============================================================================

using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Chatbot.Client;

class Program
{
    // API base URL (varsayılan)
    private static string _baseUrl = "http://localhost:5000";
    private static Guid? _sessionId = null;
    private static bool _streamMode = true;
    
    private static readonly HttpClient _httpClient = new()
    {
        Timeout = TimeSpan.FromMinutes(5)
    };
    
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };
    
    static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.Title = "LLM Chatbot İstemcisi";
        
        PrintHeader();
        
        // Komut satırı argümanlarını işle
        if (args.Length > 0)
        {
            _baseUrl = args[0].TrimEnd('/');
        }
        
        Console.WriteLine($"🔗 API URL: {_baseUrl}");
        Console.WriteLine($"📡 Mod: {(_streamMode ? "Streaming (SSE)" : "Normal")}");
        Console.WriteLine();
        
        // Health check
        if (!await CheckHealthAsync())
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ API'ye bağlanılamadı. Lütfen API'nin çalıştığından emin olun.");
            Console.ResetColor();
            Console.WriteLine("\nÇıkmak için herhangi bir tuşa basın...");
            Console.ReadKey();
            return;
        }
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("✅ API bağlantısı başarılı!\n");
        Console.ResetColor();
        
        // Yeni oturum oluştur
        await CreateSessionAsync();
        
        PrintHelp();
        
        // Ana döngü
        while (true)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.Write("\n📝 Sen: ");
            Console.ResetColor();
            
            var input = Console.ReadLine()?.Trim();
            
            if (string.IsNullOrEmpty(input))
                continue;
            
            // Komut kontrolü
            if (input.StartsWith('/'))
            {
                if (await HandleCommandAsync(input))
                    break; // /exit komutu
                continue;
            }
            
            // Mesaj gönder
            try
            {
                if (_streamMode)
                {
                    await SendStreamingMessageAsync(input);
                }
                else
                {
                    await SendNormalMessageAsync(input);
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ Hata: {ex.Message}");
                Console.ResetColor();
            }
        }
        
        Console.WriteLine("\nGüle güle! 👋");
    }
    
    /// <summary>
    /// Başlık yazdırır
    /// </summary>
    static void PrintHeader()
    {
        Console.ForegroundColor = ConsoleColor.Magenta;
        Console.WriteLine("""
            ╔══════════════════════════════════════════════════════════╗
            ║         🤖 LLM CHATBOT İSTEMCİSİ - NTP ÖDEV 9 🤖         ║
            ║                                                          ║
            ║  OpenAI Uyumlu Chat Completions API İstemcisi            ║
            ║  Streaming (SSE) ve Normal Mod Desteği                   ║
            ╚══════════════════════════════════════════════════════════╝
            """);
        Console.ResetColor();
        Console.WriteLine();
    }
    
    /// <summary>
    /// Yardım yazdırır
    /// </summary>
    static void PrintHelp()
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("ℹ️  Komutlar:");
        Console.WriteLine("   /help     - Bu yardım mesajını gösterir");
        Console.WriteLine("   /stream   - Streaming moduna geçer");
        Console.WriteLine("   /normal   - Normal moda geçer");
        Console.WriteLine("   /reset    - Sohbet geçmişini sıfırlar");
        Console.WriteLine("   /new      - Yeni oturum başlatır");
        Console.WriteLine("   /session  - Mevcut oturum ID'sini gösterir");
        Console.WriteLine("   /exit     - Programdan çıkar");
        Console.ResetColor();
    }
    
    /// <summary>
    /// API health check
    /// </summary>
    static async Task<bool> CheckHealthAsync()
    {
        try
        {
            var response = await _httpClient.GetAsync($"{_baseUrl}/health");
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    static async Task CreateSessionAsync()
    {
        try
        {
            var response = await _httpClient.PostAsync($"{_baseUrl}/api/chat/session", null);
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
                
                if (result.TryGetProperty("sessionId", out var sessionIdProp))
                {
                    _sessionId = Guid.Parse(sessionIdProp.GetString()!);
                    Console.WriteLine($"🆔 Oturum ID: {_sessionId}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"❌ Oturum oluşturulamadı: {ex.Message}");
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Komut işler
    /// </summary>
    static async Task<bool> HandleCommandAsync(string command)
    {
        switch (command.ToLower())
        {
            case "/exit":
            case "/quit":
            case "/q":
                return true;
            
            case "/help":
            case "/?":
                PrintHelp();
                break;
            
            case "/stream":
                _streamMode = true;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("📡 Streaming modu aktif");
                Console.ResetColor();
                break;
            
            case "/normal":
                _streamMode = false;
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine("📤 Normal mod aktif");
                Console.ResetColor();
                break;
            
            case "/reset":
                await ResetSessionAsync();
                break;
            
            case "/new":
                await CreateSessionAsync();
                break;
            
            case "/session":
                Console.WriteLine($"🆔 Mevcut Oturum ID: {_sessionId ?? Guid.Empty}");
                break;
            
            default:
                Console.ForegroundColor = ConsoleColor.Yellow;
                Console.WriteLine($"⚠️ Bilinmeyen komut: {command}. /help yazarak komutları görebilirsiniz.");
                Console.ResetColor();
                break;
        }
        
        return false;
    }
    
    /// <summary>
    /// Normal modda mesaj gönderir
    /// </summary>
    static async Task SendNormalMessageAsync(string message)
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("⏳ Yanıt bekleniyor...");
        Console.ResetColor();
        
        var request = new
        {
            sessionId = _sessionId,
            message = message
        };
        
        var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/api/chat/send", request, _jsonOptions);
        var content = await response.Content.ReadAsStringAsync();
        
        if (response.IsSuccessStatusCode)
        {
            var result = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
            
            // Session ID'yi güncelle (ilk mesajda oluşturulmuş olabilir)
            if (result.TryGetProperty("sessionId", out var sessionIdProp))
            {
                _sessionId = Guid.Parse(sessionIdProp.GetString()!);
            }
            
            var responseText = result.GetProperty("response").GetString();
            var elapsedMs = result.GetProperty("elapsedMs").GetInt64();
            var toolCalled = result.TryGetProperty("toolCalled", out var toolProp) && toolProp.GetBoolean();
            
            Console.ForegroundColor = ConsoleColor.Green;
            Console.Write("\n🤖 Asistan: ");
            Console.ResetColor();
            Console.WriteLine(responseText);
            
            // Meta bilgi
            Console.ForegroundColor = ConsoleColor.DarkGray;
            Console.Write($"   ⏱️ {elapsedMs}ms");
            if (toolCalled)
            {
                var toolName = result.TryGetProperty("toolName", out var tn) ? tn.GetString() : "?";
                Console.Write($" | 🔧 Tool: {toolName}");
            }
            Console.WriteLine();
            Console.ResetColor();
        }
        else
        {
            var error = JsonSerializer.Deserialize<JsonElement>(content, _jsonOptions);
            var errorMessage = error.TryGetProperty("message", out var msg) ? msg.GetString() : content;
            
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n❌ Hata ({response.StatusCode}): {errorMessage}");
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Streaming modda mesaj gönderir (SSE)
    /// </summary>
    static async Task SendStreamingMessageAsync(string message)
    {
        if (_sessionId == null)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("⚠️ Oturum bulunamadı, yeni oturum oluşturuluyor...");
            Console.ResetColor();
            await CreateSessionAsync();
        }
        
        if (_sessionId == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("❌ Oturum oluşturulamadı.");
            Console.ResetColor();
            return;
        }
        
        var encodedMessage = Uri.EscapeDataString(message);
        var url = $"{_baseUrl}/api/chat/stream?sessionId={_sessionId}&message={encodedMessage}";
        
        Console.ForegroundColor = ConsoleColor.Green;
        Console.Write("\n🤖 Asistan: ");
        Console.ResetColor();
        
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("text/event-stream"));
            
            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"\n❌ Hata ({response.StatusCode}): {errorContent}");
                Console.ResetColor();
                return;
            }
            
            await using var stream = await response.Content.ReadAsStreamAsync();
            using var reader = new StreamReader(stream);
            
            var fullResponse = new StringBuilder();
            
            while (!reader.EndOfStream)
            {
                var line = await reader.ReadLineAsync();
                
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                
                if (!line.StartsWith("data: "))
                    continue;
                
                var data = line["data: ".Length..];
                
                if (data == "[DONE]")
                    break;
                
                try
                {
                    var chunk = JsonSerializer.Deserialize<JsonElement>(data, _jsonOptions);
                    
                    if (chunk.TryGetProperty("error", out var error))
                    {
                        Console.ForegroundColor = ConsoleColor.Red;
                        Console.WriteLine($"\n❌ {error.GetString()}");
                        Console.ResetColor();
                        break;
                    }
                    
                    if (chunk.TryGetProperty("content", out var content))
                    {
                        var text = content.GetString();
                        if (!string.IsNullOrEmpty(text))
                        {
                            Console.Write(text);
                            fullResponse.Append(text);
                        }
                    }
                    
                    if (chunk.TryGetProperty("isComplete", out var isComplete) && isComplete.GetBoolean())
                    {
                        break;
                    }
                }
                catch (JsonException)
                {
                    // Geçersiz JSON, atla
                }
            }
            
            Console.WriteLine(); // Yeni satır
        }
        catch (HttpRequestException ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"\n❌ Bağlantı hatası: {ex.Message}");
            Console.ResetColor();
        }
    }
    
    /// <summary>
    /// Oturumu sıfırlar
    /// </summary>
    static async Task ResetSessionAsync()
    {
        if (_sessionId == null)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("⚠️ Aktif oturum yok.");
            Console.ResetColor();
            return;
        }
        
        var request = new { sessionId = _sessionId };
        var response = await _httpClient.PostAsJsonAsync($"{_baseUrl}/api/chat/reset", request, _jsonOptions);
        
        if (response.IsSuccessStatusCode)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("✅ Sohbet geçmişi temizlendi.");
            Console.ResetColor();
        }
        else
        {
            var content = await response.Content.ReadAsStringAsync();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"❌ Sıfırlama başarısız: {content}");
            Console.ResetColor();
        }
    }
}
