using System.Text.RegularExpressions;
using MediaTrack.Contracts;

namespace MediaTrack.Api.Tests;

public sealed class CriteriaTests
{
    [Theory]
    [InlineData(MediaType.Movie)]
    [InlineData(MediaType.TvShow)]
    [InlineData(MediaType.Book)]
    [InlineData(MediaType.Game)]
    public void EveryTypeHasFiveUniqueCriteria(MediaType type)
    {
        var keys = Criteria.For(type).Select(c => c.Key).ToList();

        Assert.Equal(5, keys.Distinct().Count());
    }

    [Fact]
    public void OverallIsTheAverageInStarsRoundedToOneDecimal() =>
        Assert.Equal(
            4.2,
            Criteria.OverallStars(
                new Dictionary<string, int>
                {
                    ["a"] = 9,
                    ["b"] = 10,
                    ["c"] = 6,
                }
            )
        );

    [Fact]
    public void OverallIsEmptyWithoutScores() =>
        Assert.Null(Criteria.OverallStars(new Dictionary<string, int>()));

    [Theory]
    [InlineData(MediaType.Movie)]
    [InlineData(MediaType.TvShow)]
    [InlineData(MediaType.Book)]
    [InlineData(MediaType.Game)]
    public void TheWebsiteListsTheSameCriteria(MediaType type)
    {
        var source = File.ReadAllText(
            Path.Combine(RepositoryRoot(), "web", "src", "lib", "criteria.ts")
        );
        var start = source.IndexOf($"{type}: [", StringComparison.Ordinal);
        Assert.True(start >= 0, $"criteria.ts has no list for {type}.");
        var block = source[start..source.IndexOf(']', start)];

        var listed = Regex
            .Matches(block, "key: '([^']*)', label: '([^']*)'")
            .Select(m => new Criterion(m.Groups[1].Value, m.Groups[2].Value));

        Assert.Equal(Criteria.For(type), listed);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory.FullName, "MediaTrack.slnx")))
        {
            directory = directory.Parent
                ?? throw new InvalidOperationException("MediaTrack.slnx was not found.");
        }
        return directory.FullName;
    }
}
