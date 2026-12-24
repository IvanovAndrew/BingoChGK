using Bingo.Application.GetBingoDescription;
using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.RandomBingoDescription;

public class RandomBingoInfoCommandHandler(
    IMediator mediator,
    IBingoService bingoService,
    IUserRepository userRepository,
    IBingoTrainingRepository bingoTrainingRepository,
    ILogger<RandomBingoInfoCommandHandler> logger)
    : IRequestHandler<RandomBingoInfoCommand>
{
    public async Task Handle(RandomBingoInfoCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation($"{nameof(RandomBingoInfoCommandHandler)} {command}");
        
        var bingos = await bingoService.GetAllBingos(cancellationToken);
        
        var userTrainingSession = await bingoTrainingRepository.GetBingoSessionById(command.ChatId, cancellationToken);
        if (userTrainingSession == null)
        {
            var user = await userRepository.GetUserById(command.ChatId, cancellationToken);
            userTrainingSession = new BingoTrainingSession(user, TrainingHistoryFactory.CreateBingoHistory());
        }
        
        var bingo = userTrainingSession.GetRandomBingo(bingos.Where(b => b.InstantViewUrl != null).ToList(), command.Today);
        await bingoTrainingRepository.SaveBingoSession(userTrainingSession, command.Today, cancellationToken);

        await mediator.Send(new GetBingoDescriptionCommand(){BingoId = bingo.BingoId, ChatId = command.ChatId}, cancellationToken);
    }
}