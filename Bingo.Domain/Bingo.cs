namespace Bingo.Domain;

public class Bingo : AggregateRoot
{
    private readonly List<QuestionId> _questions;
    
    public BingoId BingoId { get; init; }
    public BingoWord Word { get; private set;}
    public IReadOnlyList<QuestionId> Questions => _questions;

    private Bingo(BingoId id, BingoWord word)
    {
        BingoId = id;
        Id = id.Id;
        Word = word;
        _questions = new List<QuestionId>();
    }
    
    public static Bingo Create(BingoId id, BingoWord word, UserId? createdBy = null, List<QuestionId>? questions = null)
    {
        var bingo = new Bingo(id, word);
        if (questions is { Count: > 0 })
        {
            bingo.LoadQuestions(questions);
        }

        return bingo;
    }
    
    public Uri? InstantViewUrl { get; private set; }
    public SearchQuery? SearchQuery { get; private set; }

    public void Url(Uri? url, UserId? updatedBy = null)
    {
        if (url is null)
            return;
        
        InstantViewUrl = url;
        if (updatedBy is {} user)
        {
            AddEvent(new DescriptionUpdatedDomainEvent() {BingoId = BingoId, Bingo = Word, UpdatedBy = user});
        }
    }

    public void Url(string? url, UserId? updatedBy = null)
    {
        if (url == null)
            return;

        if (!url.StartsWith("https://") && !url.Contains("t.me")) return;
        
        Url(new Uri(url), updatedBy);
    }
    
    public void OverrideSearchQuery(SearchQuery? query) => SearchQuery = query;
    public void ResetSearchQuery() => SearchQuery = null;
    public SearchQuery EffectiveQuery => SearchQuery ?? SearchQuery.FromBingoWord(Word);

    private void LoadQuestions(IReadOnlyList<QuestionId> questions)
    {
        _questions.AddRange(questions);
    }

    public void AttachQuestions(IReadOnlyList<QuestionId> questions)
    {
        LoadQuestions(questions);

        AddEvent(new QuestionsAttachedDomainEvent(){BingoId = BingoId, QuestionIds = questions});
    }

    public override string ToString()
    {
        return $"ID = {Id} Text = {Word}";
    }

    public bool RemoveQuestion(QuestionId questionId, UserId deletedBy)
    {
        var question = Questions.FirstOrDefault(q => q == questionId);

        if (question != null)
        {
            var result = _questions.Remove(question);
            
            AddEvent(new QuestionRemovedDomainEvent(){BingoId = BingoId, QuestionId = questionId, DeletedBy = deletedBy});
            
            return result;
        }
        
        return false;
    }
}