using Bingo.Domain;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.Services;

public interface IQuestionService
{
    Task<Question?> GetQuestion(QuestionId questionId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetQuestions(BingoId bingoId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> SearchQuestions(SearchQuery query, DateOnly? dateSince = null, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType additionalMaterialType, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetQuestionsWithKeywords(string keyword, DateOnly today, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetQuestionsWithAnagram(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<(Question Question, bool Split)>> GetLinkedQuestions(string first, string second, CancellationToken cancellationToken = default);
}

public class QuestionService(IQuestionSearcher questionSearcher, IQuestionRepository questionRepository, ILogger<QuestionService> logger) : IQuestionService
{
    public async Task<Question?> GetQuestion(QuestionId questionId, CancellationToken cancellationToken = default)
    {
        return await questionSearcher.GetQuestionById(questionId, cancellationToken);
    }
    
    public async Task<IReadOnlyList<Question>> GetQuestions(BingoId bingoId, CancellationToken cancellationToken = default)
    {
        var questionIds = await questionRepository.GetQuestions(bingoId, cancellationToken);
        logger.LogInformation($"questions {string.Join(", ", questionIds)}");

        return await questionSearcher.GetQuestions(questionIds, cancellationToken);
    }

    public async Task<IReadOnlyList<Question>> SearchQuestions(SearchQuery query, DateOnly? dateSince = null, CancellationToken cancellationToken = default)
    {
        return await questionSearcher.GetQuestions(
            new SearchParameters()
            {
                SearchQuery = query, 
                SearchInAnswers = true,
                SearchInComments = true,
                // MinValue means "nothing is known yet"; otherwise search strictly after the last known date
                StartPlayed = dateSince is { } date && date != DateOnly.MinValue ? date.AddDays(1) : null
            }, cancellationToken);
    }

    public async Task<IReadOnlyList<Question>> GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType additionalMaterialType, CancellationToken cancellationToken = default)
    {
        var searchParameters = new SearchParameters()
        {
            SearchInText = true,
            SearchInAnswers = false,
            SearchInComments = false,
            OnlyWithAdditionalMaterial = true,
            SortByPublicationDate = true,
            Limit = 500,
        };
        
        var questions = await questionSearcher.GetQuestions(searchParameters, cancellationToken);
        
        if (additionalMaterialType == AdditionalMaterialType.Asterisks)
        {
            return questions.Where(q => q.AdditionalMaterialText != null && q.AdditionalMaterialText.Contains("*")).ToList();
        }
        else if (additionalMaterialType ==  AdditionalMaterialType.Underscores)
        {
            return questions.Where(q => q.AdditionalMaterialText != null && q.AdditionalMaterialText.Contains("_")).OrderByDescending(q => q.Date).ToList();
        }
        else if (additionalMaterialType == AdditionalMaterialType.OnlyImages)
        {
            return questions.Where(q => q.AdditionalMaterialPictureUrl != null).ToList();
        }
        else if (additionalMaterialType == AdditionalMaterialType.OnlyText)
        {
            return questions.Where(q => !string.IsNullOrEmpty(q.AdditionalMaterialText)).ToList();
        }
        else if (additionalMaterialType == AdditionalMaterialType.Any)
        {
            return await questionSearcher.GetQuestions(searchParameters, cancellationToken);
        }
        
        throw new ArgumentOutOfRangeException(nameof(additionalMaterialType));
    }

    public async Task<IReadOnlyList<Question>> GetQuestionsWithKeywords(string keyword, DateOnly today, CancellationToken cancellationToken = default)
    {
        return await questionSearcher.GetQuestions(
            new SearchParameters()
            {
                SearchQuery = SearchQuery.FromString(keyword), 
                SearchInText = true,
                SearchInAnswers = false,
                SearchInComments = false,
                SortByPublicationDate = true,
                Limit = 100,
            }, cancellationToken);
    }

    public async Task<IReadOnlyList<Question>> GetQuestionsWithAnagram(CancellationToken cancellationToken = default)
    {
        return await questionSearcher.GetQuestions(
            new SearchParameters
            {
                SearchQuery = SearchQuery.FromString(Keywords.Anagram),
                SearchInComments = true,
                SortByPublicationDate = true,
                Limit = 300,
            }, cancellationToken);
    }

    public async Task<IReadOnlyList<(Question Question, bool Split)>> GetLinkedQuestions(string first, string second, CancellationToken cancellationToken = default)
    {
        // gotquestions handles word forms itself. Searching the question and the answer/comment
        // separately tells where each word was found.
        Task<IReadOnlyList<Question>> Search(string word, bool inQuestion) => questionSearcher.GetQuestions(
            new SearchParameters
            {
                SearchQuery = SearchQuery.Inflected(word),
                SearchInText = inQuestion,
                SearchInAnswers = !inQuestion,
                SearchInComments = !inQuestion,
                Limit = 300,
            }, cancellationToken);

        var found = await Task.WhenAll(
            Search(first, true), Search(first, false),
            Search(second, true), Search(second, false));

        var ids = found.Select(list => list.Select(q => q.GotQuestionId).ToHashSet()).ToArray();

        return found.SelectMany(x => x)
            .DistinctBy(q => q.GotQuestionId)
            .Where(q => (ids[0].Contains(q.GotQuestionId) || ids[1].Contains(q.GotQuestionId)) &&
                        (ids[2].Contains(q.GotQuestionId) || ids[3].Contains(q.GotQuestionId)))
            .Select(q => (Question: q,
                Split: (ids[0].Contains(q.GotQuestionId) && ids[3].Contains(q.GotQuestionId)) ||
                       (ids[2].Contains(q.GotQuestionId) && ids[1].Contains(q.GotQuestionId))))
            .OrderByDescending(r => r.Split)
            .ToList();
    }
}
