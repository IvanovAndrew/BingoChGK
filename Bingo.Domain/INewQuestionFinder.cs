namespace Bingo.Domain;

public interface INewQuestionFinder
{
    Task<List<Question>> FindNewQuestions(Bingo bingo, DateOnly latestDate, CancellationToken cancellationToken);
}