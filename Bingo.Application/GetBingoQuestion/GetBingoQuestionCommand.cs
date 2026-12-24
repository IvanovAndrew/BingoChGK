using Bingo.Domain;
using MediatR;

namespace Bingo.Application.GetBingoQuestion;

public record GetBingoQuestionCommand : IRequest
{
    public BingoId BingoId { get; init; }
    public UserId ChatId { get; init; }
    public bool RetryIfNoQuestions { get; init; } = true;
    public DateOnly Today { get; init; }
}