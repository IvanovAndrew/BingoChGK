using Bingo.Application;
using Bingo.Domain;
using Bingo.Infrastructure.Database;

namespace Bingo.Infrastructure;

public class BingoActiveMessageRepository(Supabase.Client client) : IBingoActiveMessageRepository
{
    public async Task<(int?, MessageAction)> GetLastMessageIdAsync(UserId userId, CancellationToken cancellationToken)
    {
        var dbResult = await client.From<SubscribersLastMessagesDb>().Where(c => c.SubscriberId == userId.Value).Get(cancellationToken);

        return Map(dbResult.Model);
    }

    public async Task SaveLastMessageIdAsync(UserId userId, int messageId, MessageAction action, CancellationToken cancellationToken)
    {
        await client.From<SubscribersLastMessagesDb>().Upsert(new SubscribersLastMessagesDb(){SubscriberId = userId.Value, MessageId = messageId, LastAction = action.ToString(), SendAt = DateTime.UtcNow}, cancellationToken: cancellationToken);
    }

    public async Task<(int?, MessageAction messageAction)> RemoveLastMessageIdAsync(UserId userId, CancellationToken cancellationToken)
    {
        var dbResult = await client.From<SubscribersLastMessagesDb>().Delete(new SubscribersLastMessagesDb(){SubscriberId = userId.Value}, cancellationToken: cancellationToken);

        return Map(dbResult.Model);
    }

    private (int?, MessageAction messageAction) Map(SubscribersLastMessagesDb? model)
    {
        if (model != null)
        {
            var action = Enum.TryParse<MessageAction>(model.LastAction, out var parsedAction) 
                ? parsedAction 
                : MessageAction.None;
            return new ValueTuple<int?, MessageAction>(model.MessageId, action);
        }
        
        return (null, MessageAction.None);
    }
}