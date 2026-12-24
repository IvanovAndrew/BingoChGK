using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Bingo.Domain;

namespace Bingo.Infrastructure;

public class CustomDateTimeConverter : JsonConverter<DateTime>
{
    private static readonly string[] Formats = new[]
    {
        "yyyy-MM-dd HH:mm:ss.ffffff", 
        "yyyy-MM-dd HH:mm:ss.fff",    
        "yyyy-MM-dd HH:mm:ss"         
    };
    
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var str = reader.GetString()!;
        if (DateTime.TryParseExact(str, Formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dt))
        {
            return dt;
        }
        
        throw new FormatException($"Unknown date time format: {str}");
    }

    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
    }
}


public static class QuestionJsonParser
{
    private static JsonSerializerOptions Options = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    }; 
    
    public static IReadOnlyList<Question> ParseQuestions(string json)
    {
        var jsonResponse = JsonSerializer.Deserialize<List<JsonQuestion>>(json, Options);

        return jsonResponse.Select(Map).ToList();
    }

    private static Question Map(JsonQuestion question)
    {
        return new Domain.Question()
            {
                GotQuestionId = new QuestionId(question.id),
                
                PackTitle = question.tour?.pack?.title,
                Number = question.number,

                AdditionalMaterialText = ReplaceNewLine(question.razdatkaText),
                AdditionalMaterialPictureUrl = ReplaceUrl(question.razdatkaPic),

                Date = ResolveDate(question),

                Text = ReplaceNewLine(question.text),
                Answer = ReplaceNewLine(question.answer),
                Comment = ReplaceNewLine(question.comment),
                CommentPictureUrl = ReplaceUrl(question.commentPic),

                Note = ReplaceNewLine(question.note),
                AcceptedAnswer = ReplaceNewLine(question.zachet),
                NotAcceptedAnswer = ReplaceNewLine(question.nezachet),

                Sources = [question.source],
                Authors = question.authors?.Select(a => a.person?.name).ToArray()?? [],
                Editors = question.editors?.Select(a => a.person?.name).ToArray()?? [],
                
                Teams = question.teams ?? [],
                CorrectAnswers = question.correct_answers ?? [],
                Complexity = (question.complexity ?? [])
                    .Select(c => decimal.TryParse(c, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : (decimal?)null)
                    .Where(c => c.HasValue)
                    .Select(c => c!.Value)
                    .ToList(),
                Appeals = (question.appeals ?? [])
                    .Select(a => new Domain.Appeal(){ToRemoveQuestion = a.Type == "R", Accepted = a.Status == "A", Comment = a.Comment})
                    .ToList()
            };

        // Новый формат ответа не содержит endDate на верхнем уровне - берём дату окончания пакета.
        static DateOnly ResolveDate(JsonQuestion q)
        {
            if (q.endDate != default)
            {
                return q.endDate.ToDateOnly();
            }

            var packDate = q.tour?.pack?.endDate ?? q.tour?.pack?.startDate;
            if (!string.IsNullOrEmpty(packDate)
                && DateTime.TryParse(packDate.Replace("$D", string.Empty), CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var parsed))
            {
                return parsed.ToDateOnly();
            }

            return default;
        }

        string ReplaceNewLine(string? text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            return text.Replace(@"\r\n", Environment.NewLine).Replace(@"\n", Environment.NewLine);
        }

        Uri? ReplaceUrl(string text)
        {
            return !string.IsNullOrEmpty(text) ? new Uri($"https://gotquestions.online{text}") : null;
        }
    }

    public static Question? ParseQuestion(string json)
    {
        try
        {
            var question = JsonSerializer.Deserialize<JsonQuestion>(json, Options);
            return question is null ? null : Map(question);
        }
        catch (Exception e)
        {
            throw;
        }
    }
}


public class JsonQuestion
{
    public int id { get; set; }
    public int number { get; set; }
    public string text { get; set; }
    public string razdatkaText { get; set; }
    public string razdatkaPic { get; set; }
    public string audio { get; set; }
    public string commentAudio { get; set; }
    public string answer { get; set; }
    public string answerPic { get; set; }
    public string zachet { get; set; }
    public string nezachet { get; set; }
    public string comment { get; set; }
    public string note { get; set; }
    public string commentPic { get; set; }
    public string source { get; set; }

    public List<PersonInfo> authors { get; set; }
    public List<PersonInfo> editors { get; set; }
    public Tour tour { get; set; }
    public List<object> controversials { get; set; }
    public List<Appeal> appeals { get; set; }
    public int totalLikes { get; set; }
    public int totalDislikes { get; set; }
    
    [JsonConverter(typeof(CustomDateTimeConverter))]
    public DateTime pubDate { get; set; }
    [JsonConverter(typeof(CustomDateTimeConverter))]
    public DateTime endDate { get; set; }
    
    public int uploader { get; set; }
    public List<object> tags { get; set; }
    public bool takenDown { get; set; }
    public bool marked { get; set; }
    public int gNum { get; set; }
    public List<int> teams { get; set; }
    public List<string> complexity { get; set; }
    public List<int> correct_answers { get; set; }
    public List<Tournament> tournaments { get; set; }
}

public class PersonInfo
{
    public int personId { get; set; }
    public Person person { get; set; }
}

public class Person
{
    public int id { get; set; }
    public string name { get; set; }
    public string gender { get; set; } // "HE", "SHE", "SE", etc.
}

public class Tournament
{
    public int id { get; set; }
    public string title { get; set; }
    public TournamentType typeoft { get; set; }
}

public class TournamentType
{
    public int id { get; set; }
    public string title { get; set; }
}

public class Tour
{
    public int id { get; set; }
    public int number { get; set; }
    public string title { get; set; }
    public Package pack { get; set; }
}

public class Package
{
    public int id { get; set; }
    public string title { get; set; }
    public string? startDate { get; set; }
    public string? endDate { get; set; }
}

public class Appeal
{
    public string Type { get; set; }
    public string Status { get; set; }
    public string Comment { get; set; }
}