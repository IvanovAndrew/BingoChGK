using System.Net;
using System.Text.Json;
using Bingo.Application;
using Bingo.Application.SendRandomBingoToActiveSubscribers;
using Bingo.Application.Services;
using Bingo.Infrastructure;
using MediatR;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Telegram.Bot;
using Telegram.Bot.Types;

namespace BingoChGK;

public class AzureFunction(ITelegramUpdateParser telegramUpdateParser, IBotRequestRouter botRouter, IUserService userService, IMediator mediator, ILoggerFactory loggerFactory)
{
    private readonly ILogger _logger = loggerFactory.CreateLogger<AzureFunction>();

    [Function("GetBingoQuestion")]
    public async Task<HttpResponseData> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", "post")] HttpRequestData req,
        FunctionContext executionContext)
    {
        try
        {
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            _logger.LogInformation($"Request is {requestBody}");

            // await telegramBot.SetMyCommandsAsync(
            //     TelegramConstants.Commands.Select(kvp => new BotCommand(kvp.Key, kvp.Value))
            //         .ToArray()
            // );

            Update request = JsonSerializer.Deserialize<Update>(requestBody, JsonBotAPI.Options);

            if (!telegramUpdateParser.TryParse(request, out var botRequest))
            {
                return await CreateResponse(req);
            }

            if (botRequest.ChatId.IsChat)
            {
                _logger.LogInformation($"This is chat {botRequest.ChatId}");
            }

            await userService.EnsureUserExists(botRequest.ChatId, default);

            _logger.LogInformation(
                $"Chat id is {botRequest.ChatId}. Message is {(botRequest.MessageId?.ToString() ?? "<null>")}. Text is {botRequest.Text}");

            IRequest? command = await botRouter.Route(botRequest);

            if (command is not null)
            {
                await mediator.Send(command);
            }
            else
            {
                _logger.LogInformation("Command is empty");
            }
            
            return await CreateResponse(req);
        }
        catch (Exception e)
        {
            _logger.LogError(e.ToString());

            var response = req.CreateResponse(HttpStatusCode.OK); // не 500
            await response.WriteStringAsync("Message was handled");
            return response;
        }
    }

    [Function("GetRandomBingoQuestion")]
    public async Task RunByTimer([TimerTrigger("0 0 6-18/6 * * *")] TimerInfo timerInfo)
    {
        try
        {
            await mediator.Send(new SendRandomBingoToActiveSubscribersCommand(){Today = DateOnly.FromDateTime(DateTime.Today)});
        }
        catch (Exception e)
        {
            _logger.LogError(e.ToString());
        }
    }
    
    [Function("CleanTooOldTrainings")]
    public async Task CleanTooOldTrainings([TimerTrigger("0 0 0 */7 * *")] TimerInfo timerInfo)
    {
        try
        {
            await mediator.Send(new CleanOldTrainingsCommand(){Today = DateOnly.FromDateTime(DateTime.Today)});
        }
        catch (Exception e)
        {
            _logger.LogError(e.ToString());
        }
    }

    private static async Task<HttpResponseData> CreateResponse(HttpRequestData request)
    {
        var response = request.CreateResponse(HttpStatusCode.OK);
        response.Headers.Add("Content-Type", "text/plain; charset=utf-8");

        await response.WriteStringAsync("Message was handled");

        return response;
    }
}