using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Bingo.Infrastructure;

public class QuestionFetcher
{
    private static readonly Regex FlightChunkPattern = new(
        @"self\.__next_f\.push\(\s*\[\s*1\s*,\s*(?<payload>""(?:\\.|[^""\\])*"")\s*\]\s*\)",
        RegexOptions.Singleline | RegexOptions.Compiled);

    private static readonly Regex TextReferencePattern = new(
        @"""\$(?<id>[0-9a-f]+)""",
        RegexOptions.Compiled);

    public static string? ExtractQuestionJson(string html, int questionId)
    {
        var combined = ExtractFlightPayload(html);
        if (combined.Length == 0)
            return null;

        var key = $"\"question\":{{\"id\":{questionId},";
        var keyPosition = combined.IndexOf(key, StringComparison.Ordinal);
        if (keyPosition < 0)
            return null;

        var objectStart = keyPosition + "\"question\":".Length;
        var questionJson = ExtractBalanced(combined, objectStart, '{', '}');
        if (questionJson is null)
            return null;

        // On some GotQuestions pages tour is represented by a Flight reference.
        if (Regex.IsMatch(questionJson, @"""tour""\s*:\s*""\$[^""]*"""))
        {
            var tourJson = ExtractObjectByKey(
                combined[objectStart..],
                "\"tour\":{\"id\":");

            if (tourJson is not null)
            {
                questionJson = Regex.Replace(
                    questionJson,
                    @"""tour""\s*:\s*""\$[^""]*""",
                    _ => $"\"tour\":{tourJson}");
            }
        }

        return ResolveTextReferences(questionJson, combined);
    }

    /// <summary>
    /// Extracts initialData.questions from a Next.js Flight payload.
    /// </summary>
    public static string? ExtractQuestionsArrayJson(string html)
    {
        var combined = ExtractFlightPayload(html);
        if (combined.Length == 0)
            return null;

        const string initialDataKey = "\"initialData\"";
        var keyPosition = combined.IndexOf(initialDataKey, StringComparison.Ordinal);
        if (keyPosition < 0)
            return null;

        var objectStart = combined.IndexOf('{', keyPosition + initialDataKey.Length);
        if (objectStart < 0)
            return null;

        var initialDataJson = ExtractBalanced(combined, objectStart, '{', '}');
        if (initialDataJson is null)
            return null;

        try
        {
            using var document = JsonDocument.Parse(initialDataJson);
            if (!document.RootElement.TryGetProperty("questions", out var questions)
                || questions.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            return ResolveTextReferences(questions.GetRawText(), combined);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string ExtractFlightPayload(string html)
    {
        var builder = new StringBuilder();

        foreach (Match match in FlightChunkPattern.Matches(html))
        {
            var payload = JsonSerializer.Deserialize<string>(match.Groups["payload"].Value);
            if (payload is not null)
                builder.Append(payload);
        }

        return builder.ToString();
    }

    private static string? ExtractBalanced(
        string source,
        int start,
        char openingBracket,
        char closingBracket)
    {
        if (start < 0 || start >= source.Length || source[start] != openingBracket)
            return null;

        var depth = 0;
        var inString = false;
        var escaped = false;

        for (var i = start; i < source.Length; i++)
        {
            var current = source[i];

            if (escaped)
            {
                escaped = false;
                continue;
            }

            if (inString && current == '\\')
            {
                escaped = true;
                continue;
            }

            if (current == '"')
            {
                inString = !inString;
                continue;
            }

            if (inString)
                continue;

            if (current == openingBracket)
                depth++;
            else if (current == closingBracket && --depth == 0)
                return source[start..(i + 1)];
        }

        return null;
    }

    private static string? ExtractObjectByKey(string source, string key)
    {
        var searchFrom = 0;

        while (true)
        {
            var keyPosition = source.IndexOf(key, searchFrom, StringComparison.Ordinal);
            if (keyPosition < 0)
                return null;

            var objectStart = source.IndexOf('{', keyPosition + key.IndexOf('{'));
            if (objectStart < 0)
                return null;

            var candidate = ExtractBalanced(source, objectStart, '{', '}');
            if (candidate is null)
                return null;

            if (key.StartsWith("\"tour\"", StringComparison.Ordinal)
                && !candidate.Contains("\"number\"", StringComparison.Ordinal))
            {
                searchFrom = keyPosition + 1;
                continue;
            }

            return candidate;
        }
    }

    private static string ResolveTextReferences(string json, string combinedPayload)
    {
        var payloadBytes = Encoding.UTF8.GetBytes(combinedPayload);

        return TextReferencePattern.Replace(json, match =>
        {
            var referenceId = match.Groups["id"].Value;
            var headerPattern = new Regex(
                $@"(?:^|\\n){Regex.Escape(referenceId)}:T(?<length>\\d+),",
                RegexOptions.Compiled);

            var header = headerPattern.Match(combinedPayload);
            if (!header.Success
                || !int.TryParse(header.Groups["length"].Value, out var byteLength))
            {
                return match.Value;
            }

            var textStart = header.Index + header.Length;
            var byteStart = Encoding.UTF8.GetByteCount(combinedPayload, 0, textStart);

            if (byteLength < 0 || byteStart + byteLength > payloadBytes.Length)
                return match.Value;

            var text = Encoding.UTF8.GetString(payloadBytes, byteStart, byteLength);

            // GotQuestions may wrap highlighted fragments in HTML spans.
            text = Regex.Replace(text, @"<[^>]+>", string.Empty);

            return JsonSerializer.Serialize(text);
        });
    }
}
