// ============================================================================
// IChatClient.cs
// LLM istemci arayüzü - OpenAI veya uyumlu API'lerle iletişim
// ============================================================================

using Chatbot.Domain.DTOs;

namespace Chatbot.Application.Interfaces;

/// <summary>
/// LLM API istemcisi arayüzü
/// OpenAI veya uyumlu sağlayıcılarla iletişim kurar
/// </summary>
public interface IChatClient
{
    /// <summary>
    /// Chat completion isteği gönderir (non-streaming)
    /// </summary>
    /// <param name="request">OpenAI formatında istek</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>API yanıtı</returns>
    Task<OpenAIChatResponse> SendChatRequestAsync(
        OpenAIChatRequest request, 
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Streaming chat completion isteği gönderir
    /// </summary>
    /// <param name="request">OpenAI formatında istek (stream=true olmalı)</param>
    /// <param name="cancellationToken">İptal token'ı</param>
    /// <returns>Token chunk'ları async stream olarak</returns>
    IAsyncEnumerable<string> StreamChatRequestAsync(
        OpenAIChatRequest request, 
        CancellationToken cancellationToken = default);
}
