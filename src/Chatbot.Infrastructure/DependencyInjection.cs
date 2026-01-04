// ============================================================================
// DependencyInjection.cs
// Infrastructure katmanı DI kayıtları
// ============================================================================

using Chatbot.Application.Interfaces;
using Chatbot.Application.Services;
using Chatbot.Domain.Configuration;
using Chatbot.Infrastructure.ChatClients;
using Chatbot.Infrastructure.Data;
using Chatbot.Infrastructure.RateLimiting;
using Chatbot.Infrastructure.Stores;
using Chatbot.Infrastructure.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Chatbot.Infrastructure;

/// <summary>
/// Infrastructure katmanı bağımlılık kayıtları
/// </summary>
public static class DependencyInjection
{
    /// <summary>
    /// Infrastructure servislerini kaydeder
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, 
        IConfiguration configuration)
    {
        // Configuration binding
        services.Configure<OpenAISettings>(configuration.GetSection(OpenAISettings.SectionName));
        services.Configure<RateLimitSettings>(configuration.GetSection(RateLimitSettings.SectionName));
        services.Configure<ConversationStoreSettings>(configuration.GetSection(ConversationStoreSettings.SectionName));
        
        // OpenAI istemcisi (HttpClientFactory ile)
        services.AddHttpClient<IChatClient, OpenAICompatibleChatClient>()
            .ConfigureHttpClient((sp, client) =>
            {
                var settings = configuration.GetSection(OpenAISettings.SectionName).Get<OpenAISettings>();
                client.Timeout = TimeSpan.FromSeconds(settings?.TimeoutSeconds ?? 120);
            });
        
        // Konuşma deposu (InMemory veya SQLite)
        var storeType = configuration.GetSection(ConversationStoreSettings.SectionName)
            .Get<ConversationStoreSettings>()?.Type ?? "InMemory";
        
        if (storeType.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            // SQLite için EF Core
            var connectionString = configuration.GetSection(ConversationStoreSettings.SectionName)
                .Get<ConversationStoreSettings>()?.SqliteConnectionString ?? "Data Source=chatbot.db";
            
            services.AddDbContext<ChatbotDbContext>(options =>
                options.UseSqlite(connectionString));
            
            services.AddScoped<IConversationStore, SqliteConversationStore>();
        }
        else
        {
            // InMemory (default)
            services.AddSingleton<IConversationStore, InMemoryConversationStore>();
        }
        
        // Rate limiter
        services.AddSingleton<IRateLimiter, SlidingWindowRateLimiter>();
        
        // Tool router
        services.AddSingleton<IToolRouter, ToolRouter>();
        
        // Prompt builder
        services.AddSingleton<IPromptBuilder, PromptBuilder>();
        
        // Chat service
        services.AddScoped<IChatService, ChatService>();
        
        return services;
    }
}
