using Bingo.Domain;
using MediatR;

namespace Bingo.Application.GetBingoQuestion;

public record QuestionLoadingStartedEvent : INotification
{
    public UserId ChatId { get; init; }
}

public class QuestionLoadingStartedEventHandler(IChatUI chatUi) : INotificationHandler<QuestionLoadingStartedEvent>
{
    public async Task Handle(QuestionLoadingStartedEvent notification, CancellationToken cancellationToken)
    {
        await chatUi.Send(notification.ChatId, Screen.LoadingQuestions(), cancellationToken:cancellationToken);
    }
}