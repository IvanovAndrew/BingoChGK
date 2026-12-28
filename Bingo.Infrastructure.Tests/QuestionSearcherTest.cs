using Bingo.Domain;
using BingoChgk.Tests;
using Microsoft.Extensions.Logging;
using Assert = Xunit.Assert;

namespace Bingo.Infrastructure.Tests;

public class QuestionSearcherTest
{
    [Fact]
    public async Task CheckCamelotBingo()
    {
        var questionSearcher = Utils.CreateQuestionSearcher();
    
        var questions = await questionSearcher.GetQuestions(new SearchParameters(){SearchQuery = SearchQuery.FromString("Камелот"), SearchInAnswers = true, SearchInComments = true});
        
        Assert.Equal(21, questions.Count);
        Assert.Equal(21, questions.Count(c => !string.IsNullOrEmpty(c.Answer)));
        Assert.Equal(21, questions.Count(c => !string.IsNullOrEmpty(c.Text)));
        Assert.Equal(21, questions.Count(c => c.Number != 0));
        Assert.Equal(21, questions.Count(c => !string.IsNullOrEmpty(c.PackTitle)));
    }

    [Fact]
    public async Task CheckPenClubBingo()
    {
        var questionSearcher = Utils.CreateQuestionSearcher();
    
        var questions = await questionSearcher.GetQuestions(new SearchParameters(){SearchQuery = SearchQuery.FromString("ПЕН-клуб"), SearchInAnswers = true, SearchInComments = true});
        
        Assert.Equal(52, questions.Count);
        Assert.Equal(52, questions.Count(c => !string.IsNullOrEmpty(c.Answer)));
        Assert.Equal(52, questions.Count(c => !string.IsNullOrEmpty(c.Text)));
        Assert.Equal(52, questions.Count(c => c.Number != 0));
        Assert.Equal(52, questions.Count(c => !string.IsNullOrEmpty(c.PackTitle)));
    }
    
    [Fact]
    public async Task Check4ClassicalRomans()
    {
        var questionSearcher = Utils.CreateQuestionSearcher();

        var allQuestions = new List<IReadOnlyList<Question>>
        {
            await questionSearcher.GetQuestions(CreateSearchParameters("Четыре классических романа")),
            await questionSearcher.GetQuestions(CreateSearchParameters("Троецарствие")),
            await questionSearcher.GetQuestions(CreateSearchParameters("Путешествие на Запад")),
            await questionSearcher.GetQuestions(CreateSearchParameters("Речные заводи")),
            await questionSearcher.GetQuestions(CreateSearchParameters("Сон в красном тереме"))
        };

        var t = new HashSet<QuestionId>();
        foreach (var questions in allQuestions)
        {
            foreach (var question in questions) t.Add(question.GotQuestionId);
        }
        
        Assert.Equal(60, t.Count);
    }
    
    [Fact]
    public async Task LoadQuestionsWithHandout()
    {
        var questionSearcher = Utils.CreateQuestionService();
    
        var questions = await questionSearcher.GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType.Any);
        
        Assert.True(questions.Count(q => q.HasAdditionalMaterial()) >= 100);
    }
    
    [Fact]
    public async Task LoadQuestionsWithHandoutWithBlanks()
    {
        var questionSearcher = Utils.CreateQuestionService();
    
        var questions = await questionSearcher.GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType.Underscores);
        
        Assert.True(questions.All(q => q.AdditionalMaterialText != null && q.AdditionalMaterialText.Contains("_")));
    }
    
    [Fact]
    public async Task LoadQuestionsWithHandoutWithAsterisks()
    {
        var questionSearcher = Utils.CreateQuestionService();
    
        var questions = await questionSearcher.GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType.Asterisks);
        
        Assert.True(questions.All(q => q.AdditionalMaterialText != null && q.AdditionalMaterialText.Contains("*")));
    }

    [Fact]
    public async Task LoadById()
    {
        var questionSearcher = Utils.CreateQuestionSearcher();
        var question = await questionSearcher.GetQuestionById(new QuestionId(72462));
        
        Assert.Contains("29 февраля", question.Answer);
        Assert.Contains("Константин Сахаров", question.Authors);
    }
     
    [Fact]
    public async Task AppealedQuestion()
    {
        var questionSearcher = Utils.CreateQuestionSearcher();
        var question = await questionSearcher.GetQuestionById(new QuestionId(51095));
        
        Assert.NotEmpty(question.Appeals);
    }

    private SearchParameters CreateSearchParameters(string word)
    {
        return new SearchParameters() { SearchQuery = SearchQuery.FromString(word), SearchInAnswers = true, SearchInComments = true };
    }

    internal class LoggerStub<T> : ILogger<T>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            throw new NotImplementedException();
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            return;
        }
    }
}