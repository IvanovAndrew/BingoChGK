namespace Bingo.Domain;

public interface IUserRepository
{
    Task<List<User>> GetActiveUsers(CancellationToken cancellationToken = default);
    Task CreateUser(User user, CancellationToken cancellationToken = default);
    Task<User?> GetUserById(UserId chatId, CancellationToken cancellationToken = default);
    Task Update(User user, CancellationToken cancellationToken = default);
}