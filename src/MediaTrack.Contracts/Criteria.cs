namespace MediaTrack.Contracts;

public sealed record Criterion(string Key, string Label);

public static class Criteria
{
    public const int MinScore = 1;
    public const int MaxScore = 10;

    private static readonly Criterion Story = new("story", "Story");
    private static readonly Criterion Acting = new("acting", "Acting");
    private static readonly Criterion Visuals = new("visuals", "Visuals");
    private static readonly Criterion Soundtrack = new("soundtrack", "Soundtrack");

    public static IReadOnlyList<Criterion> For(MediaType type) =>
        type switch
        {
            MediaType.Movie =>
            [
                Story,
                Acting,
                Visuals,
                Soundtrack,
                new("rewatchability", "Rewatchability"),
            ],
            MediaType.TvShow =>
            [
                Story,
                Acting,
                Visuals,
                new("consistency", "Consistency"),
                new("rewatchability", "Rewatchability"),
            ],
            MediaType.Book =>
            [
                Story,
                new("characters", "Characters"),
                new("writing", "Writing"),
                new("pacing", "Pacing"),
                new("rereadability", "Rereadability"),
            ],
            MediaType.Game =>
            [
                new("gameplay", "Gameplay"),
                Story,
                Visuals,
                Soundtrack,
                new("replayability", "Replayability"),
            ],
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };

    // Scores are stored as half-stars (1 = 0.5 stars, 10 = 5 stars) so the display scale can change later.
    public static double? OverallStars(IReadOnlyDictionary<string, int> scores) =>
        scores.Count == 0 ? null : Math.Round(scores.Values.Average() / 2, 1);
}
