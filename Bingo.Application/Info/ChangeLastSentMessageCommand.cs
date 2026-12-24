using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.Info;

public record ChangeLastSentMessageCommand : IRequest
{
    public UserId ChatId { get; init; }
}

public class DoNothingCommandHandler(IChatUI chatUi, ILogger<DoNothingCommandHandler> logger) : IRequestHandler<ChangeLastSentMessageCommand>
{
    public async Task Handle(ChangeLastSentMessageCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation($"{nameof(DoNothingCommandHandler)} started");
        
        await chatUi.Finish(request.ChatId, cancellationToken);
        
        logger.LogInformation($"{nameof(DoNothingCommandHandler)} finished");
    }
}