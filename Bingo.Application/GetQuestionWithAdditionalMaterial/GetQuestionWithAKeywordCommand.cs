using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;

namespace Bingo.Application.GetQuestionWithAdditionalMaterial;

public record GetQuestionWithAKeywordCommand : IRequest
{
    public UserId ChatId { get; init; }
    public string Keyword { get; init; }
    public DateOnly Today { get; init; }
}

public class GetQuestionWithASmallChangeInTheTextCommandHandler(IQuestionTrainingRepository questionTrainingRepository, IQuestionService questionService, IDomainRandomizer domainRandomizer, IUnitOfWork unitOfWork) : IRequestHandler<GetQuestionWithAKeywordCommand>
{
    public async Task Handle(GetQuestionWithAKeywordCommand request, CancellationToken cancellationToken)
    {
        var context = TrainingContext.Keywords();
        var trainingSession = questionTrainingRepository.GetQuestionWithKeyword(request.ChatId, request.Keyword);
        if (trainingSession is null)
        {
            var questions = await questionService.GetQuestionsWithKeywords(request.Keyword, request.Today, cancellationToken);
            
            trainingSession = QuestionTrainingSession.Create(request.ChatId, new QuestionCandidates(questions.Select(q => q.GotQuestionId)), request.Today, context);
            questionTrainingRepository.SaveQuestionWithKeyword(trainingSession, request.Keyword);
        }
        
        var result = trainingSession.SelectNextQuestion(domainRandomizer);

        questionTrainingRepository.SaveQuestionWithKeyword(trainingSession, request.Keyword);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}