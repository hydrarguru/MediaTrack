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
}
