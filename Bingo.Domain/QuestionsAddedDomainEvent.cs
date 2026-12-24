namespace Bingo.Domain;

public record QuestionRemovedDomainEvent : IDomainEvent
{
    public BingoId BingoId { get; init; }
    public QuestionId QuestionId { get; init; }
    public UserId DeletedBy { get; init; }
}

public record DescriptionUpdatedDomainEvent : IDomainEvent
{
    public BingoId BingoId { get; init; }
    public BingoWord Bingo { get; init; }
    public UserId UpdatedBy { get; init; }
}

public record BingoDescriptionShownDomainEvent : IDomainEvent
{
    
}

public record QuestionChosenDomainEvent : IDomainEvent
{
    public UserId UserId { get; init; }
    public QuestionId QuestionId { get; init; }
    public TrainingContext Context { get; init; }
}

public record AllQuestionsHaveBeenAskedDomainEvent : IDomainEvent
{
    public UserId UserId { get; init; }
    public TrainingContext Context { get; init; }
}