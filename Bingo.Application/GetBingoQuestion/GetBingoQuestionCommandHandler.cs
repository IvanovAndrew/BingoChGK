using Bingo.Application.FetchNewQuestions;
using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.GetBingoQuestion;

public class GetBingoQuestionCommandHandler(
    IBingoService bingoService,
    IQuestionTrainingRepository questionTrainingRepository,
    IDomainRandomizer domainRandomizer,
    IUnitOfWork unitOfWork,
    IMediator mediator,
    ILogger<GetBingoQuestionCommandHandler> logger)
    : IRequestHandler<GetBingoQuestionCommand>
{
    public async Task Handle(GetBingoQuestionCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation($"Started {command}");
        
        var bingo = await bingoService.GetBingoById(command.BingoId, cancellationToken);
        
        logger.LogInformation($"{bingo.Questions.Count} questions loaded");

        if (!bingo.Questions.Any())
        {
            await HandleEmptyQuestionsAsync(command, cancellationToken);
            return;
        }
        
        var candidates = new QuestionCandidates(bingo.Questions);

        var trainingSession = GetOrCreateSession(command.ChatId, candidates, command.Today, command.BingoId);

        logger.LogInformation("Choosing a question...");
        var question = trainingSession.SelectNextQuestion(domainRandomizer);
        logger.LogInformation($"A question {question} is chosen");

        questionTrainingRepository.SaveQuestionTrainingSession(trainingSession, command.BingoId);
        await unitOfWork.CommitAsync(cancellationToken);
        return;

        QuestionTrainingSession GetOrCreateSession(UserId chatId, QuestionCandidates candidates, DateOnly today, BingoId bingoId)
        {
            var session = questionTrainingRepository.GetQuestionTrainingSession(chatId, bingoId);
            return session?? QuestionTrainingSession.Create(chatId, candidates, today, TrainingContext.Bingo(bingoId));
        }
    }

    private async Task HandleEmptyQuestionsAsync(GetBingoQuestionCommand command, CancellationToken ct)
    {
        if (command.RetryIfNoQuestions)
        {
            logger.LogWarning("No questions for Bingo {BingoId}. Fetching new ones...", command.BingoId);
            await mediator.Send(new FetchNewQuestionsCommand(){BingoId = command.BingoId}, ct);
            await mediator.Send(command with { RetryIfNoQuestions = false }, ct);
            return;
        }

        await mediator.Publish(new NoBingoQuestionsEvent(){ChatId = command.ChatId, BingoId = command.BingoId}, ct);
    }
}