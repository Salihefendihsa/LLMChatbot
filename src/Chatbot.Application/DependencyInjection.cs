// ============================================================================
// DependencyInjection.cs
// Application katmanı servis kayıtları
// ============================================================================

using Chatbot.Application.Interfaces;
using Chatbot.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Chatbot.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Servisleri kaydet
        services.AddScoped<IChatService, ChatService>();
        services.AddSingleton<IPromptBuilder, PromptBuilder>();
        
        return services;
    }
}
