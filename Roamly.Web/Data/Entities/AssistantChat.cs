using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Roamly.Web.Data.Entities;

/// <summary>One saved conversation with the assistant. Only its owner can read, rename or delete it.</summary>
[Table("AssistantChats", Schema = "roamly")]
[Index(nameof(AccountId), nameof(UpdatedUtc))]
public sealed class AssistantChat
{
    public Guid Id { get; set; }
    public Guid AccountId { get; set; }
    public Account Account { get; set; } = null!;
    [MaxLength(80)] public string Title { get; set; } = null!;
    public DateTime UpdatedUtc { get; set; }
    [ForeignKey(nameof(AssistantMessage.ChatId))] public List<AssistantMessage> Messages { get; set; } = [];
}

[Table("AssistantMessages", Schema = "roamly")]
public sealed class AssistantMessage
{
    public long Id { get; set; }
    public Guid ChatId { get; set; }
    public bool FromUser { get; set; }
    [MaxLength(4000)] public string Text { get; set; } = null!;
    [MaxLength(120)] public string? HotelArea { get; set; }
}
