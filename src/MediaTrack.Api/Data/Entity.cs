namespace MediaTrack.Api.Data;

public abstract class Entity
{
    public Guid Id { get; init; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
