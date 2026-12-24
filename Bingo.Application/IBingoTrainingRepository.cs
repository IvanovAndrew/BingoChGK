using Bingo.Domain;

namespace Bingo.Application;

public interface IBingoTrainingRepository
{
    Task<BingoTrainingSession?> GetBingoSessionById(UserId chatId, CancellationToken cancellationToken);
    Task SaveBingoSession(BingoTrainingSession session, DateOnly now, CancellationToken cancellationToken);
    Task DeleteOldSessions(DateOnly earlierThan, CancellationToken cancellationToken);
}