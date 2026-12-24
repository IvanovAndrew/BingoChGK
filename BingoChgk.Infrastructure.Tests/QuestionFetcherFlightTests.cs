using System.Text.Json;
using Bingo.Infrastructure;

namespace BingoChgk.Tests;

public class QuestionFetcherFlightTests
{
    [Fact]
    public void ExtractQuestionsArrayJson_ExtractsQuestionsFromInitialData()
    {
        const string payload =
            "0:{\"unrelated\":{\"questions\":[{\"id\":999}]}}\n" +
            "1:{\"initialData\":{\"questions\":[{\"id\":1,\"text\":\"Question one\"},{\"id\":2,\"text\":\"Question two\"}],\"total\":2}}";

        var html = CreateHtml(payload);

        var json = QuestionFetcher.ExtractQuestionsArrayJson(html);

        Assert.NotNull(json);
        using var document = JsonDocument.Parse(json);
        var questions = document.RootElement;

        Assert.Equal(JsonValueKind.Array, questions.ValueKind);
        Assert.Equal(2, questions.GetArrayLength());
        Assert.Equal(1, questions[0].GetProperty("id").GetInt32());
        Assert.Equal("Question two", questions[1].GetProperty("text").GetString());
    }

    [Fact]
    public void ExtractQuestionsArrayJson_ResolvesUtf8TextReferenceUsingByteLength()
    {
        const string questionText = "Скрипка Страдивари — ответ.";
        var textByteLength = System.Text.Encoding.UTF8.GetByteCount(questionText);
        var payload =
            "0:{\"initialData\":{\"questions\":[{\"id\":291606,\"text\":\"$a\"}]}}\n" +
            $"a:T{textByteLength},{questionText}";

        var html = CreateHtml(payload);

        var json = QuestionFetcher.ExtractQuestionsArrayJson(html);

        Assert.NotNull(json);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(
            questionText,
            document.RootElement[0].GetProperty("text").GetString());
    }

    [Fact]
    public void ExtractQuestionsArrayJson_CombinesMultipleFlightChunks()
    {
        const string firstChunk = "0:{\"initialData\":{\"questions\":[{\"id\":42,";
        const string secondChunk = "\"text\":\"Split payload\"}]}}";

        var html = CreateHtml(firstChunk, secondChunk);

        var json = QuestionFetcher.ExtractQuestionsArrayJson(html);

        Assert.NotNull(json);
        using var document = JsonDocument.Parse(json);
        Assert.Equal(42, document.RootElement[0].GetProperty("id").GetInt32());
        Assert.Equal("Split payload", document.RootElement[0].GetProperty("text").GetString());
    }

    [Fact]
    public void ExtractQuestionsArrayJson_ReturnsNullWhenInitialDataIsMissing()
    {
        var html = CreateHtml("0:{\"props\":{\"questions\":[{\"id\":1}]}}");

        Assert.Null(QuestionFetcher.ExtractQuestionsArrayJson(html));
    }

    private static string CreateHtml(params string[] payloadChunks)
    {
        return string.Join(
            Environment.NewLine,
            payloadChunks.Select(chunk =>
                $"<script>self.__next_f.push([1,{JsonSerializer.Serialize(chunk)}])</script>"));
    }
}
