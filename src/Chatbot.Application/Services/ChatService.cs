// ============================================================================
// ChatService.cs
// Ana chat servisi implementasyonu
// Tüm chat işlemlerini koordine eder
// ============================================================================

using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using Chatbot.Application.Interfaces;
using Chatbot.Domain.Configuration;
using Chatbot.Domain.DTOs;
using Chatbot.Domain.Entities;
using Chatbot.Domain.Exceptions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Chatbot.Application.Services;

/// <summary>
/// Ana chat servisi
/// Konuşma yönetimi, rate limiting, tool calling ve LLM iletişimini koordine eder
/// </summary>
public class ChatService : IChatService
{
    private readonly IChatClient _chatClient;
    private readonly IConversationStore _conversationStore;
    private readonly IRateLimiter _rateLimiter;
    private readonly IToolRouter _toolRouter;
    private readonly IPromptBuilder _promptBuilder;
    private readonly OpenAISettings _settings;
    private readonly ILogger<ChatService> _logger;
    
    public ChatService(
        IChatClient chatClient,
        IConversationStore conversationStore,
        IRateLimiter rateLimiter,
        IToolRouter toolRouter,
        IPromptBuilder promptBuilder,
        IOptions<OpenAISettings> settings,
        ILogger<ChatService> logger)
    {
        _chatClient = chatClient;
        _conversationStore = conversationStore;
        _rateLimiter = rateLimiter;
        _toolRouter = toolRouter;
        _promptBuilder = promptBuilder;
        _settings = settings.Value;
        _logger = logger;
    }
    
    /// <summary>
    /// Mesaj gönderir ve yanıt alır (non-streaming)
    /// Tool calling desteği ile
    /// </summary>
    public async Task<ChatResponseDto> SendMessageAsync(ChatRequestDto request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString("N")[..8];
        
        // Rate limiting kontrolü
        var clientId = request.UserId ?? request.SessionId?.ToString() ?? "anonymous";
        if (!await _rateLimiter.IsAllowedAsync(clientId, cancellationToken))
        {
            var retryAfter = await _rateLimiter.GetRetryAfterSecondsAsync(clientId, cancellationToken);
            _logger.LogWarning("[{RequestId}] Rate limit aşıldı: {ClientId}", requestId, clientId);
            throw new RateLimitExceededException(retryAfter);
        }
        
        // Oturum yönetimi - yeni veya mevcut
        Guid sessionId;
        if (request.SessionId.HasValue && request.SessionId != Guid.Empty)
        {
            sessionId = request.SessionId.Value;
            if (!await _conversationStore.SessionExistsAsync(sessionId, cancellationToken))
            {
                _logger.LogWarning("[{RequestId}] Oturum bulunamadı: {SessionId}", requestId, sessionId);
                throw new SessionNotFoundException(sessionId);
            }
        }
        else
        {
            var session = await _conversationStore.CreateSessionAsync(request.UserId, cancellationToken);
            sessionId = session.Id;
            _logger.LogInformation("[{RequestId}] Yeni oturum oluşturuldu: {SessionId}", requestId, sessionId);
        }
        
        // Prompt validation (injection koruması)
        var validationResult = _promptBuilder.ValidateAndSanitize(request.Message);
        if (!validationResult.IsValid)
        {
            _logger.LogWarning("[{RequestId}] Prompt reddedildi: {Reason}", requestId, validationResult.RejectionReason);
            throw new PromptInjectionException();
        }
        
        // Mesaj geçmişini al
        var history = await _conversationStore.GetMessagesAsync(sessionId, cancellationToken);
        
        // OpenAI mesaj listesi oluştur
        var messages = _promptBuilder.BuildMessages(sessionId, history, validationResult.SanitizedMessage);
        
        // Kullanıcı mesajını kaydet
        await _conversationStore.AddMessageAsync(
            sessionId, 
            ChatMessage.FromUser(sessionId, validationResult.SanitizedMessage), 
            cancellationToken);
        
        // OpenAI isteği oluştur
        var openAIRequest = new OpenAIChatRequest
        {
            Model = _settings.Model,
            Messages = messages,
            Temperature = _settings.Temperature,
            MaxTokens = _settings.MaxTokens,
            Stream = false,
            Tools = _toolRouter.GetAvailableTools(),
            ToolChoice = "auto"
        };
        
        // Tool calling olmadan veya tool calling ile yanıt al
        var responseInfo = await ProcessWithToolCallingAsync(openAIRequest, sessionId, requestId, cancellationToken);
        
        // Rate limiter'ı güncelle
        await _rateLimiter.RecordRequestAsync(clientId, cancellationToken);
        
        stopwatch.Stop();
        _logger.LogInformation(
            "[{RequestId}] Session: {SessionId}, ElapsedMs: {ElapsedMs}", 
            requestId, sessionId, stopwatch.ElapsedMilliseconds);
        
        return new ChatResponseDto
        {
            SessionId = sessionId,
            Response = responseInfo.Content,
            ToolCalled = responseInfo.ToolCalled,
            ToolName = responseInfo.ToolName,
            ElapsedMs = stopwatch.ElapsedMilliseconds,
            Usage = responseInfo.Usage
        };
    }
    
