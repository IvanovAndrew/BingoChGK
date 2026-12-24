using Bingo.Domain;

namespace Bingo.Application.Services;

public interface IUserService
{
    Task EnsureUserExists(UserId userId, CancellationToken cancellationToken);
}