using Bingo.Application;
using Bingo.Domain;
using Bingo.Infrastructure.Database;

namespace Bingo.Infrastructure;

public class UserRepository(Supabase.Client db, IUnitOfWork unitOfWork) : IUserRepository
{
    public async Task<List<User>> GetActiveUsers(CancellationToken cancellationToken = default)
    {
        var modeledResponse =  await db.From<SubscriberDb>()
            .Where(q => q.IsActive == true)
            .Get(cancellationToken);

        return modeledResponse.Models.Select(UserMapper.ToDomain).ToList();
    }

    public async Task CreateUser(User user, CancellationToken cancellationToken = default)
    {
        await db.From<SubscriberDb>().Insert(UserMapper.FromDomain(user), cancellationToken: cancellationToken);
        unitOfWork.Register(user);
    }

    public async Task<User?> GetUserById(UserId chatId, CancellationToken ct = default)
    {
        var subscriber = await db.From<SubscriberDb>().Where(s => s.Id == chatId.Value).Get(ct);

        return subscriber.Model != null? (User?) UserMapper.ToDomain(subscriber.Model) : null;
    }

    public async Task Update(User user, CancellationToken cancellationToken = default)
    {
        await db.From<SubscriberDb>().Update(UserMapper.FromDomain(user), cancellationToken: cancellationToken);
        unitOfWork.Register(user);
    }
}