using Bingo.Domain;
using MediatR;

namespace Bingo.Application.AddBingo;

public class AddBingoCommand : IRequest
{
    public UserId ChatId { get; init; }
    public string Text { get; init; }
}