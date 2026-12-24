using System.Globalization;
using Bingo.Domain;

namespace Bingo.Application;

public sealed record FormattedQuestion(string Markdown, IReadOnlyList<RichPhoto> Photos);

internal static class QuestionFormatter
{
    internal const string MaterialPictureId = "material";
    
    /// <summary>
    /// true  - ответ спрятан в сворачиваемый блок (&lt;details&gt;), как "Скрыть ответ" на сайте;
    /// false - запасной вариант: цитата, где каждое значение закрыто спойлером.
    /// </summary>
    private const bool CollapsibleAnswer = true;

    private static readonly CultureInfo Ru = new("ru-RU");

    internal static FormattedQuestion FormatQuestion(Question question)
    {
        var b = new RichMessageBuilder();

        // --- шапка ---
        b.Raw($"{RichMessageBuilder.Bold(question.PackTitle)}  \n" +
              RichMessageBuilder.Italic(question.Date.ToString("MMMM yyyy", Ru)));

        b.Raw(Environment.NewLine);
        b.Raw($"Вопрос {question.Number}");

        // --- раздаточный материал (до текста вопроса) ---
        var materialText = question.AdditionalMaterialText?.Replace("\\t", string.Empty)?.Trim() ?? string.Empty;
        var hasText = !string.IsNullOrEmpty(materialText);
        var hasPicture = question.AdditionalMaterialPictureUrl is not null;

        if (hasText || hasPicture)
        {
            b.Raw(RichMessageBuilder.Italic("Раздаточный материал:"));

            if (hasPicture)
                b.Image(MaterialPictureId);

            if (hasText)
                b.QuoteRaw(RichMessageBuilder.Escape(materialText).Replace("\n", "  \n"));
        }

        // --- текст вопроса ---
        b.Paragraph(question.Text);

        // --- ответ ---
        var answer = BuildAnswerMarkdown(question);

        if (CollapsibleAnswer)
            b.Details("Показать ответ", inner => inner.QuoteRaw(answer));
        else
            b.QuoteRaw(answer);

        return new FormattedQuestion(
            b.Build(),
            question.AdditionalMaterialPictureUrl is { } url
                ? [new RichPhoto { Id = MaterialPictureId, Url = url }]
                : []);
    }

    private static string BuildAnswerMarkdown(Question q)
    {
        // В details значение подсвечиваем кодом, в запасном варианте закрываем спойлером
        static string Value(string s) => CollapsibleAnswer
            ? s
            : RichMessageBuilder.SpoilerText(s);

        static string Field(string label, string value)
            => $"{RichMessageBuilder.Italic(label)} {Value(value)}";

        var parts = new List<string> { Field("Ответ:", q.Answer) };

        if (!string.IsNullOrEmpty(q.AcceptedAnswer))
            parts.Add(Field("Зачёт:", q.AcceptedAnswer));

        if (!string.IsNullOrEmpty(q.NotAcceptedAnswer))
            parts.Add(Field("Незачёт:", q.NotAcceptedAnswer));

        if (!string.IsNullOrEmpty(q.Comment))
            parts.Add($"{RichMessageBuilder.Italic("Комментарий:")} {RichMessageBuilder.Escape(q.Comment)}");

        if (q.Authors.Length > 0)
        {
            var label = q.Authors.Length > 1 ? "Авторы:" : "Автор:";
            parts.Add($"{RichMessageBuilder.Bold(label)} {RichMessageBuilder.Escape(string.Join(", ", q.Authors))}");
        }

        if (q.Teams.Count > 0)
        {
            var takes = string.Join(" | ", q.CorrectAnswers.Zip(q.Teams, (c, t) => $"{c}/{t}"));
            parts.Add($"{RichMessageBuilder.Bold("Взятия:")} {RichMessageBuilder.Escape(takes)}");
        }

        return string.Join("\n\n", parts);
    }
}