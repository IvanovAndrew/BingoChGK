using Bingo.Application.RandomBingoDescription;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.SendRandomBingoToActiveSubscribers;

public class SendRandomBingoToActiveSubscribersHandler(
    IMediator mediator,
    IUserRepository userRepository,
    ILogger<SendRandomBingoToActiveSubscribersHandler> logger)
    : IRequestHandler<SendRandomBingoToActiveSubscribersCommand>
{
    public async Task Handle(SendRandomBingoToActiveSubscribersCommand command, CancellationToken cancellationToken)
    {
        var activeUsers = await userRepository.GetActiveUsers(cancellationToken);
        
        logger.LogInformation($"{nameof(SendRandomBingoToActiveSubscribersHandler)}: ({string.Join(", ", activeUsers.Select(u => u.Id))})");

        foreach (var user in activeUsers)
        {
            await mediator.Send(new RandomBingoInfoCommand() { ChatId = user.UserId, Today = command.Today}, cancellationToken);
        }
        
        logger.LogInformation($"{nameof(SendRandomBingoToActiveSubscribersHandler)}: ({string.Join(", ", activeUsers.Select(u => u.Id))})");
    }
}