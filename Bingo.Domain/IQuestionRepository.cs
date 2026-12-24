namespace Bingo.Domain;

public interface IQuestionRepository
{
    Task<List<QuestionId>> GetQuestions(BingoId bingoId, CancellationToken cancellationToken);
    ValueTask InsertQuestionsToBingo(List<Question> questionsToAdd, BingoId bingoId, CancellationToken cancellationToken) => InsertQuestionsToBingo(questionsToAdd.Select(c => c.GotQuestionId).ToList(), bingoId, cancellationToken);
    ValueTask InsertQuestionsToBingo(IReadOnlyList<QuestionId> questionsToAdd, BingoId bingoId, CancellationToken cancellationToken);
    ValueTask<bool> DeleteQuestionFromBingo(QuestionId questionId, BingoId bingoId);
}