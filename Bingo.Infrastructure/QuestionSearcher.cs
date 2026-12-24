using Bingo.Domain;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;

namespace Bingo.Infrastructure;

internal class Labels
{
    internal const string Question = "Вопрос";
    internal const string Answer = "Ответ: ";
    internal const string AcceptableAnswer = "Зачёт: ";
    internal const string NotAcceptableAnswer = "Незачёт: ";
    internal const string Comment = "Комментарий: ";
    internal const string Note = "Замечания: ";
    internal const string AdditionalMaterial = "Раздаточный материал:";
    internal const string Sources = "Источники: ";
    internal const string Author = "Автор: ";
}

public class QuestionSearcher(ILogger<QuestionSearcher> logger) : IQuestionSearcher
{
    private static readonly HttpClient HttpClient = new();

    public async Task<IReadOnlyList<Question>> GetQuestions(SearchParameters parameters, CancellationToken cancellationToken = default)
    {
        var word = parameters.Word.Trim();
        if (word.StartsWith('/'))
        {
            return [];
        }

        if (word.Length is > 0 and <= 4 && !word.Contains(' '))
        {
            word += $"\"{word}\"";
        }

        var url = $"https://gotquestions.online/search?{parameters with { Word = word }}";
        logger.LogInformation("Searching questions: {Url}", url);

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Accept", "application/json");

        HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        string html = await response.Content.ReadAsStringAsync(cancellationToken);
        //_logger.LogInformation($"Response is {html}");

        var htmlDoc = new HtmlDocument();
        htmlDoc.LoadHtml(html);
        var body = htmlDoc.DocumentNode.SelectSingleNode("//body");

        IReadOnlyList<Question> questions = [];

        if (body != null)
        {
            var scripts = body.SelectNodes("script");

            if (scripts != null && scripts.Count > 0)
            {
                var lastScript = scripts.Last();
                string scriptContent = lastScript.InnerText;

                //var questionsJson = ExtractQuestionSubstring(scriptContent, Marker.MultipleQuestions);
                var startIndex = scriptContent.IndexOf('{', scriptContent.IndexOf('{') + 1);
                var endIndex = scriptContent.LastIndexOf('}', scriptContent.LastIndexOf('}') - 1);

                var json = scriptContent.Substring(startIndex, endIndex - startIndex + 1);
                json = json.Replace("\\\\\\\"", "\\\\\"").Replace("\\\"", "\"");

                questions = QuestionJsonParser.ParseQuestions(json);
            }
        }

        return questions;
    }

    public async Task<IReadOnlyList<Question>> GetQuestions(IReadOnlyList<QuestionId> ids, CancellationToken cancellationToken = default)
    {
        var questions = await Task.WhenAll(ids.Select(id => GetQuestionById(id, cancellationToken)));
        return questions.OfType<Question>().ToList();
    }

    public async Task<Question?> GetQuestionById(QuestionId questionId, CancellationToken cancellationToken = default)
    {
        string url = $"https://gotquestions.online/question/{questionId.Id}";
        
        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("Accept", "application/json");

        HttpResponseMessage response = await HttpClient.SendAsync(request, cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            logger.LogWarning("Question {QuestionId} not found on gotquestions", questionId.Id);
            return null;
        }
        response.EnsureSuccessStatusCode();

        string html = await response.Content.ReadAsStringAsync(cancellationToken);
        //_logger.LogInformation($"Response is {html}");
        
        var json = QuestionFetcher.ExtractQuestionJson(html, questionId.Id);
        if (string.IsNullOrEmpty(json))
        {
            logger.LogWarning("Question {QuestionId}: no data on the page ({Status}, {Length} chars)",
                questionId.Id, (int)response.StatusCode, html.Length);
            return null;
        }

        return QuestionJsonParser.ParseQuestion(json);
    }
    private string ExtractQuestionSubstring(string content, Marker marker)
    {
        content = content.Replace("\\\\\\\"", "\\\\\"").Replace("\\\"", "\"");

        int startIndex = content.IndexOf(marker.Word, StringComparison.InvariantCultureIgnoreCase);
        if (startIndex == -1)
        {
            startIndex = content.IndexOf(marker.OpeningBracket, StringComparison.InvariantCultureIgnoreCase);
        }
        else
        {
            startIndex = content.IndexOf(marker.OpeningBracket, startIndex);
        }

        if (startIndex == -1)
        {
            return string.Empty;
        }
        
        Stack<char> stack = new Stack<char>();

        for (int i = startIndex; i < content.Length; i++)
        {
            char c = content[i];

            if (c == marker.OpeningBracket)
            {
                stack.Push(c);
            }
            else if (c == marker.ClosingBracket)
            {
                if (stack.Count == 0)
                {
                    continue;
                    // _logger.LogError("Ошибка: несбалансированные скобки.");
                    // return string.Empty;
                }

                stack.Pop();

                // Когда стек опустел — конец массива
                if (stack.Count == 0)
                {
                    int endIndex = i + 1;
                    string jsonArray = content.Substring(startIndex, endIndex - startIndex);

                    return jsonArray;
                }
            }
        }

        return string.Empty;
    }
}

internal struct Marker
{
    internal readonly string Word;
    internal readonly char OpeningBracket;
    internal readonly char ClosingBracket;
    internal static Marker SingleQuestion = new Marker("\"question\"", '{', '}');
    internal static Marker MultipleQuestions = new Marker("\"questions\"", '[', ']');

    private Marker(string word, char openingBracket, char closingBracket)
    {
        Word = word;
        OpeningBracket = openingBracket;
        ClosingBracket = closingBracket;
    }
}