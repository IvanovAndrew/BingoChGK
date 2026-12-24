using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.DeleteQuestion;

public class QuestionRemovedDomainEventHandler(IChatUI chatUi) : INotificationHandler<QuestionRemovedDomainEvent>
{
    public async Task Handle(QuestionRemovedDomainEvent notification, CancellationToken cancellationToken)
    {
        await chatUi.Send(notification.DeletedBy, Screen.QuestionDeleted("The question has been deleted. Continue?", notification.BingoId), cancellationToken: cancellationToken);
    }
}

public class QuestionRemovedDomainEventDBHandler(IQuestionRepository questionRepository, ILogger<QuestionRemovedDomainEventDBHandler> logger)
    : INotificationHandler<QuestionRemovedDomainEvent>
{
    public async Task Handle(QuestionRemovedDomainEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Handling QuestionRemovedDomainEvent: Question {QuestionId} removed from Bingo {BingoId} by {DeletedBy}",
            notification.QuestionId,
            notification.BingoId,
            notification.DeletedBy);

        bool deleted = await questionRepository.DeleteQuestionFromBingo(
            notification.QuestionId,
            notification.BingoId);

        if (deleted)
        {
            logger.LogInformation(
                "Question {QuestionId} successfully deleted from DB for Bingo {BingoId}",
                notification.QuestionId,
                notification.BingoId);
        }
        else
        {
            logger.LogWarning(
                "Question {QuestionId} was not found in DB for Bingo {BingoId}",
                notification.QuestionId,
                notification.BingoId);
        }
    }
}