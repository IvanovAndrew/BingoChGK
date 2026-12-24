using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application;

public record CleanOldTrainingsCommand : IRequest
{
    public DateOnly Today { get; init; }
}

public class CleanOldTrainingsCommandHandler(IBingoTrainingRepository bingoTrainingRepository, ILogger<CleanOldTrainingsCommandHandler> logger) : IRequestHandler<CleanOldTrainingsCommand>
{
    public async Task Handle(CleanOldTrainingsCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation($"Cleaning old trainings for {request.Today}");
        await bingoTrainingRepository.DeleteOldSessions(request.Today.AddDays(-14), cancellationToken);
    }
}