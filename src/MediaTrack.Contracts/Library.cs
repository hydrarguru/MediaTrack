namespace MediaTrack.Contracts;

public sealed record AddToLibraryRequest(
    Guid Id,
    CatalogSource Source,
    string ExternalId,
    MediaType Type,
    LibraryStatus Status
);

public sealed record LibraryEntryResponse(
    Guid Id,
    CatalogItem Item,
    LibraryStatus Status,
    DateTimeOffset UpdatedAt
);
