namespace Roamly.Web.Data.Entities;

public sealed class LocalHostProfile
{
    public Guid Id { get; set; }
    public int PlaceId { get; set; }
    public string? TraditionalDishes { get; set; }
    public string? ProfileNotes { get; set; }
    public bool AcceptingRequests { get; set; } = true;
}