    // Result class for internal use to avoid tuple issues
    private class ProcessResult 
    {
        public string Content { get; set; } = string.Empty;
        public bool ToolCalled { get; set; }
        public string? ToolName { get; set; }
        public TokenUsageDto? Usage { get; set; }
    }

    /// <summary>
    /// Tool calling desteği ile yanıt işleme
    /// </summary>
    private async Task<ProcessResult> ProcessWithToolCallingAsync(
        OpenAIChatRequest request, 
        Guid sessionId, 
        string requestId, 
        CancellationToken cancellationToken)
    {
        var maxIterations = 5; // Sonsuz döngü koruması
        var currentIteration = 0;
        bool toolCalled = false;
        string? lastToolName = null;
        
        while (currentIteration < maxIterations)
        {
            currentIteration++;
            
            var response = await _chatClient.SendChatRequestAsync(request, cancellationToken);
            var choice = response.Choices.FirstOrDefault();
            
            if (choice?.Message == null)
            {
                throw new OpenAIApiException("API yanıtı boş");
            }
            
            var currentUsage = response.Usage != null ? new TokenUsageDto
            {
                PromptTokens = response.Usage.PromptTokens,
                CompletionTokens = response.Usage.CompletionTokens,
                TotalTokens = response.Usage.TotalTokens
            } : null;
            
            // Tool çağrısı var mı?
            if (choice.Message.ToolCalls != null && choice.Message.ToolCalls.Any())
            {
                toolCalled = true;
                _logger.LogInformation("[{RequestId}] Tool çağrısı tespit edildi: {ToolCount} tool", 
                    requestId, choice.Message.ToolCalls.Count);
                
                // Asistan mesajını ekle (tool calls ile)
                request.Messages.Add(new OpenAIMessage
                {
                    Role = "assistant",
                    Content = choice.Message.Content,
                    ToolCalls = choice.Message.ToolCalls
                });
                
                // Her tool çağrısını işle
                foreach (var toolCall in choice.Message.ToolCalls)
                {
                    lastToolName = toolCall.Function.Name;
                    _logger.LogInformation("[{RequestId}] Tool çalıştırılıyor: {ToolName}", 
                        requestId, lastToolName);
                    
                    var toolResult = await _toolRouter.ExecuteToolAsync(toolCall, cancellationToken);
                    
                    // Tool sonucunu mesajlara ekle
                    request.Messages.Add(new OpenAIMessage
                    {
                        Role = "tool",
                        Content = toolResult.Result,
                        ToolCallId = toolCall.Id
                    });
                    
                    // Conversation store'a da ekle
                    await _conversationStore.AddMessageAsync(
                        sessionId,
                        ChatMessage.FromTool(sessionId, toolCall.Function.Name, toolCall.Id, toolResult.Result),
                        cancellationToken);
                }
                
                // Tool çağrıları sonrası tekrar modele sor
                continue;
            }
            
            // Tool çağrısı yok, nihai yanıt
            var content = choice.Message.Content ?? "";
            
            // Asistan yanıtını kaydet
            await _conversationStore.AddMessageAsync(
                sessionId,
                ChatMessage.FromAssistant(sessionId, content),
                cancellationToken);
            
            return new ProcessResult 
            { 
                Content = content, 
                ToolCalled = toolCalled, 
                ToolName = lastToolName, 
                Usage = currentUsage 
            };
        }
        
        throw new ChatbotException("Maksimum tool iterasyonu aşıldı", "MAX_ITERATIONS_EXCEEDED");
    }
    
