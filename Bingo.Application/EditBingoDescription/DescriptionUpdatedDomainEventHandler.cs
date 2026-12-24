using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.EditBingoDescription;

public class DescriptionUpdatedDomainEventHandler(IChatUI chatUi, ILogger<DescriptionUpdatedDomainEventHandler> logger) : INotificationHandler<DescriptionUpdatedDomainEvent>
{
    public async Task Handle(DescriptionUpdatedDomainEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation($"{nameof(DescriptionUpdatedDomainEventHandler)} {notification}");
        
        await chatUi.Send(notification.UpdatedBy, Screen.DescriptionUpdated($"Bingo \"{notification.Bingo}\" has been updated", notification.BingoId),
            cancellationToken: cancellationToken);
    }
}