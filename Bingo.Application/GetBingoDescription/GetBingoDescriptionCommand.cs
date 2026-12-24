using Bingo.Domain;
using MediatR;

namespace Bingo.Application.GetBingoDescription;

public record GetBingoDescriptionCommand : IRequest
{
    public UserId ChatId { get; init; }
    public BingoId? BingoId { get; init; }
    public string? Text { get; init; }
}