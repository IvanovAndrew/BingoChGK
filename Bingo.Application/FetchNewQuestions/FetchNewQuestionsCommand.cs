using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.FetchNewQuestions;

public record FetchNewQuestionsCommand : IRequest
{
    public BingoId BingoId { get; init; }
}

public class FetchNewQuestionsCommandHandler(INewQuestionFinder newQuestionFinder, IBingoService bingoService, IQuestionService questionService, BingoQuestionService bingoQuestionService, IUnitOfWork unitOfWork, ILogger<FetchNewQuestionsCommandHandler> logger) : IRequestHandler<FetchNewQuestionsCommand>
{
    public async Task Handle(FetchNewQuestionsCommand request, CancellationToken cancellationToken)
    {
        logger.LogInformation("Fetching new questions for bingo ID: {BingoId}", request.BingoId);

        var bingo = await bingoService.GetBingoById(request.BingoId, cancellationToken);
        if (bingo == null)
        {
            logger.LogWarning("Bingo with ID {BingoId} not found", request.BingoId);
            return;
        }

        var existingQuestions = await questionService.GetQuestions(bingo.BingoId, cancellationToken);
        var latestDate = existingQuestions.Any()
            ? existingQuestions.Max(q => q.PublicationDate)
            : DateOnly.MinValue;

        logger.LogInformation("Latest known question publication date for bingo {BingoId} is {Date}", bingo.BingoId, latestDate);
        
        var newQuestions = await newQuestionFinder.FindNewQuestions(bingo, latestDate, cancellationToken);

        newQuestions = newQuestions.Where(q => !bingo.Questions.Contains(q.GotQuestionId)).ToList();
        logger.LogInformation("{Count} new question(s) found for bingo {BingoId}", newQuestions.Count, bingo.Id);

        if (newQuestions.Count > 0)
        {
            logger.LogInformation("Attaching {Count} new questions to {BingoId}", newQuestions.Count, bingo.Id);
            bingo.AttachQuestions(newQuestions.Select(q => q.GotQuestionId).ToList());
            logger.LogInformation("New questions has been attached to {BingoId}", bingo.Id);
            
            unitOfWork.Register(bingo);
            await unitOfWork.CommitAsync(cancellationToken);
            
            logger.LogInformation("New questions inserted for bingo {BingoId}", bingo.Id);
            // move to handler
            bingoQuestionService.Invalidate(bingo.BingoId);
        }

        logger.LogInformation("Finished fetching new questions for bingo {BingoId}", bingo.Id);
    }
}