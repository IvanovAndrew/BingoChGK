using Bingo.Domain;
using MediatR;

namespace Bingo.Application;

public class AllQuestionsHaveBeenAskedDomainEventHandler(IChatUI chatUi) : INotificationHandler<AllQuestionsHaveBeenAskedDomainEvent>
{
    public async Task Handle(AllQuestionsHaveBeenAskedDomainEvent notification, CancellationToken cancellationToken)
    {
        if (notification.Context.BingoId is { } bingoId)
        {
            await chatUi.Send(notification.UserId, Screen.AllQuestionsHaveBeenAsked(bingoId), cancellationToken);
        }
    }
}