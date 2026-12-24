namespace Bingo.Domain;

public interface IQuestionTrainingRepository
{
    QuestionTrainingSession? GetQuestionTrainingSession(UserId chatId, BingoId bingoId);
    QuestionTrainingSession? GetQuestionTrainingSession(UserId requestChatId, AdditionalMaterialType materialType);
    QuestionTrainingSession? GetQuestionWithKeyword(UserId chatId, string keyword);
    void SaveQuestionTrainingSession(QuestionTrainingSession session, BingoId bingoId);
    void SaveQuestionTrainingSession(QuestionTrainingSession session, AdditionalMaterialType materialType);
    void SaveQuestionWithKeyword(QuestionTrainingSession session, string keyword);
}