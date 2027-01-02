using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Bingo.Infrastructure.Database;

[Table("bingo_synonyms")]
public class BingoSynonymDb : BaseModel
{
    [PrimaryKey("bingo_id", true)]
    public int BingoId { get; init; }
    
    [PrimaryKey("synonym", true)]
    public string Synonym { get; init; }
    
    [Column("search_query")]
    public string? SearchQuery { get; set; }
}