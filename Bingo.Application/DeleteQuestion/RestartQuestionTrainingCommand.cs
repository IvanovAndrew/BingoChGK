using Bingo.Application.GetBingoQuestion;
using Bingo.Domain;
using MediatR;

namespace Bingo.Application.DeleteQuestion;

public record RestartQuestionTrainingCommand : IRequest
{
    public BingoId BingoID { get; init; }
    public UserId ChatId { get; init; }
}

public class RestartQuestionTrainingCommandHandler(IQuestionTrainingRepository repository, IMediator mediator) : IRequestHandler<RestartQuestionTrainingCommand>
{
    public async Task Handle(RestartQuestionTrainingCommand request, CancellationToken cancellationToken)
    {
        var trainingSession = repository.GetQuestionTrainingSession(request.ChatId, request.BingoID);
        
        if (trainingSession == null)
            return;
        
        trainingSession.ResetProgress();

        await mediator.Send(new GetBingoQuestionCommand() { ChatId = request.ChatId, BingoId = request.BingoID }, cancellationToken);
    }
}