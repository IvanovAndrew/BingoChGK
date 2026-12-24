using MediatR;

namespace Bingo.Application.SendRandomBingoToActiveSubscribers;

public record SendRandomBingoToActiveSubscribersCommand : IRequest
{
    public DateOnly Today { get; init; }
}