using Bingo.Domain;

namespace Bingo.Application;

public interface IBingoActiveMessageRepository
{
    Task<(int?, MessageAction)> GetLastMessageIdAsync(UserId userId, CancellationToken cancellationToken);
    Task SaveLastMessageIdAsync(UserId userId, int messageId, MessageAction action, CancellationToken cancellationToken);
    Task<(int?, MessageAction messageAction)> RemoveLastMessageIdAsync(UserId userId, CancellationToken cancellationToken);
}