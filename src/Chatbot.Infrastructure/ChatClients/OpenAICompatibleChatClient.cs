// ============================================================================
// OpenAICompatibleChatClient.cs
// OpenAI uyumlu API istemcisi
// HttpClientFactory kullanarak güvenli HTTP iletişimi
// ============================================================================

using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Chatbot.Application.Interfaces;
using Chatbot.Domain.Configuration;
using Chatbot.Domain.DTOs;
using Chatbot.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chatbot.Infrastructure.ChatClients;

/// <summary>
/// OpenAI ve uyumlu API'ler için HTTP istemcisi
/// HttpClientFactory ile yönetilen, thread-safe implementasyon
/// </summary>
public class OpenAICompatibleChatClient : IChatClient
{
    private readonly HttpClient _httpClient;
    private readonly OpenAISettings _settings;
    private readonly ILogger<OpenAICompatibleChatClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;
    
    public OpenAICompatibleChatClient(
        HttpClient httpClient,
        IOptions<OpenAISettings> settings,
        ILogger<OpenAICompatibleChatClient> logger)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
        _logger = logger;
        
        // JSON serialization ayarları
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
        
        // Base address ve authorization header'ı ayarla
        _httpClient.BaseAddress = new Uri(_settings.BaseUrl);
        _httpClient.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", _settings.ApiKey);
        _httpClient.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);
    }
    
    /// <summary>
    /// Non-streaming chat completion isteği
    /// </summary>
    public async Task<OpenAIChatResponse> SendChatRequestAsync(
        OpenAIChatRequest request, 
        CancellationToken cancellationToken = default)
    {
        request.Stream = false;
        
        var requestJson = JsonSerializer.Serialize(request, _jsonOptions);
        _logger.LogDebug("OpenAI isteği gönderiliyor: {Model}", request.Model);
        
        var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
        
        try
        {
            var response = await _httpClient.PostAsync("/v1/chat/completions", content, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("OpenAI API hatası: {StatusCode} - {Error}", 
                    response.StatusCode, errorContent);
                
                // Hata yanıtını parse etmeyi dene
                try
                {
                    var errorResponse = JsonSerializer.Deserialize<OpenAIErrorResponse>(errorContent, _jsonOptions);
                    throw new OpenAIApiException(
                        errorResponse?.Error?.Message ?? "Bilinmeyen API hatası",
                        errorResponse?.Error?.Type,
                        (int)response.StatusCode);
                }
                catch (JsonException)
                {
                    throw new OpenAIApiException(
                        $"API hatası: {response.StatusCode}",
                        null,
                        (int)response.StatusCode);
                }
            }
            
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var chatResponse = JsonSerializer.Deserialize<OpenAIChatResponse>(responseContent, _jsonOptions);
            
            if (chatResponse == null)
            {
                throw new OpenAIApiException("API yanıtı parse edilemedi");
            }
            
            _logger.LogDebug("OpenAI yanıtı alındı: {Tokens} token", chatResponse.Usage?.TotalTokens ?? 0);
            return chatResponse;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP isteği başarısız");
            throw new OpenAIApiException($"Bağlantı hatası: {ex.Message}");
        }
        catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
        {
            _logger.LogError("API isteği zaman aşımına uğradı");
            throw new OpenAIApiException("İstek zaman aşımına uğradı");
        }
    }
    
    /// <summary>
    /// Streaming chat completion isteği (Server-Sent Events)
    /// Token token yanıt döner
    /// </summary>
    public async IAsyncEnumerable<string> StreamChatRequestAsync(
        OpenAIChatRequest request, 
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        request.Stream = true;
        
        var requestJson = JsonSerializer.Serialize(request, _jsonOptions);
        var content = new StringContent(requestJson, Encoding.UTF8, "application/json");
        
        _logger.LogDebug("OpenAI streaming isteği gönderiliyor: {Model}", request.Model);
        
        HttpResponseMessage? response = null;
        
        try
        {
            // Streaming için response'u disposable tutmamız gerekiyor
            var requestMessage = new HttpRequestMessage(HttpMethod.Post, "/v1/chat/completions")
            {
                Content = content
            };
            
            response = await _httpClient.SendAsync(
                requestMessage, 
                HttpCompletionOption.ResponseHeadersRead, 
                cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("OpenAI streaming hatası: {StatusCode} - {Error}", 
                    response.StatusCode, errorContent);
                throw new OpenAIApiException($"Streaming hatası: {response.StatusCode}");
            }
            
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);
            
            while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellationToken);
                
                if (string.IsNullOrWhiteSpace(line))
                    continue;
                
                // SSE formatı: "data: {...}" veya "data: [DONE]"
                if (!line.StartsWith("data: "))
                    continue;
                
                var data = line["data: ".Length..];
                
                if (data == "[DONE]")
                {
                    _logger.LogDebug("Streaming tamamlandı");
                    yield break;
                }
                
                // JSON parse
                OpenAIChatResponse? chunk;
                try
                {
                    chunk = JsonSerializer.Deserialize<OpenAIChatResponse>(data, _jsonOptions);
                }
                catch (JsonException)
                {
                    _logger.LogWarning("Chunk parse edilemedi: {Data}", data);
                    continue;
                }
                
                var deltaContent = chunk?.Choices?.FirstOrDefault()?.Delta?.Content;
                
                if (!string.IsNullOrEmpty(deltaContent))
                {
                    yield return deltaContent;
                }
            }
        }
        finally
        {
            response?.Dispose();
        }
    }
}
