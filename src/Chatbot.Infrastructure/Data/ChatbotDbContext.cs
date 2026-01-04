// ============================================================================
// ChatbotDbContext.cs
// SQLite için Entity Framework Core DbContext
// ============================================================================

using Chatbot.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Chatbot.Infrastructure.Data;

/// <summary>
/// Chatbot veritabanı context'i
/// SQLite ile kalıcı veri saklama
/// </summary>
public class ChatbotDbContext : DbContext
{
    public ChatbotDbContext(DbContextOptions<ChatbotDbContext> options) : base(options)
    {
    }
    
    /// <summary>Sohbet oturumları tablosu</summary>
    public DbSet<ChatSession> Sessions { get; set; }
    
    /// <summary>Sohbet mesajları tablosu</summary>
    public DbSet<ChatMessage> Messages { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // ChatSession konfigürasyonu
        modelBuilder.Entity<ChatSession>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.LastActivityAt).IsRequired();
            entity.Property(e => e.UserId).HasMaxLength(100);
            entity.Property(e => e.Title).HasMaxLength(500);
            
            // Mesajlar ilişkisi
            entity.HasMany(e => e.Messages)
                  .WithOne()
                  .HasForeignKey(m => m.SessionId)
                  .OnDelete(DeleteBehavior.Cascade);
            
            // Index
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.LastActivityAt);
        });
        
        // ChatMessage konfigürasyonu
        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Role).IsRequired();
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.ToolName).HasMaxLength(100);
            entity.Property(e => e.ToolCallId).HasMaxLength(100);
            
            // Index
            entity.HasIndex(e => e.SessionId);
            entity.HasIndex(e => e.CreatedAt);
        });
    }
}
