using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Bingo.Infrastructure.Database;

[Table("bingo")]
public class BingoDb : BaseModel
{
    [PrimaryKey("id", true)]
    public int Id { get; set; }
    
    [Column("bingo")]
    public string Bingo { get; set; }
    
    [Column("instant_view_url")]
    public string? InstantViewUrl { get; set; }
    
    [Column("search_query")]
    public string? SearchQuery { get; set; }
}