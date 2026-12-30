namespace Bingo.Application;

public static class CommandConstants
{
    public static IReadOnlyDictionary<string, string> Commands = new Dictionary<string, string>()
    {
        ["/info"] = "Show the list of available commands",
        ["/subscribe"] = "Receive a random bingo every 6 hours (except at night)",
        ["/unsubscribe"] = "Unsubscribe from receiving random bingo",
        ["/random"] = "Get a random bingo fact",
        ["/train"] = "Open the training mini app",
        ["/additional"] = "Get a random question with an additional material",
        ["/additional_image"] = "Get a random question with an additional material (only images)",
        ["/additional_text"] = "Get a random question with an additional material (only texts)",
        ["/paired_consonants"] = "Get a random question with paired consonants in the answer",
        ["/small_change"] = "Get a random question with a small change in the text",
    };
}