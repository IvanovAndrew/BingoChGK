namespace Bingo.Domain;

public record TrainingContext(BingoId? BingoId, AdditionalMaterialType? AdditionalMaterialType = null)
{
    public static TrainingContext Bingo(BingoId bingoId)
    {
        return new TrainingContext(bingoId, null);
    }

    // A keyword session belongs neither to a bingo nor to an additional material type
    public static TrainingContext Keywords()
    {
        return new TrainingContext(null, null);
    }

    public static TrainingContext AdditionalMaterial(AdditionalMaterialType requestAdditionalMaterialType)
    {
        return new TrainingContext(null, requestAdditionalMaterialType);
    }

    
}
