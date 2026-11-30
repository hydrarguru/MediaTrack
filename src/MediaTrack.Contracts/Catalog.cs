namespace MediaTrack.Contracts;

public sealed record CatalogItem(
    CatalogSource Source,
    string ExternalId,
    MediaType Type,
    string Title,
    int? Year,
    Uri? CoverUrl,
    string? Overview,
    string? Creator = null
);
