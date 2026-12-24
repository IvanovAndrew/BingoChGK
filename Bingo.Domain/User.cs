namespace Bingo.Domain;

public class User : AggregateRoot
{
    public long Id { get; }
    public UserId UserId { get; }
    public bool IsActive { get; private set; }
    public bool CanRemoveQuestion { get; }
    public bool CanAddBingo { get; }

    private User(UserId id, bool isActive, bool isAdmin)
    {
        Id = id.Value;
        UserId = id;
        IsActive = isActive;
        CanRemoveQuestion = isAdmin;
        CanAddBingo = isAdmin;
    }

    public static User CreateNew(UserId userId, bool isActive, bool isAdmin)
    {
        var user = new User(userId, isActive, isAdmin);
        
        user.AddEvent(new UserCreatedDomainEvent(){Id = userId});
        
        return user;
    }

    public static User Create(UserId userId, bool isActive, bool isAdmin)
    {
        return new User(userId, isActive, isAdmin);
    }

    public void MakeActive()
    {
        if (IsActive)
            return;
        
        IsActive = true;
        AddEvent(new UserActivityChangedDomainEvent(){Id = UserId, IsActive = true});
    }

    public void MakeInactive()
    {
        if (!IsActive)
            return;
        
        IsActive = false;
        AddEvent(new UserActivityChangedDomainEvent(){Id = UserId, IsActive = false});
    }
}

public record UserActivityChangedDomainEvent : IDomainEvent
{
    public UserId Id { get; init; }
    public bool IsActive { get; init; }
}

public record UserCreatedDomainEvent : IDomainEvent
{
    public UserId Id { get; init; }
}