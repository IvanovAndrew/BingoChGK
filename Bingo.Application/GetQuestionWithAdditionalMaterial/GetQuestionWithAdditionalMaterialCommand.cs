using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;

namespace Bingo.Application.GetQuestionWithAdditionalMaterial;

public record GetQuestionWithAdditionalMaterialCommand : IRequest
{
    public UserId ChatId { get; init; }
    public AdditionalMaterialType AdditionalMaterialType { get; init; } = AdditionalMaterialType.Any;
    public DateOnly Today { get; init; }
}

public class GetQuestionWithAdditionalMaterialCommandHandler(IQuestionService questionService, IQuestionTrainingRepository questionTrainingRepository, IDomainRandomizer domainRandomizer, IUnitOfWork unitOfWork) : IRequestHandler<GetQuestionWithAdditionalMaterialCommand>
{
    public async Task Handle(GetQuestionWithAdditionalMaterialCommand request, CancellationToken cancellationToken)
    {
        var context = TrainingContext.AdditionalMaterial(request.AdditionalMaterialType);
        var trainingSession = questionTrainingRepository.GetQuestionTrainingSession(request.ChatId, request.AdditionalMaterialType);
        if (trainingSession is null)
        {
            var questions = await questionService.GetLastQuestionsWithAdditionalMaterial(request.AdditionalMaterialType, cancellationToken: cancellationToken);
            
            trainingSession = QuestionTrainingSession.Create(request.ChatId, new QuestionCandidates(questions.Select(q => q.GotQuestionId)), request.Today, context);
            questionTrainingRepository.SaveQuestionTrainingSession(trainingSession, request.AdditionalMaterialType);
        }
        
        var result = trainingSession.SelectNextQuestion(domainRandomizer);

        questionTrainingRepository.SaveQuestionTrainingSession(trainingSession, request.AdditionalMaterialType);
        await unitOfWork.CommitAsync(cancellationToken);
    }
}