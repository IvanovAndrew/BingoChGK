namespace Bingo.Domain;

public interface IQuestionSearcher
{
    Task<IReadOnlyList<Question>> GetQuestions(SearchParameters parameters, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Question>> GetQuestions(IReadOnlyList<QuestionId> ids, CancellationToken cancellationToken = default);
    Task<Question?> GetQuestionById(QuestionId questionId, CancellationToken cancellationToken = default);
}

public record SearchParameters
{
    private const string DateTimeMask = "yyyy-MM-dd";

    public SearchQuery SearchQuery { get; init; } = SearchQuery.Empty;
    public bool SearchInText { get; init; }
    public bool SearchInComments { get; init; }
    public bool SearchInAnswers { get; init; }
    public DateOnly? StartPlayed { get; init; }
    public DateOnly? EndPlayed { get; init; }
    public int Limit { get; init; } = 100;
    public bool OnlyWithAdditionalMaterial { get; init; } = false;
    public bool SortByPublicationDate { get; init; } = false;

    public override string ToString()
    {
        var startPlayed = StartPlayed?.ToString(DateTimeMask) ?? string.Empty;
        var endPlayed = EndPlayed?.ToString(DateTimeMask) ?? string.Empty;
        var handouts = OnlyWithAdditionalMaterial ? B(true) : "all";

        var search = string.Empty;
        if (SearchQuery != null && SearchQuery != SearchQuery.Empty)
        {
            search = $"search={Uri.EscapeDataString(SearchQuery.Query)}&";
        }
        
        return $"{search}sSort={(SortByPublicationDate? "u" : "p")}Date&pSort=p&sortDirection=desc&editor=&solo=false&or=false&author=&fromD=0&toD=100&uD=true&fromTrueDL=0&toTrueDL=10&uDL=true&withdrawn=false&ansSearch={B(SearchInAnswers)}&textSearch={B(SearchInText)}&commSearch={B(SearchInComments)}&sourceSearch=false&startPlayed={startPlayed}&endPlayed={endPlayed}&type=questions&limit={Limit}&handouts={handouts}";
        
        string B(bool flag) => flag.ToString().ToLowerInvariant();
    }
}