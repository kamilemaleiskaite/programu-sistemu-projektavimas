using Microsoft.EntityFrameworkCore;
using TeamChat.Contexts.Messaging.Domain;
using TeamChat.Contexts.Identity.Domain;

namespace TeamChat.Infrastructure.Persistence;

internal sealed class ConversationRepository(TeamChatDbContext db) : IConversationRepository
{
    public async Task<IReadOnlyList<Conversation>> ListAsync(CancellationToken cancellationToken) =>
        await db.Conversations.AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);

    public Task<Conversation?> GetAsync(long id, CancellationToken cancellationToken) =>
        db.Conversations.AsNoTracking().SingleOrDefaultAsync(c => c.Id == id, cancellationToken);

    public Task<Conversation?> GetForUpdateAsync(long id, CancellationToken cancellationToken) =>
        db.Conversations
            .FromSql($"SELECT * FROM conversation WHERE id = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
}

internal sealed class MessageRepository(TeamChatDbContext db) : IMessageRepository
{
    public Task<Message?> FindByClientMessageIdAsync(long conversationId, Guid clientMessageId, CancellationToken cancellationToken) =>
        db.Messages.SingleOrDefaultAsync(
            m => m.ConversationId == conversationId && m.ClientMessageId == clientMessageId, cancellationToken);

    public void Add(Message message) => db.Messages.Add(message);

    public async Task<IReadOnlyList<Message>> ListBeforeAsync(long conversationId, long? beforeSeq, int limit, CancellationToken cancellationToken) =>
        await db.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId && (beforeSeq == null || m.Seq < beforeSeq))
            .OrderByDescending(m => m.Seq)
            .Take(limit)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<Message>> ListAfterAsync(long conversationId, long afterSeq, int limit, CancellationToken cancellationToken) =>
        await db.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId && m.Seq > afterSeq)
            .OrderBy(m => m.Seq)
            .Take(limit)
            .ToListAsync(cancellationToken);
}

internal sealed class EfUnitOfWork(TeamChatDbContext db) : IUnitOfWork, IIdentityUnitOfWork
{
    public async Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> work, CancellationToken cancellationToken)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var result = await work(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }
}

internal sealed class UserRepository(TeamChatDbContext db) : IUserRepository
{
    public Task<User?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken) =>
        db.Users.SingleOrDefaultAsync(
            u => u.Id == id,
            cancellationToken);

    public Task<User?> FindByNormalizedEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken) =>
        db.Users.SingleOrDefaultAsync(
            u => u.NormalizedEmail == normalizedEmail,
            cancellationToken);

    public void Add(User user) =>
        db.Users.Add(user);
}

internal sealed class VerificationCodeRepository(TeamChatDbContext db)
    : IVerificationCodeRepository
{
    public Task<VerificationCode?> FindLatestAsync(
        Guid userId,
        VerificationCodePurpose purpose,
        CancellationToken cancellationToken) =>
        db.VerificationCodes
            .Where(v => v.UserId == userId && v.Purpose == purpose)
            .OrderByDescending(v => v.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(VerificationCode verificationCode) =>
        db.VerificationCodes.Add(verificationCode);
}