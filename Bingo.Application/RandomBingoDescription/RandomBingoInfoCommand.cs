using Bingo.Domain;
using MediatR;

namespace Bingo.Application.RandomBingoDescription;

public record RandomBingoInfoCommand : IRequest
{
    public UserId ChatId { get; init; }
    public DateOnly Today { get; init; }
}