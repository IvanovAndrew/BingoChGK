using Bingo.Domain;

namespace BingoChgk.Domain.Tests;

public class DomainTest
{
    [Fact]
    public void BingoQuestionsDoNotRepeatThemselves()
    {
        // Arrange
        var questions = new QuestionCandidates(new List<QuestionId>()
        { new QuestionId(1), new QuestionId(2), new QuestionId(3), });
        
        var today = new DateOnly(2020, 1, 1);
        
        var userSession = QuestionTrainingSession.Create(new UserId(1), questions, today, TrainingContext.Bingo(new BingoId(10)));
        
        var domainRandomizer = new DomainRandomizer();

        // Act
        var q1 = userSession.SelectNextQuestion(domainRandomizer);
        var q2 = userSession.SelectNextQuestion(domainRandomizer);
        var q3 = userSession.SelectNextQuestion(domainRandomizer);
        
        // Assert
        Assert.Equivalent(new []{1, 2, 3}, new []{q1, q2, q3});
    }
    
    [Fact]
    public void WhenAllBingoQuestionsAreShown_RepeatThem()
    {
        // Arrange
        var questions = new QuestionCandidates(new List<QuestionId>() { new QuestionId(1), new QuestionId(2), });
        
        var today = new DateOnly(2020, 1, 1);
        
        var questionTrainingSession = QuestionTrainingSession.Create(new UserId(1), questions, today, TrainingContext.Bingo(new BingoId(10)));
        
        var domainRandomizer = new DomainRandomizer();

        // Act
        var q1 = questionTrainingSession.SelectNextQuestion(domainRandomizer);
        var q2 = questionTrainingSession.SelectNextQuestion(domainRandomizer);
        var q3 = questionTrainingSession.SelectNextQuestion(domainRandomizer);

        // Assert
        Assert.NotNull(q1);
        Assert.NotNull(q2);
        Assert.Null(q3);
    }

    [Fact]
    public void BingoWordWithQuotesAndWithoutThemAreTheSame()
    {
        var withoutQuotes = BingoWord.Create("Ипр");
        var withQuotes = BingoWord.Create("\"Ипр\"");
        
        Assert.Equal(withoutQuotes, withQuotes);
    }
}