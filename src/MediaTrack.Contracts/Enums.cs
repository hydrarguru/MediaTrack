using System.Text.Json.Serialization;

namespace MediaTrack.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<MediaType>))]
public enum MediaType
{
    Movie,
    TvShow,
    Book,
    Game,
}

[JsonConverter(typeof(JsonStringEnumConverter<CatalogSource>))]
public enum CatalogSource
{
    Tmdb,
    Igdb,
    GoogleBooks,
}

[JsonConverter(typeof(JsonStringEnumConverter<LibraryStatus>))]
public enum LibraryStatus
{
    Planned,
    InProgress,
    Completed,
    OnHold,
    Dropped,
}
