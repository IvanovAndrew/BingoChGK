using Bingo.Application.Services;
using Bingo.Domain;
using Microsoft.Extensions.Logging;

namespace Bingo.Application;

public class NewQuestionFinder(
    IQuestionService questionService,
    IBingoRepository bingoRepository,
    ILogger<NewQuestionFinder> logger)
    : INewQuestionFinder
{
    public async Task<List<Question>> FindNewQuestions(Domain.Bingo bingo, DateOnly latestDate, CancellationToken cancellationToken)
    {
        var newQuestions = new List<Question>();

        var mainQuestions = await questionService.SearchQuestions(bingo.EffectiveQuery, latestDate, cancellationToken);
        newQuestions.AddRange(mainQuestions);

        var synonyms = await bingoRepository.GetBingoSynonyms(bingo.BingoId, cancellationToken);
        foreach (var synonym in synonyms)
        {
            var synonymQuestions = await questionService.SearchQuestions(synonym.EffectiveQuery, latestDate, cancellationToken);
            newQuestions.AddRange(synonymQuestions);
        }

        return MergeQuestions(newQuestions);
    }

    private List<Question> MergeQuestions(List<Question> questions)
    {
        var dict = new Dictionary<QuestionId, Question>();
        foreach (var q in questions)
        {
            dict.TryAdd(q.GotQuestionId, q);
        }

        return dict.Values.ToList();
    }
}