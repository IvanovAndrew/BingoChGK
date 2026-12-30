using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Web;
using Bingo.Application.Services;
using Bingo.Application.FetchNewQuestions;
using Bingo.Domain;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace BingoChGK;

public class MiniAppFunction(
    IMediator mediator,
    IUserRepository users,
    IQuestionRepository questionRepository,
    IQuestionService questionService,
    BingoQuestionService questions, ILogger<MiniAppFunction> logger)
{
    [Function("MiniAppGetQuestions")]
    public async Task<IActionResult> Get(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "bingos/{bingoId:int}/questions")] HttpRequest req,
        int bingoId,
        CancellationToken hostToken)
    {
        logger.LogInformation("MiniAppGetQuestions called");
        
        var telegramId = Authenticate(req);
        
        logger.LogInformation("Telegram ID: {telegramId}", telegramId);
        
        if (telegramId is null) return new UnauthorizedResult();
        var userId = new UserId(telegramId.Value);
        var bingo = new BingoId(bingoId);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(hostToken, req.HttpContext.RequestAborted);
        var ct = cts.Token;

        try
        {
            logger.LogInformation("Fetching questions for bingo {bingoId}", bingoId);
            
            var list = await questions.GetQuestionsForBingoAsync(bingo, ct);
            
            logger.LogInformation("Fetched {count} questions for bingo {bingoId}", list.Count, bingoId);
            
            if (list.Count == 0)
            {
                logger.LogInformation("No questions found for bingo {bingoId}, fetching new questions", bingoId);
                
                await mediator.Send(new FetchNewQuestionsCommand { BingoId = bingo }, ct);
                questions.Invalidate(bingo); // an empty list may have been cached
                list = await questions.GetQuestionsForBingoAsync(bingo, ct);
                
                logger.LogInformation("Fetched {count} questions for bingo {bingoId} after fetching new questions", list.Count, bingoId);
            }

            var user = await users.GetUserById(userId, ct);
            var dto = list.OrderBy(_ => _.GotQuestionId.Id).Select(q => ToDto(q));

            return new OkObjectResult(new { canDelete = user?.CanRemoveQuestion == true, questions = dto });
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return new StatusCodeResult(499); // client closed request
        }
        catch (Exception e)
        {
            logger.LogError(e, "Error getting question {e}", e);
            return new ObjectResult(new { error = e.Message }) { StatusCode = 500 };
        }
    }

    [Function("MiniAppTraining")]
    public Task<IActionResult> Training(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "training/{mode}")] HttpRequest req,
        string mode,
        CancellationToken hostToken) =>
        Respond(req, hostToken, async ct =>
        {
            Task<IReadOnlyList<Question>>? search = mode switch
            {
                "additional" => questionService.GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType.Any, ct),
                "images" => questionService.GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType.OnlyImages, ct),
                "texts" => questionService.GetLastQuestionsWithAdditionalMaterial(AdditionalMaterialType.OnlyText, ct),
                "paired_consonants" => questionService.GetQuestionsWithKeywords(Keywords.PairedConsonants, DateOnly.FromDateTime(DateTime.Today), ct),
                "small_change" => questionService.GetQuestionsWithKeywords(Keywords.SmallQuestionChange, DateOnly.FromDateTime(DateTime.Today), ct),
                "anagram" => questionService.GetQuestionsWithAnagram(ct),
                _ => null
            };

            if (search is null) return new NotFoundResult();

            var list = await search;
            return new OkObjectResult(new { canDelete = false, questions = list.Select(q => ToDto(q)) });
        });

    [Function("MiniAppLink")]
    public Task<IActionResult> Link(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "link")] HttpRequest req,
        CancellationToken hostToken) =>
        Respond(req, hostToken, async ct =>
        {
            var first = req.Query["first"].ToString().Replace("\"", "").Trim();
            var second = req.Query["second"].ToString().Replace("\"", "").Trim();

            if (new[] { first, second }.Any(w => w.Length is < 2 or > 60 || w.StartsWith('/')))
                return new BadRequestObjectResult(new { error = "Enter two words, 2 to 60 characters each." });

            var list = await questionService.GetLinkedQuestions(first, second, ct);
            return new OkObjectResult(new { canDelete = false, questions = list.Select(r => ToDto(r.Question, r.Split)) });
        });

    private async Task<IActionResult> Respond(HttpRequest req, CancellationToken hostToken,
        Func<CancellationToken, Task<IActionResult>> action)
    {
        if (Authenticate(req) is null) return new UnauthorizedResult();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(hostToken, req.HttpContext.RequestAborted);
        try
        {
            return await action(cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            return new StatusCodeResult(499);
        }
        catch (Exception e)
        {
            logger.LogError(e, "Mini app request failed: {Path}", req.Path);
            return new ObjectResult(new { error = e.Message }) { StatusCode = 500 };
        }
    }

    private static object ToDto(Question q, bool? split = null) => new
    {
        id = q.GotQuestionId.Id,
        q.PackTitle, q.Date, q.Number, q.Text,
        q.AdditionalMaterialText, q.AdditionalMaterialPictureUrl,
        q.Answer, q.AcceptedAnswer, q.NotAcceptedAnswer,
        q.Comment, q.CommentPictureUrl, q.Authors, q.Sources,
        split
    };

    [Function("MiniAppDeleteQuestion")]
    public async Task<IActionResult> Delete(
        [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "bingos/{bingoId:int}/questions/{questionId:int}")] HttpRequest req,
        int bingoId, int questionId,
        CancellationToken ct)
    {
        logger.LogInformation("MiniAppDeleteQuestion called");
        
        var telegramId = Authenticate(req);
        
        logger.LogInformation("Telegram ID: {telegramId}", telegramId);
        
        if (telegramId is null) return new UnauthorizedResult();

        var user = await users.GetUserById(new UserId(telegramId.Value), ct);
        if (user?.CanRemoveQuestion != true) return new StatusCodeResult(403);

        // The write itself is not cancellable: a half-known result is worse than a finished delete.
        // Not DeleteQuestionCommand: its event sends a "Continue?" message to the chat.
        if (!await questionRepository.DeleteQuestionFromBingo(new QuestionId(questionId), new BingoId(bingoId)))
            return new NotFoundResult();

        questions.Invalidate(new BingoId(bingoId));
        return new NoContentResult();
    }

    // https://core.telegram.org/bots/webapps#validating-data-received-via-the-mini-app
    private static long? Authenticate(HttpRequest req)
    {
        var header = req.Headers.Authorization.ToString();
        if (!header.StartsWith("tma ")) return null;

        var data = HttpUtility.ParseQueryString(header[4..]);
        var hash = data["hash"];
        if (hash is null) return null;

        var checkString = string.Join('\n', data.AllKeys
            .Where(k => k != "hash")
            .Order(StringComparer.Ordinal)
            .Select(k => $"{k}={data[k]}"));

        var token = Environment.GetEnvironmentVariable("token")!;
        var secret = HMACSHA256.HashData("WebAppData"u8.ToArray(), Encoding.UTF8.GetBytes(token));
        var expected = Convert.ToHexString(HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(checkString)));

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.ASCII.GetBytes(expected.ToLowerInvariant()), Encoding.ASCII.GetBytes(hash)))
            return null;

        if (!long.TryParse(data["auth_date"], out var authDate) ||
            DateTimeOffset.UtcNow.ToUnixTimeSeconds() - authDate > 86400)
            return null;

        using var tgUser = JsonDocument.Parse(data["user"] ?? "{}");
        return tgUser.RootElement.TryGetProperty("id", out var id) ? id.GetInt64() : null;
    }
}
