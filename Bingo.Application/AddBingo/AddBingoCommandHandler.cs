using Bingo.Application.Services;
using Bingo.Domain;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Bingo.Application.AddBingo;

public class AddBingoCommandHandler(
    IBingoService bingoService,
    IQuestionService questionService,
    IBingoIdGenerator idGenerator,
    IUnitOfWork unitOfWork,
    IChatUI chatUi,
    ILogger<AddBingoCommandHandler> logger)
    : IRequestHandler<AddBingoCommand>
{
    public async Task Handle(AddBingoCommand command, CancellationToken cancellationToken)
    {
        logger.LogInformation($"{nameof(AddBingoCommandHandler)} started");

        var nextId = await idGenerator.Next(cancellationToken);
        var bingoWord = BingoWord.Create(command.Text);
        var newBingo = Domain.Bingo.Create(nextId, bingoWord, command.ChatId);

        logger.LogInformation($"Bingo {newBingo.Word} has been created. Id is {newBingo.Id}");
        
        await bingoService.SaveBingo(newBingo, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);
        
        await chatUi.Send(command.ChatId, Screen.LoadingQuestions(), cancellationToken: cancellationToken);

        var questionsToAdd = await questionService.SearchQuestions(newBingo.EffectiveQuery, cancellationToken: cancellationToken);
        if (questionsToAdd.Count != 0)
        {
            newBingo.AttachQuestions(questionsToAdd.Select(q => q.GotQuestionId).ToList());
            await unitOfWork.CommitAsync(cancellationToken);
        }

        var text = $"{questionsToAdd.Count} question(s) for {bingoWord} have been added";
        await chatUi.Send(command.ChatId, Screen.QuestionsDownloaded(text, newBingo.BingoId), cancellationToken);
    }
}