namespace Bingo.Domain;

public class QuestionCandidates
{
    private readonly IReadOnlyList<QuestionId> _questions;

    public QuestionCandidates(IEnumerable<QuestionId> questions)
    {
        _questions = questions?.ToList() 
                     ?? throw new ArgumentNullException(nameof(questions));

        if (_questions.Count == 0)
            throw new DomainException("Question candidates cannot be empty.");
    }

    public IReadOnlyList<QuestionId> All => _questions;

    public IReadOnlyList<QuestionId> Available(
        TrainingHistory<QuestionId> history,
        DateOnly today)
    {
        return _questions
            .Where(q => history.IsAvailable(q, today))
            .ToList();
    }
}