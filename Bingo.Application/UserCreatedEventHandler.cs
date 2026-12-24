using Bingo.Application.Info;
using Bingo.Domain;
using MediatR;

namespace Bingo.Application;

public class UserCreatedEventHandler(IMediator mediator) : INotificationHandler<UserCreatedDomainEvent>
{
    public async Task Handle(UserCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        await mediator.Send(new SendInfoCommand() { ChatId = notification.Id }, cancellationToken);
    }
}