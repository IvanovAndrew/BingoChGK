using Bingo.Application;
using Bingo.Application.Services;
using Bingo.Application.Services;
using Bingo.Domain;
using Microsoft.Extensions.Logging;

namespace Bingo.Infrastructure;

public class UserService(IUserRepository userRepository, IUnitOfWork unitOfWork, ILogger<UserService> logger) : IUserService
{
    public async Task EnsureUserExists(UserId userId, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetUserById(userId, cancellationToken);
        if (user == null)
        {
            logger.LogInformation($"New user with id {userId}");
            
            user = User.CreateNew(userId, false, false);
            await userRepository.CreateUser(user, cancellationToken);

            await unitOfWork.CommitAsync(cancellationToken);

            logger.LogInformation($"New user with id {userId} has been created");
        }
    }
}