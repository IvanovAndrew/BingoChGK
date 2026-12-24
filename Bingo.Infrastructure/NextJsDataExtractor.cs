namespace Bingo.Infrastructure;

public static class NextJsDataExtractor
{
    internal static string ExtractDataField(string content, Marker marker)
    {
        var enescaped = UnescapeNextJsString(content);
        int wordIndex = enescaped.LastIndexOf(marker.Word, StringComparison.InvariantCultureIgnoreCase);
        if (wordIndex == -1) return string.Empty;

        int startIndex = enescaped.IndexOf(marker.OpeningBracket, wordIndex);
        if (startIndex == -1) return string.Empty;

        int bracketCount = 0;
        for (int i = startIndex; i < enescaped.Length; i++)
        {
            if (enescaped[i] == marker.OpeningBracket) bracketCount++;
            else if (enescaped[i] == marker.ClosingBracket) bracketCount--;

            if (bracketCount == 0)
            {
                string rawJson = enescaped.Substring(startIndex, i - startIndex + 1);

                return rawJson;
            }
        }

        return string.Empty;
    }
    
    private static string UnescapeNextJsString(string val)
    {
        if (string.IsNullOrEmpty(val)) return val;
    
        return val
            .Replace("\\\\\\\"", "\"")
            .Replace("\\\"", "\"")
            .Replace("\\\\", "\\");
    }
}