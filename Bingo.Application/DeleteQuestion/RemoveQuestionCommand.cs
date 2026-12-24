using Bingo.Domain;
using MediatR;

namespace Bingo.Application.DeleteQuestion;

public record RemoveQuestionCommand : IRequest
{
    public BingoId BingoID { get; init; }
    public QuestionId QuestionID { get; init; }
    public UserId ChatId { get; init; }
}