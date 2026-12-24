namespace Bingo.Domain;

public class QuestionTrainingSession : AggregateRoot
{
    public UserId UserId { get; }
    private readonly QuestionCandidates _pool;
    private readonly DateOnly _today;
    private readonly TrainingContext _context;
    private readonly TrainingHistory<QuestionId> _history;

    private QuestionTrainingSession(UserId userId, QuestionCandidates pool, DateOnly today, TrainingContext context,
        TrainingHistory<QuestionId> history)
    {
        UserId = userId;
        _pool = pool;
        _today = today;
        _context = context;
        _history = history;
    }

    public static QuestionTrainingSession Create(UserId userId, QuestionCandidates pool, DateOnly today, TrainingContext context)
    {
        return new QuestionTrainingSession(
            userId, 
            pool,
            today,
            context,
            TrainingHistoryFactory.CreateQuestionHistory());
    }

    public QuestionId? SelectNextQuestion(IDomainRandomizer randomizer)
    {
        var available = _pool.Available(_history, _today);
        
        if (available.Count == 0)
        {
            AddEvent(new AllQuestionsHaveBeenAskedDomainEvent { UserId = UserId, Context = _context });
            return null;
        }

        var chosen = randomizer.Next(available);
        _history.MarkAsSeen(chosen, _today);
        
        AddEvent(new QuestionChosenDomainEvent(){QuestionId = chosen, UserId = UserId, Context = _context});

        return chosen;
    }

    public void ResetProgress() => _history.Reset();
}