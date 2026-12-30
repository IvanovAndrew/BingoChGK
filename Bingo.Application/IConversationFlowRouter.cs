using Bingo.Application.DeleteQuestion;
using Bingo.Application.EditBingoDescription;
using Bingo.Application.GetBingoDescription;
using Bingo.Application.GetBingoQuestion;
using Bingo.Application.GetQuestionWithAdditionalMaterial;
using Bingo.Application.Info;
using Bingo.Application.RandomBingoDescription;
using Bingo.Application.Subscribe;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application;

public record BotRequest(
    UserId ChatId,
    int? MessageId,
    string Text
);

public interface IBotRequestRouter
{
    Task<IRequest?> Route(BotRequest request);
}

public sealed class BotRequestRouter(
    IConversationFlowManager flow,
    ICommandRouter commandRouter,
    ILogger<BotRequestRouter> logger) : IBotRequestRouter
{
    public async Task<IRequest?> Route(BotRequest request)
    {
        string prefix = string.Empty;

        string fullText = request.Text ?? string.Empty;
        if (!string.IsNullOrEmpty(prefix))
        {
            logger.LogInformation($"Prefix is {prefix}");
            fullText = $"{prefix} {request.Text}";
        }

        var arr = fullText.Split(" ");

        var textCommand = arr[0].Trim();
        string parameter = !string.IsNullOrEmpty(arr[0])? fullText.Replace(arr[0], "").Trim() : string.Empty;
        
        logger.LogInformation($"Command is {request.Text} Parameter is {parameter}");
        string? stepCommand = null;
        
        if (!string.IsNullOrWhiteSpace(request.Text) && !request.Text.StartsWith("/"))
        {
            (stepCommand, var bingoId) = await flow.GetStepAsync(request.ChatId);
                
            logger.LogInformation($"Step command: {stepCommand} BingoId {bingoId}");
                
            if (!string.IsNullOrEmpty(stepCommand))
            {
                switch (stepCommand)
                {
                    case "/editdescription":
                        var command = new EditBingoDescriptionCommand
                        {
                            ChatId = request.ChatId,
                            MessageId = request.MessageId ?? 0,
                            BingoId = bingoId,
                            Description = request.Text
                        };
                        await flow.ClearStepAsync(request.ChatId);
                        
                        return command;
                        break;
                }
            }
        }
        
        var parameters = Screen.Extract(request.Text);
        parameters = parameters with { Today = DateOnly.FromDateTime(DateTime.Today) };
        
        return commandRouter.Route(request, parameters);
    }
}

public record RequestParameters
{
    public BingoId BingoId { get; init; }
    public QuestionId QuestionId { get; init; }
    public DateOnly Today { get; init; }
}

public interface ICommandRouter
{
    IRequest? Route(BotRequest request, RequestParameters parameters);
}

public class CommandRouter(ILogger<CommandRouter> logger) : ICommandRouter
{
    private Dictionary<string, Func<BotRequest, RequestParameters, IRequest>> _commands =
        new()
        {
            ["/add"] = (request, parameters) => new AddBingo.AddBingoCommand()
                { ChatId = request.ChatId, Text = request.Text.Replace("/add", string.Empty).Trim() }, 
            
            ["/bingo"] = (request, parameters) => new GetBingoDescriptionCommand()
                { ChatId = request.ChatId, Text = request.Text.Replace("/bingo", string.Empty).Trim() }, 
            
            ["/show"] = (request, parameters) => new GetBingoDescriptionCommand() { ChatId = request.ChatId, BingoId = parameters.BingoId },
            ["/question"] = (request, parameters) => new GetBingoQuestionCommand(){ChatId = request.ChatId, BingoId = parameters.BingoId, Today = parameters.Today},
            ["/deletequestion"] = (request, parameters) => new RemoveQuestionCommand(){ChatId = request.ChatId, BingoID = parameters.BingoId, QuestionID = parameters.QuestionId},
            ["/restartquestionsession"] = (request, parameters) => new RestartQuestionTrainingCommand(){ChatId = request.ChatId, BingoID = parameters.BingoId},
            
            ["/random"] = (request, parameters) => new RandomBingoInfoCommand(){ChatId = request.ChatId, Today = parameters.Today},
            
            ["/editdescription"] = (request, parameters) => new StartAddDescriptionCommand(){ChatId = request.ChatId, MessageId = (int)request.MessageId, BingoId = parameters.BingoId},
            
            ["/additional"] = (request, parameters) => new GetQuestionWithAdditionalMaterialCommand() { ChatId = request.ChatId, Today = parameters.Today },
            ["/additional_image"] = (request, parameters) => new GetQuestionWithAdditionalMaterialCommand() { ChatId = request.ChatId, Today = parameters.Today, AdditionalMaterialType = AdditionalMaterialType.OnlyImages },
            ["/additional_text"] = (request, parameters) => new GetQuestionWithAdditionalMaterialCommand() { ChatId = request.ChatId, Today = parameters.Today, AdditionalMaterialType =  AdditionalMaterialType.OnlyText },
            
            ["/paired_consonants"] = (request, parameters) => new GetQuestionWithAKeywordCommand() { ChatId = request.ChatId, Today = parameters.Today, Keyword = Keywords.PairedConsonants},
            ["/small_change"] = (request, parameters) => new GetQuestionWithAKeywordCommand() { ChatId = request.ChatId, Today = parameters.Today, Keyword = Keywords.SmallQuestionChange},

            ["/train"] = (request, parameters) => new SendTrainingCommand() { ChatId = request.ChatId },

            ["/subscribe"] = (request, parameters) => new SubscribeCommand() { ChatId = request.ChatId },
            ["/unsubscribe"] = (request, parameters) => new UnsubscribeCommand() { ChatId = request.ChatId },
            
            ["/start"] = (request, parameters) => new SendInfoCommand(){ChatId = request.ChatId},
            ["/info"] = (request, parameters) => new SendInfoCommand(){ChatId = request.ChatId},
            
            ["/skip"] = (request, parameters) => new ChangeLastSentMessageCommand {ChatId = request.ChatId},
        };
    
    public IRequest? Route(BotRequest request, RequestParameters requestParameters)
    {
        logger.LogInformation($"Route is {request.Text}. Parameters are {requestParameters}");

        var textCommand = request.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).First();
        
        logger.LogInformation($"Text command is {textCommand}");
        
        if (_commands.TryGetValue(textCommand, out var command))
        {
            return command(request, requestParameters);
        }

        if (!textCommand.StartsWith("/"))
        {
            return _commands["/bingo"](request, requestParameters);
        }
        
        logger.LogInformation($"Command is not found");
        
        return null;
    }
}