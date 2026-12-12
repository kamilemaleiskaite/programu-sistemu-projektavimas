using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Contexts.Identity.Domain;

namespace TeamChat.Infrastructure.Persistence;

/// <summary>
/// PostgreSQL mapping of the data model (design section 7). The schema is changed only through
/// the versioned migrations in the Migrations folder (MAIN-03).
/// </summary>
public sealed class TeamChatDbContext(DbContextOptions<TeamChatDbContext> options) : DbContext(options)
{
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<User> Users => Set<User>();

    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Conversation>(Configure);
        modelBuilder.Entity<Message>(Configure);
        modelBuilder.Entity<User>(Configure);
        modelBuilder.Entity<VerificationCode>(Configure);
    }

    private static void Configure(EntityTypeBuilder<Conversation> entity)
    {
        entity.ToTable("conversation");
        entity.HasKey(c => c.Id);
        entity.Property(c => c.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        entity.Property(c => c.Type).HasColumnName("type").HasConversion(EnumAsUpperText<ConversationType>()).HasMaxLength(16);
        entity.Property(c => c.Name).HasColumnName("name").HasMaxLength(50);
        entity.Property(c => c.Description).HasColumnName("description").HasMaxLength(500);
        entity.Property(c => c.LastSeq).HasColumnName("last_seq");
        entity.Property(c => c.CreatedAt).HasColumnName("created_at");

        entity.HasData(new
        {
            Id = Conversation.GeneralId,
            Type = ConversationType.Channel,
            Name = "general",
            Description = "Team-wide conversation",
            LastSeq = 0L,
            CreatedAt = new DateTimeOffset(2026, 11, 30, 0, 0, 0, TimeSpan.Zero)
        });
    }

    private static void Configure(EntityTypeBuilder<Message> entity)
    {
        entity.ToTable("message");
        entity.HasKey(m => m.Id);
        entity.Property(m => m.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        entity.Property(m => m.ConversationId).HasColumnName("conversation_id");
        entity.Property(m => m.SenderName).HasColumnName("sender_name").HasMaxLength(Message.MaxDisplayNameLength);
        entity.Property(m => m.ClientMessageId).HasColumnName("client_message_id");
        entity.Property(m => m.Seq).HasColumnName("seq");
        entity.Property(m => m.Type).HasColumnName("type").HasConversion(EnumAsUpperText<MessageType>()).HasMaxLength(16);
        entity.Property(m => m.Body).HasColumnName("body").HasMaxLength(Message.MaxBodyLength);
        entity.Property(m => m.CreatedAt).HasColumnName("created_at");

        entity.HasOne<Conversation>().WithMany().HasForeignKey(m => m.ConversationId);
        // (conversation_id, seq) defines the order (REL-04); client_message_id makes sending idempotent (REL-03).
        entity.HasIndex(m => new { m.ConversationId, m.Seq }).IsUnique();
        entity.HasIndex(m => new { m.ConversationId, m.ClientMessageId }).IsUnique();
    }
    
    private static void Configure(EntityTypeBuilder<User> entity)
    {
        entity.ToTable("user");
        entity.HasKey(u => u.Id);
        entity.Property(u => u.Id)
            .HasColumnName("id");
        entity.Property(u => u.Email)
            .HasColumnName("email")
            .HasMaxLength(254)
            .IsRequired();
        entity.Property(u => u.NormalizedEmail)
            .HasColumnName("normalized_email")
            .HasMaxLength(254)
            .IsRequired();
        entity.Property(u => u.PasswordHash)
            .HasColumnName("password_hash")
            .IsRequired();
        entity.Property(u => u.IsEmailVerified)
            .HasColumnName("is_email_verified");
        entity.Property(u => u.CreatedAt)
            .HasColumnName("created_at");
        entity.Property(u => u.UpdatedAt)
            .HasColumnName("updated_at");
        entity.HasIndex(u => u.NormalizedEmail)
            .IsUnique();
    }

    private static void Configure(EntityTypeBuilder<VerificationCode> entity)
    {
        entity.ToTable("verification_code");
        entity.HasKey(v => v.Id);
        entity.Property(v => v.Id)
            .HasColumnName("id");
        entity.Property(v => v.UserId)
            .HasColumnName("user_id");
        entity.Property(v => v.Purpose)
            .HasColumnName("purpose")
            .HasConversion<string>()
            .HasMaxLength(32);
        entity.Property(v => v.CodeHash)
            .HasColumnName("code_hash")
            .IsRequired();
        entity.Property(v => v.CreatedAt)
            .HasColumnName("created_at");
        entity.Property(v => v.ExpiresAt)
            .HasColumnName("expires_at");
        entity.Property(v => v.LastSentAt)
            .HasColumnName("last_sent_at");
        entity.Property(v => v.FailedAttempts)
            .HasColumnName("failed_attempts");
        entity.Property(v => v.UsedAt)
            .HasColumnName("used_at");
        entity.HasOne<User>()
            .WithMany()
            .HasForeignKey(v => v.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(v => new { v.UserId, v.Purpose });
    }
    private static Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<TEnum, string> EnumAsUpperText<TEnum>()
        where TEnum : struct, Enum =>
        new(value => value.ToString().ToUpperInvariant(), text => Enum.Parse<TEnum>(text, true));
}
