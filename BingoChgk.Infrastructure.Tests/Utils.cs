using Bingo.Application.Services;
using Bingo.Domain;
using Bingo.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace BingoChgk.Tests;

internal static class Utils
{
    internal static IQuestionSearcher CreateQuestionSearcher()
    {
        var services = new ServiceCollection();
        services.AddHttpClient();
        services.AddLogging();
        services.AddSingleton<IQuestionSearcher, QuestionSearcher>();
        var serviceProvider = services.BuildServiceProvider();

        return serviceProvider.GetRequiredService<IQuestionSearcher>();
    }

    internal static IQuestionService CreateQuestionService()
    {
        var services = new ServiceCollection();
        services.AddHttpClient();
        services.AddLogging();
        services.AddSingleton<IQuestionSearcher, QuestionSearcher>();
        services.AddSingleton<IQuestionRepository, QuestionRepositoryStub>();
        services.AddSingleton<IQuestionService, QuestionService>();
        var serviceProvider = services.BuildServiceProvider();

        return serviceProvider.GetRequiredService<IQuestionService>();
    }
}

internal class QuestionRepositoryStub : IQuestionRepository
{
    public Task<List<QuestionId>> GetQuestions(BingoId bingoId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public ValueTask InsertQuestionsToBingo(List<Question> questionsToAdd, BingoId bingoId,
        CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public ValueTask InsertQuestionsToBingo(IReadOnlyList<QuestionId> questionsToAdd, BingoId bingoId, CancellationToken cancellationToken)
    {
        throw new NotImplementedException();
    }

    public ValueTask<bool> DeleteQuestionFromBingo(QuestionId questionId, BingoId bingoId)
    {
        throw new NotImplementedException();
    }
}