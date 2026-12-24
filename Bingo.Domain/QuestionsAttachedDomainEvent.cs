namespace Bingo.Domain;

public record QuestionsAttachedDomainEvent : IDomainEvent
{
    public BingoId BingoId { get; init; }
    public IReadOnlyList<QuestionId> QuestionIds { get; init; }
}