using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace Bingo.Infrastructure.Database;

[Table("subscribers")]
public class SubscriberDb : BaseModel
{
    [PrimaryKey("id", true)]
    public long Id { get; set; }
    
    [Column("is_active")]
    public bool IsActive { get; set; }
    
    [Column("is_admin")]
    public bool IsAdmin { get; set; }
}