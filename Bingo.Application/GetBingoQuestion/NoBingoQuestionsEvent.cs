using Bingo.Domain;
using MediatR;

namespace Bingo.Application.GetBingoQuestion;

public record NoBingoQuestionsEvent : INotification
{
    public UserId ChatId { get; init; }
    public BingoId BingoId { get; init; }
}

public class NoBingoQuestionsEventHandler(IChatUI chatUi) : INotificationHandler<NoBingoQuestionsEvent>
{
    public async Task Handle(NoBingoQuestionsEvent notification, CancellationToken cancellationToken)
    {
        await chatUi.Send(notification.ChatId, Screen.QuestionsNotFound(), cancellationToken);
    }
}