using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Bingo.Infrastructure.Database;

[Table("subscribers_last_messages")]
public class SubscribersLastMessagesDb : BaseModel
{
    [PrimaryKey("subscriber_id")]
    public long SubscriberId { get; init; }
    
    [Column("message_id")]
    public int MessageId { get; init; }
    
    [Column("last_action")]
    public string LastAction { get; init; }
    
    [Column("timestamp")]
    public DateTime? SendAt { get; init; }
}