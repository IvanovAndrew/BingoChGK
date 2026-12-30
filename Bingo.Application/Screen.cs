using System.Text;
using Bingo.Domain;

namespace Bingo.Application;

public enum MessageAction
{
    None, 
    Edit,
    RemoveButtons,
    Delete
}

public class Option
{
    public string Text { get; private init; }
    public string? Callback { get; private init; }
    
    private Option(){}
    
    public static Option Skip(string text = "OK") => new() { Text = text, Callback = "/skip" };
    public static Option ShowBingo(BingoId bingoId, string text) => new() { Text = text, Callback = $"/show {bingoId.Id}" };
    public static Option ShowAQuestion(BingoId bingoId, string text = "Show a question") => new Option() { Text = text, Callback = $"/question {bingoId.Id}"};

    public static Option EditDescription(BingoId bingoId, string text = "Edit the description") => new() { Text = text, Callback = $"/editdescription {bingoId.Id}" };

    public static Option AddBingo(string bingoText, string text = "Add a bingo") => new() { Text = text, Callback = $"/add {bingoText}" };
    public static Option OpenTraining(string text = "Open training") => new() { Text = text, Callback = "/train" };
    public static Option ShowRandomBingo(string text) => new Option(){Text = text, Callback =  "/random" };
    public static Option DeleteQuestion(BingoId bingoId, QuestionId questionId, string text) => new() { Text = text, Callback = $"/deletequestion {questionId.Id} bingo {bingoId.Id}"};
    public static Option ShowNextQuestionWithAdditionalMaterial(string text, AdditionalMaterialType type) => new() { Text = text, Callback = type == AdditionalMaterialType.OnlyImages? "/additional_image" : (type == AdditionalMaterialType.OnlyText? "/additional_text" : "/additional")};

    public static Option RestartQuestionSession(BingoId bingoId) => new() { Text = "Yes", Callback = $"/restartquestionsession {bingoId.Id}" };
}

