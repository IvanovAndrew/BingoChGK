using Bingo.Domain;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace Bingo.Infrastructure;

public class QuestionsCacheDecorator(IQuestionSearcher searcher, ILogger logger) : IQuestionSearcher
{
    public async Task<IReadOnlyList<Question>> GetQuestions(SearchParameters parameters, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"search:{parameters}";
        if (Cache.Instance.TryGetValue(cacheKey, out IReadOnlyList<Question>? questions) && questions!.Count > 0)
        {
            logger.LogInformation("Cache contains {Count} questions for {Word}", questions.Count, parameters.SearchQuery);
            return questions;
        }

        logger.LogInformation("Cache miss for word {Word}", parameters.SearchQuery);
        questions = await searcher.GetQuestions(parameters, cancellationToken);
        Cache.Instance.Set(cacheKey, questions, TimeSpan.FromMinutes(15));
        return questions;
    }

    public async Task<IReadOnlyList<Question>> GetQuestions(IReadOnlyList<QuestionId> ids, CancellationToken cancellationToken = default)
    {
        var result = new List<Question>();
        foreach (var id in ids)
        {
            if (await GetQuestionById(id, cancellationToken) is { } question)
            {
                result.Add(question);
            }
        }

        return result;
    }

    public async Task<Question?> GetQuestionById(QuestionId questionId, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"Q{questionId.Id}";
        if (Cache.Instance.TryGetValue(cacheKey, out Question? cached))
        {
            return cached;
        }

        var question = await searcher.GetQuestionById(questionId, cancellationToken);
        if (question != null)
        {
            Cache.Instance.Set(cacheKey, question);
        }

        return question;
    }
}
