using Bingo.Application;
using Bingo.Domain;
using Bingo.Infrastructure.Database;

namespace Bingo.Infrastructure;

public class BingoTrainingRepository(Supabase.Client client) : IBingoTrainingRepository
{
    public async Task<BingoTrainingSession?> GetBingoSessionById(UserId chatId, CancellationToken cancellationToken)
    {
        var user = await client.From<SubscriberDb>().Where(c => c.Id == chatId.Value).Get(cancellationToken);
        if (user.Model == null)
            return null;
        
        var dbResponse = await client.From<SessionHistoryDb>().Where(c => c.SubscriberId == chatId.Value).Get(cancellationToken);

        if (dbResponse.Model == null)
            return null;
        
        return new BingoTrainingSession(UserMapper.ToDomain(user.Model), TrainingHistoryFactory.CreateBingoHistory(dbResponse.Models.ToDictionary(c => new BingoId(c.BingoId), c => DateOnly.FromDateTime(c.LastShownDate))));
    }

    public async Task SaveBingoSession(BingoTrainingSession session, DateOnly now, CancellationToken cancellationToken)
    {
        var lastShownBingos = session.History.LastShown(now);

        await 
            client
                .From<SessionHistoryDb>()
                .Upsert(
                    lastShownBingos.Select(x => new SessionHistoryDb()
                        { BingoId = x.Id, LastShownDate = now.ToDateTime(TimeOnly.MinValue), SubscriberId = session.User.Id }).ToList(), 
                    cancellationToken: cancellationToken);
    }

    public async Task DeleteOldSessions(DateOnly earlierThan, CancellationToken cancellationToken)
    {
        var dt = earlierThan.ToDateTime(TimeOnly.MinValue);
        await client.From<SessionHistoryDb>().Where(c => c.LastShownDate < dt).Delete(cancellationToken: cancellationToken);
    }
}

