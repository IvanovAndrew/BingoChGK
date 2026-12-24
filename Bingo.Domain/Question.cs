namespace Bingo.Domain;

public class Question : ValueObject<Question>
{
    public QuestionId GotQuestionId { get; init; }
    public string PackTitle { get; set; }
    public DateOnly Date { get; set; }
    public DateOnly PublicationDate { get; set; }
    public int Number { get; set; }
    public string Text { get; set; }
    public string AdditionalMaterialText { get; set; } = string.Empty;
    public Uri? AdditionalMaterialPictureUrl { get; set; }
    public string Answer { get; set; }
    public string AcceptedAnswer { get; set; }
    public string NotAcceptedAnswer { get; set; }
    public string Comment { get; set; }
    public Uri? CommentPictureUrl { get; set; }
    public string Note { get; set; }
    public string[] Editors { get; set; }
    public string[] Sources { get; set; }
    public string[] Authors { get; set; }
    public List<int> Teams { get; set; }
    public List<int> CorrectAnswers { get; set; }
    public List<decimal> Complexity { get; set; }
    public List<Appeal> Appeals { get; set; }

    protected override bool EqualsCore(Question other)
    {
        return GotQuestionId == other.GotQuestionId;
    }

    protected override int GetHashCodeCore()
    {
        return GotQuestionId.GetHashCode();
    }
    
    public bool HasAdditionalMaterial() => !string.IsNullOrEmpty(AdditionalMaterialText) || AdditionalMaterialPictureUrl != null;
}

public class Appeal : ValueObject<Appeal>
{
    public bool ToRemoveQuestion { get; init; }
    public bool Accepted { get; init; }
    public string? Comment { get; init; }
//"type":"R","status":"A","appeal":"$18","comment"
    
    protected override bool EqualsCore(Appeal other)
    {
        return ToRemoveQuestion == other.ToRemoveQuestion && other.Accepted == Accepted && Comment == other.Comment;
    }

    protected override int GetHashCodeCore()
    {
        return HashCode.Combine(Accepted, ToRemoveQuestion, Comment);
    }
}