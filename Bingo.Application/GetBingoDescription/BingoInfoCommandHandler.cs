using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.GetBingoDescription;

public class GetBingoDescriptionCommandHandler(
    IBingoLookupService bingoLookupService,
    IUserRepository userRepository,
    IChatUI chatUi,
    ILogger<GetBingoDescriptionCommandHandler> logger)
    : IRequestHandler<GetBingoDescriptionCommand>
{
    public async Task Handle(GetBingoDescriptionCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation($"Started {nameof(GetBingoDescriptionCommandHandler)} {command}");
        var lookupResult = await bingoLookupService.LookupAsync(command.BingoId, command.Text, cancellationToken);
        
        logger.LogInformation($"{nameof(GetBingoDescriptionCommandHandler)} Lookup result {lookupResult}");

        if (lookupResult.NotFound)
        {
            var user = await userRepository.GetUserById(command.ChatId, cancellationToken);
            var canAddBingo = user?.CanAddBingo ?? false;
            
            logger.LogInformation($"{nameof(GetBingoDescriptionCommandHandler)} User {user} can add bingo {canAddBingo}");

            var text = command.Text ?? string.Empty;
            var suggestions = text.Length is > 0 and <= 100
                ? await bingoLookupService.Suggest(text, cancellationToken)
                : [];
            var screen = text.Length > 100
                ? Screen.Retry("Bingo is too long. Enter your bingo again")
                : suggestions.Count > 0 ? Screen.DidYouMean(suggestions, text, canAddBingo)
                : canAddBingo ? Screen.AddBingo(text) : Screen.BingoNotFound(text);
            
            logger.LogInformation($"{nameof(GetBingoDescriptionCommandHandler)} Screen is {screen.Text}");

            await chatUi.Send(command.ChatId, screen, cancellationToken: cancellationToken);
            return;
        }

        if (lookupResult.Bingo!.InstantViewUrl is { } url)
        {
            await chatUi.Send(command.ChatId, Screen.DescriptionFound(url, lookupResult.Bingo.BingoId), cancellationToken: cancellationToken);
        }
        else
        {
            await chatUi.Send(command.ChatId,
                Screen.NoDescription($"There is no description for {lookupResult.Bingo.Word}", lookupResult.Bingo.BingoId),
                cancellationToken: cancellationToken);
        }
        
        logger.LogInformation($"Finished {nameof(GetBingoDescriptionCommandHandler)} {command}");
    }
}