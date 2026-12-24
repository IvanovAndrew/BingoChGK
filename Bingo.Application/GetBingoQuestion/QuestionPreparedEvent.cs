using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.GetBingoQuestion;

public class SendBingoQuestionToTelegramHandler(
    IChatUI chatUi,
    IQuestionService questionService,
    IUserRepository userRepository,
    ILogger<SendBingoQuestionToTelegramHandler> logger)
    : INotificationHandler<QuestionChosenDomainEvent>
{
    public async Task Handle(
        QuestionChosenDomainEvent notification,
        CancellationToken cancellationToken)
    {
        logger.LogInformation($"{nameof(SendBingoQuestionToTelegramHandler)} invoked {notification}");
        
        var question = await questionService.GetQuestion(notification.QuestionId, cancellationToken);
        
        var user = await userRepository.GetUserById(notification.UserId, cancellationToken);
        
        var formattedQuestion = QuestionFormatter.FormatQuestion(question);
        
        logger.LogInformation(formattedQuestion.ToString());
        
        var context = notification.Context;
    
        await chatUi.Send(notification.UserId,
            Screen.ShowQuestion(formattedQuestion, formattedQuestion.Photos, user?.CanRemoveQuestion?? false, context.BingoId,
                question.GotQuestionId, context.AdditionalMaterialType), cancellationToken);

        logger.LogInformation("Sent question {QuestionId}", notification.QuestionId);
    }
}