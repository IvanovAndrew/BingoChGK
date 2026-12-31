using Bingo.Domain;

namespace Bingo.Application;

/// <summary>A kind of questions to train on. To add one, add a line to <see cref="All"/>.</summary>
public record TrainingMode(string Key, string Title, SearchParameters Parameters, Func<Question, bool>? Filter = null)
{
    public static readonly IReadOnlyList<TrainingMode> All =
    [
        new("additional", "С раздаткой", Handout()),
        new("images", "Раздатка изображение", Handout(), q => q.AdditionalMaterialPictureUrl != null),
        new("texts", "Раздатка текст", Handout(), q => !string.IsNullOrEmpty(q.AdditionalMaterialText)),
        Keyword("paired_consonants", Keywords.PairedConsonants.MakeTheFirstLetterCapital(), Keywords.PairedConsonants, inText: true),
        Keyword("small_change", Keywords.SmallQuestionChange.MakeTheFirstLetterCapital(), Keywords.SmallQuestionChange, inText: true),
        Keyword("anagram", Keywords.Anagram.MakeTheFirstLetterCapital(), Keywords.Anagram, inComments: true),
        Keyword("occasionalism", Keywords.Occasionalism.MakeTheFirstLetterCapital(), Keywords.Occasionalism, inText: true),
        Keyword("neologism", Keywords.Neologism.MakeTheFirstLetterCapital(), Keywords.Neologism, inText: true),
        Keyword("adjacent_letters", Keywords.NeighbourLetters.MakeTheFirstLetterCapital(), Keywords.NeighbourLetters, inText: true),
        Keyword("the_same_letter", Keywords.TheSameLetter.MakeTheFirstLetterCapital(), Keywords.TheSameLetter, inText: true, exactText:true),
        Keyword("short_answer", Keywords.ShortAnswer.MakeTheFirstLetterCapital(), Keywords.ShortAnswer, inText: true, exactText:true),
    ];

    private static SearchParameters Handout() => new()
    {
        SearchInText = true,
        OnlyWithAdditionalMaterial = true,
        SortByPublicationDate = true,
        Limit = 500,
    };

    private static TrainingMode Keyword(string key, string title, string keyword,
        bool inText = false, bool inComments = false, bool exactText = false) =>
        new(key, title, new SearchParameters
        {
            SearchQuery = SearchQuery.FromString(keyword, exactText)!,
            SearchInText = inText,
            SearchInAnswers = false,
            SearchInComments = inComments,
            SortByPublicationDate = true,
            StartPlayed = new DateOnly(2015, 1, 1),
            Limit = 300,
        });
}

internal static class StringExtension
{
    public static string MakeTheFirstLetterCapital(this string w) => w[0].ToString().ToUpper() + w[1..];
}
