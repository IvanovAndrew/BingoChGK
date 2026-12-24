using Bingo.Application.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.DeleteQuestion;

public class RemoveQuestionCommandHandler(
    IBingoService bingoService,
    IUnitOfWork unitOfWork,
    ILogger<RemoveQuestionCommandHandler> logger)
    : IRequestHandler<RemoveQuestionCommand>
{
    private readonly ILogger _logger = logger;

    public async Task Handle(RemoveQuestionCommand command, CancellationToken cancellationToken)
    {
        _logger.LogInformation($"Started {command}");
        
        var bingo = await bingoService.GetBingoById(command.BingoID, cancellationToken);
        
        bool deleted = bingo.RemoveQuestion(command.QuestionID, command.ChatId);

        if (deleted)
        {
            unitOfWork.Register(bingo);
            await unitOfWork.CommitAsync(cancellationToken);
            
            _logger.LogInformation("Question {QuestionId} removed from Bingo {BingoId}", command.QuestionID, command.BingoID);
        }
        else
        {
            _logger.LogWarning("Question {QuestionId} not found in Bingo {BingoId}.", command.QuestionID, command.BingoID);
        }
    }
}