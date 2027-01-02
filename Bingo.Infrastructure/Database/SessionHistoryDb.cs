using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Bingo.Infrastructure.Database;

[Table("history")]
public class SessionHistoryDb : BaseModel
{
    [PrimaryKey("subscriber_id", true)]
    public long SubscriberId { get; init; }
    
    [PrimaryKey("bingo_id", true)]
    public int BingoId { get; init; }
    
    [Column("last_shown_date")]
    public DateTime LastShownDate { get; init; }
}