public class Screen
{
    public string Text { get; private init; }
    public IReadOnlyList<Option> Options { get; private init; }
    public Uri? PictureUri { get; private init; }
    public MessageAction Action { get; private init; }
    public IReadOnlyCollection<MessageEntity> Entities { get; private init; } = [];
    public IReadOnlyList<RichPhoto> RichPhotos { get; private init; } = [];
    public bool IsRichMessage { get; private init; } = false;

    
    internal static RequestParameters Extract(string text)
    {
        if (text.StartsWith("/show") || text.StartsWith("/question") || text.StartsWith("/editdescription") || text.StartsWith("/restartquestionsession"))
        {
            var bingoIdAsText = text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Last();

            return new RequestParameters() { BingoId = new BingoId(int.Parse(bingoIdAsText)) };
        }

        if (text.StartsWith("/deletequestion"))
        {
            var parts = text.Replace("/deletequestion", "").Replace("bingo", "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            
            return new RequestParameters(){QuestionId = new QuestionId(int.Parse(parts[0])), BingoId = new BingoId(int.Parse(parts[1]))};
        }

        return new RequestParameters();
    }

    public static Screen QuestionsDownloaded(string text, BingoId bingoId)
    {
        return new Screen()
        {
            Text = text,
            Options =
            [
                Option.EditDescription(bingoId),
                Option.ShowAQuestion(bingoId),
                Option.Skip("OK")
            ],
            Action = MessageAction.RemoveButtons,
        };
    }

    public static Screen AddBingo(string bingoText)
    {
        return new Screen()
        {
            Text = $"Would you like to add the bingo?",
            Options =
            [
                Option.AddBingo(bingoText, "Yes"),
                Option.Skip("No")
            ],
            Action = MessageAction.Edit,
        };
    }

    public static Screen BingoNotFound(string bingoText)
    {
        return new Screen()
        {
            Text = $"Bingo {bingoText} is not found",
            Action = MessageAction.None,
        };
    }
    
    public static Screen DidYouMean(IReadOnlyList<Domain.Bingo> suggestions, string bingoText, bool canAddBingo)
    {
        var options = suggestions
            .Select(b => Option.ShowBingo(b.BingoId, b.Word.Text.Trim('"')))
            .ToList();

        const int MaxBytes = 64;
        if (canAddBingo && Encoding.UTF8.GetByteCount($"/add {bingoText}") <= MaxBytes)
            options.Add(Option.AddBingo(bingoText, "Add as a new one"));

        options.Add(Option.Skip("No"));

        return new Screen()
        {
            Text = $"Bingo {bingoText} is not found. Did you mean:",
            Options = options,
            Action = MessageAction.None,
        };
    }

    public static Screen QuestionsNotFound()
    {
        return new Screen()
        {
            Text = $"There are no questions for the bingo",
            Action = MessageAction.None,
        };
    }

    public static Screen Retry(string errorText)
    {
        return new Screen()
        {
            Text = errorText,
            Action = MessageAction.None,
        };
    }

    public static Screen QuestionDeleted(string text, BingoId bingoId)
    {
        return new Screen()
        {
            Text = text,
            Options = [
                Option.ShowAQuestion(bingoId, "Yes"),
                Option.Skip("No")
            ],
            Action = MessageAction.Edit,
        };
    }

    public static Screen NoDescription(string text, BingoId bingoId)
    {
        return new Screen()
        {
            Text = text,
            Options = [
                Option.EditDescription(bingoId, "Add a description"),
                Option.ShowAQuestion(bingoId),
                Option.ShowRandomBingo("Next bingo")
            ],
            Action = MessageAction.RemoveButtons,
        };
    }

    public static Screen DescriptionUpdated(string text, BingoId bingoId)
    {
        return new Screen()
        {
            Text = text,
            Options = [
                Option.ShowAQuestion(bingoId),
                Option.Skip("OK")
            ],
            Action = MessageAction.RemoveButtons,
        };
    }
    
    public static Screen AskTheDescription()
    {
        return new Screen()
        {
            Text = "Write the description",
            Action = MessageAction.None,
        };
    }

    public static Screen DescriptionFound(Uri uri, BingoId bingoId)
    {
        return new Screen()
        {
            Text = uri.ToString(),
            Options = [
                Option.ShowAQuestion(bingoId),
                Option.ShowRandomBingo("Next bingo")
            ],
            Action = MessageAction.RemoveButtons,
        };
    }

    public static Screen ShowQuestion(FormattedQuestion question, IReadOnlyList<RichPhoto> photos, bool canRemoveQuestion, BingoId? bingoId, QuestionId gotQuestionId, AdditionalMaterialType? additionalMaterialType)
    {
        Option[] buttons = [];
        if (bingoId is { } bingo)
        {
            buttons = canRemoveQuestion
                ?
                [
                    Option.ShowAQuestion(bingo, "Next question"),
                    Option.DeleteQuestion(bingo, gotQuestionId, "Delete"),
                    Option.ShowRandomBingo("Next bingo")
                ]
                :
                [
                    Option.ShowAQuestion(bingo, "Next question"),
                    Option.ShowRandomBingo("Next bingo")
                ];
        }
        else if (additionalMaterialType != null)
        {
            buttons = [Option.ShowNextQuestionWithAdditionalMaterial("Next", additionalMaterialType.Value), Option.Skip()];
        }
        
        return new Screen
        {
            Text = question.Markdown,
            IsRichMessage = true,
            RichPhotos = photos,
            Action = MessageAction.RemoveButtons,
            Options = buttons
        };
    }

    public static Screen LoadingQuestions() => new Screen(){Text = "Downloading the questions...", Action = MessageAction.Edit};

    public static Screen AllQuestionsHaveBeenAsked(BingoId bingoId)
    {
        return new Screen()
        {
            Text = "All questions have been shown. Would you like to check them again?",
            Options = [Option.RestartQuestionSession(bingoId), Option.Skip("No")],
            Action = MessageAction.Edit,
        };
    }
}