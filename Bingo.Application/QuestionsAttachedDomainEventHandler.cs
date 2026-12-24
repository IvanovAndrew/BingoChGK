using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application;

public class QuestionsAttachedDomainEventHandler(IQuestionRepository questionRepository, ILogger<QuestionsAttachedDomainEventHandler> logger) : INotificationHandler<QuestionsAttachedDomainEvent>
{
    public async Task Handle(QuestionsAttachedDomainEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation("Handling questions attached event for bingo {BingoId}. New questions: {QuestionIds}", notification.BingoId, string.Join(", ", notification.QuestionIds));
        
        await questionRepository.InsertQuestionsToBingo(notification.QuestionIds, notification.BingoId, cancellationToken);
    }
}