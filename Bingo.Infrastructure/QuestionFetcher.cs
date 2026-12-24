using System.Text;
using System.Text.RegularExpressions;

namespace Bingo.Infrastructure;

public class QuestionFetcher
{
    public static string? ExtractQuestionJson(string html, int questionId)
    {
        var chunkPattern = new Regex(@"self\.__next_f\.push\(\[1,""(.*?)""\]\)", RegexOptions.Singleline);

        var sb = new StringBuilder();
        foreach (Match m in chunkPattern.Matches(html))
            sb.Append(Regex.Unescape(m.Groups[1].Value));
        var combined = sb.ToString();

        // ищем именно "question":{"id":<questionId>, а не первый попавшийся
        var key = $"\"question\":{{\"id\":{questionId},";
        var keyPos = combined.IndexOf(key, StringComparison.Ordinal);
        if (keyPos == -1)
            return null;

        var objStart = keyPos + "\"question\":".Length;
        var questionJson = ExtractBalanced(combined, objStart);
        if (questionJson == null)
            return null;

        // tour бывает ссылкой "$5:props:..." - тогда берём объект tour, который идёт после вопроса
        if (Regex.IsMatch(questionJson, @"""tour""\s*:\s*""\$[^""]*"""))
        {
            var tourJson = ExtractObjectByKey(combined.Substring(objStart), "\"tour\":{\"id\":");
            if (tourJson != null)
            {
                questionJson = Regex.Replace(
                    questionJson,
                    @"""tour""\s*:\s*""\$[^""]*""",
                    _ => $"\"tour\":{tourJson}");
            }
        }

        return ResolveTextRefs(questionJson, combined);
    }
    
        /// <summary>
    /// Извлекает JSON-массив вопросов со страницы поиска
    /// ("initialData":{"questions":[...]}).
    /// </summary>
    public static string? ExtractQuestionsArrayJson(string html)
    {
        var chunkPattern = new Regex(
            @"self\.__next_f\.push\(\[1,""(.*?)""\]\)",
            RegexOptions.Singleline
        );

        var combined = string.Empty;
        foreach (Match m in chunkPattern.Matches(html))
            combined += Regex.Unescape(m.Groups[1].Value);

        string? arrayJson = ExtractBalancedByKey(combined, "\"questions\":[", '[', ']');
        if (arrayJson == null)
            return null;

        return ResolveTextRefs(arrayJson, combined);
    }

    private static string? ExtractBalancedByKey(string src, string key, char open, char close)
    {
        int keyPos = src.IndexOf(key, StringComparison.Ordinal);
        if (keyPos == -1)
            return null;

        // key заканчивается открывающей скобкой (например "\"questions\":[")
        int objStart = keyPos + key.Length - 1;
        return ExtractBalanced(src, objStart, open, close);
    }

    // было: private static string? ExtractBalanced(string src, int start)
    // добавляем необязательные параметры скобок, поведение по умолчанию не меняется
    private static string? ExtractBalanced(string src, int start, char open = '{', char close = '}')
    {
        int depth = 0;
        bool inString = false;
        bool escape = false;

        for (int i = start; i < src.Length; i++)
        {
            char c = src[i];

            if (escape) { escape = false; continue; }
            if (c == '\\' && inString) { escape = true; continue; }
            if (c == '"') { inString = !inString; continue; }
            if (inString) continue;

            if (c == open) depth++;
            else if (c == close)
            {
                depth--;
                if (depth == 0)
                    return src.Substring(start, i - start + 1);
            }
        }

        return null;
    }

    // Ищет ключ в тексте и возвращает JSON-объект-значение.
    // afterKey — сколько символов пропустить после начала ключа, чтобы попасть на '{'.
    private static string? ExtractObjectByKey(string src, string key)
    {
        int searchFrom = 0;

        while (true)
        {
            int keyPos = src.IndexOf(key, searchFrom, StringComparison.Ordinal);
            if (keyPos == -1)
                return null;

            // Позиция открывающей скобки объекта — это символ '{' прямо в key
            int objStart = src.IndexOf('{', keyPos + key.IndexOf('{'));
            if (objStart == -1)
                return null;

            string? candidate = ExtractBalanced(src, objStart);
            if (candidate == null)
                return null;

            // Для "tour" убеждаемся, что объект содержит поле "number" —
            // это отличает его от {"id":N,"name":...} авторов/редакторов
            if (key.StartsWith("\"tour\"") && !candidate.Contains("\"number\""))
            {
                searchFrom = keyPos + 1;
                continue;
            }

            // Для "question" убеждаемся, что есть поле "text"
            if (key.StartsWith("\"question\"") && !candidate.Contains("\"text\""))
            {
                searchFrom = keyPos + 1;
                continue;
            }

            return candidate;
        }
    }

    // Вырезает сбалансированный JSON-объект начиная с позиции start
    private static string? ExtractBalanced(string src, int start)
    {
        int depth = 0;
        bool inString = false;
        bool escape = false;

        for (int i = start; i < src.Length; i++)
        {
            char c = src[i];

            if (escape)
            {
                escape = false;
                continue;
            }

            if (c == '\\' && inString)
            {
                escape = true;
                continue;
            }

            if (c == '"')
            {
                inString = !inString;
                continue;
            }

            if (inString) continue;

            if (c == '{') depth++;
            else if (c == '}')
            {
                depth--;
                if (depth == 0)
                    return src.Substring(start, i - start + 1);
            }
        }

        return null;
    }

    /// <summary>
    /// Заменяет строковые ссылки вида "$18" на реальный текст из текстовых чанков.
    /// Чанки имеют формат: 18:T797,текст здесь...
    /// где 797 — длина текста в байтах UTF-8.
    /// </summary>
    private static string ResolveTextRefs(string json, string combined)
    {
        byte[] combinedBytes = Encoding.UTF8.GetBytes(combined);

        return Regex.Replace(json, @"""(\$([0-9a-f]+))""", match =>
        {
            string refKey = match.Groups[2].Value;

            var textChunk = new Regex(
                $@"(?:^|\n){Regex.Escape(refKey)}:T[0-9]+,"
            );

            var cm = textChunk.Match(combined);
            if (!cm.Success)
                return match.Value;

            var lenMatch = Regex.Match(cm.Value, @":T([0-9]+),");
            if (!lenMatch.Success)
                return match.Value;

            int byteLen = int.Parse(lenMatch.Groups[1].Value);

            int charStart = cm.Index + cm.Length;
            int byteStart = Encoding.UTF8.GetByteCount(combined, 0, charStart);

            if (byteStart + byteLen > combinedBytes.Length)
                return match.Value;

            // Ищем конец текстового блока: следующий маркер вида "\nNN:" или конец строки
            // Текст идёт от charStart до следующего \nNN: где NN — число
            var nextMarker = new Regex(@"\n[0-9a-f]+:[A-Z\[\""$]");
            var nm = nextMarker.Match(combined, charStart);

            string text;
            if (nm.Success)
                text = combined.Substring(charStart, nm.Index - charStart);
            else
                text = combined.Substring(charStart);

            // Стрипаем HTML-теги (второй чанк может содержать <span class="hl">)
            text = Regex.Replace(text, @"<[^>]+>", "");

            string escaped = text
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\n", "\\n")
                .Replace("\r", "\\r")
                .Replace("\t", "\\t");

            return $"\"{escaped}\"";
        });
    }
}