    /// <summary>
    /// Streaming mesaj gönderir
    /// Not: Streaming modunda tool calling desteklenmiyor (basitlik için)
    /// </summary>
    public async IAsyncEnumerable<StreamChunkDto> StreamMessageAsync(
        Guid sessionId, 
        string message, 
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N")[..8];
        
        // Oturum kontrolü
        if (!await _conversationStore.SessionExistsAsync(sessionId, cancellationToken))
        {
            yield return new StreamChunkDto { Error = "Oturum bulunamadı", IsComplete = true };
            yield break;
        }
        
        // Prompt validation
        var validationResult = _promptBuilder.ValidateAndSanitize(message);
        if (!validationResult.IsValid)
        {
            yield return new StreamChunkDto { Error = "Güvenlik nedeniyle bu istek reddedildi", IsComplete = true };
            yield break;
        }
        
        // Mesaj geçmişini al ve OpenAI mesajları oluştur
        var history = await _conversationStore.GetMessagesAsync(sessionId, cancellationToken);
        var messages = _promptBuilder.BuildMessages(sessionId, history, validationResult.SanitizedMessage);
        
        // Kullanıcı mesajını kaydet
        await _conversationStore.AddMessageAsync(
            sessionId, 
            ChatMessage.FromUser(sessionId, validationResult.SanitizedMessage), 
            cancellationToken);
        
        // Streaming isteği
        var request = new OpenAIChatRequest
        {
            Model = _settings.Model,
            Messages = messages,
            Temperature = _settings.Temperature,
            MaxTokens = _settings.MaxTokens,
            Stream = true
            // Streaming modda tool calling kullanmıyoruz
        };
        
        var fullResponse = new StringBuilder();
        
        await foreach (var chunk in _chatClient.StreamChatRequestAsync(request, cancellationToken))
        {
            if (cancellationToken.IsCancellationRequested)
            {
                yield return new StreamChunkDto { IsComplete = true };
                yield break;
            }
            
            fullResponse.Append(chunk);
            yield return new StreamChunkDto { Content = chunk, IsComplete = false };
        }
        
        // Tamamlanmış yanıtı kaydet
        await _conversationStore.AddMessageAsync(
            sessionId,
            ChatMessage.FromAssistant(sessionId, fullResponse.ToString()),
            cancellationToken);
        
        yield return new StreamChunkDto { IsComplete = true };
        
        _logger.LogInformation("[{RequestId}] Streaming tamamlandı, Session: {SessionId}", requestId, sessionId);
    }
    
    /// <summary>
    /// Oturum geçmişini sıfırlar
    /// </summary>
    public async Task<ResetSessionResponseDto> ResetSessionAsync(Guid sessionId, CancellationToken cancellationToken = default)
    {
        if (!await _conversationStore.SessionExistsAsync(sessionId, cancellationToken))
        {
            return new ResetSessionResponseDto
            {
                Success = false,
                Message = "Oturum bulunamadı"
            };
        }
        
        await _conversationStore.ClearSessionAsync(sessionId, cancellationToken);
        _logger.LogInformation("Oturum sıfırlandı: {SessionId}", sessionId);
        
        return new ResetSessionResponseDto
        {
            Success = true,
            Message = "Oturum geçmişi başarıyla temizlendi"
        };
    }
    
    /// <summary>
    /// Yeni oturum oluşturur
    /// </summary>
    public async Task<Guid> CreateSessionAsync(string? userId = null, CancellationToken cancellationToken = default)
    {
        var session = await _conversationStore.CreateSessionAsync(userId, cancellationToken);
        _logger.LogInformation("Yeni oturum oluşturuldu: {SessionId}", session.Id);
        return session.Id;
    }
}
