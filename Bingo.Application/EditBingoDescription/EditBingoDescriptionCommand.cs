using Bingo.Domain;
using MediatR;

namespace Bingo.Application.EditBingoDescription;

public class EditBingoDescriptionCommand : IRequest
{
    public UserId ChatId { get; init; }
    public int MessageId { get; init; }
    public BingoId BingoId { get; init; }
    public string Description { get; init; }
}