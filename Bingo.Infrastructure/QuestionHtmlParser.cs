using System.Globalization;
using Bingo.Domain;
using HtmlAgilityPack;

namespace Bingo.Infrastructure;

public class QuestionHtmlParser
{
    private CultureInfo _cultureInfo = new CultureInfo("ru-RU");
    private const string DateMask = "MMMM yyyy";
    private const string ShortDateMask = "MMM yyyy";
    
    private static readonly Dictionary<string, Action<Question, string>> _handlers = new()
    {
        [Labels.Answer] = (q, v) => q.Answer = v,
        [Labels.AcceptableAnswer] = (q, v) => q.AcceptedAnswer = v,
        [Labels.NotAcceptableAnswer] = (q, v) => q.NotAcceptedAnswer = v,
        [Labels.Comment] = (q, v) => q.Comment = v,
        [Labels.Note] = (q, v) => q.Note = v,
        [Labels.Sources] = (q, v) => q.Sources = [v],
        [Labels.Author] = (q, v) => q.Authors = [v],
    };

    
    public Question Parse(HtmlNode node)
    {
        var question = new Question { Number = -1 };

        foreach (var child in node.ChildNodes.SelectMany(x => x.ChildNodes))
        {
            if (question.Number == -1)
            {
                FillPackageInfo(child, question);
            }
            else
            {
                if (string.IsNullOrEmpty(question.AdditionalMaterialText) && question.AdditionalMaterialPictureUrl == null &&
                    child.InnerText.Contains(Labels.AdditionalMaterial))
                {
                    FillAdditionalMaterial(child, question);
                }
                else
                {
                    FillQuestion(question, child);
                }
            }
        }

        return question;
    }

    private void FillQuestion(Question jsonQuestion, HtmlNode child)
    {
        if (string.IsNullOrEmpty(jsonQuestion.Text))
        {
            jsonQuestion.Text = Escape(child.InnerText);
        }
        else if (!string.IsNullOrEmpty(child.InnerText))
        {
            var nodeWithData = child.FirstChild;

            var data = nodeWithData.ChildNodes.Select(c => c.InnerText).ToList();

            foreach (var info in data)
            {
                var handler = _handlers.FirstOrDefault(h => info.StartsWith(h.Key));
                if (handler.Key != null)
                {
                    var value = Escape(info.Replace(handler.Key, string.Empty));
                    handler.Value(jsonQuestion, value);
                }
            }
        }
    }

    private void FillAdditionalMaterial(HtmlNode node, Question jsonQuestion)
    {
        var img = node.SelectSingleNode(".//div[contains(@class, 'relative') and contains(@class, 'border')]//img");
        if (img != null)
        {
            jsonQuestion.AdditionalMaterialPictureUrl = new Uri(img.GetAttributeValue("src", string.Empty));
            jsonQuestion.AdditionalMaterialText = string.Empty;
        }
        else
        {
            var spans = node.SelectNodes(".//span[not(ancestor::button)]");
            foreach (var span in spans)
            {
                if (span.InnerText.StartsWith(Labels.AdditionalMaterial)) continue;
                
                var text = span.InnerText.Replace(Labels.AdditionalMaterial, string.Empty).Trim();
                jsonQuestion.AdditionalMaterialText = Escape(text);
            }
        }
    }

    private void FillPackageInfo(HtmlNode node, Question jsonQuestion)
    {
        // the first node
        string questionNumberAsAString = node.ChildNodes[0].InnerText.Replace(Labels.Question, string.Empty).Trim();
        jsonQuestion.Number = int.Parse(questionNumberAsAString);

        var grandChildren = node.ChildNodes[1].FirstChild.FirstChild.ChildNodes;

        jsonQuestion.PackTitle = Escape(grandChildren[0].ChildNodes[0].InnerText);
        var dateString = grandChildren[0].ChildNodes[1].InnerText.Trim().Trim('·');
        if (TryParseDate(dateString, out var date))
        {
            jsonQuestion.Date = date;
        }
        
        // var pubDateString = grandChildren[0].ChildNodes[1].InnerText.Trim().Trim('·');
        // if (TryParseDate(pubDateString, out var pubDate))
        // {
        //     jsonQuestion.PublicationDate = pubDate;
        // }
    }

    private string Escape(string s)
    {
        return HtmlEntity.DeEntitize(s).Replace("\r", string.Empty);
    }

    private bool TryParseDate(string s, out DateOnly date)
    {
        string cleanDateStr = s.Trim();

        var result = DateOnly.TryParseExact(
            cleanDateStr, 
            DateMask, 
            _cultureInfo, 
            DateTimeStyles.None,
            out date
        );

        if (!result)
        {
            result = DateOnly.TryParseExact(
                cleanDateStr, 
                ShortDateMask, 
                _cultureInfo, 
                DateTimeStyles.None,
                out date
            );
        }
        
        return result;
    }
}