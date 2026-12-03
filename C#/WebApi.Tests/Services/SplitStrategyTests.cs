using Tagalong.Contracts.Request;
using WebApi.Services.Splitting;

namespace WebApi.Tests.Services;

public class SplitStrategyTests
{
    private static CreateExpenseRequest Expense(decimal amount, params long[] participantIds) =>
        new() { Title = "Dinner", Amount = amount, ParticipantIds = [.. participantIds] };

    // TotalSplit

    [Fact]
    public void Total_GivesLeftoverOreToTheFirstPeople()
    {
        var shares = new TotalSplit().CalculateShares(Expense(620m, 1, 2, 3));

        Assert.Equal(206.67m, shares[1]);
        Assert.Equal(206.67m, shares[2]);
        Assert.Equal(206.66m, shares[3]);
    }

    [Theory]
    [InlineData(620, 3)]
    [InlineData(100, 3)]
    [InlineData(0.01, 3)]
    [InlineData(1000, 7)]
    [InlineData(99.99, 4)]
    public void Total_SharesAddUpExactlyToTheAmount(decimal amount, int people)
    {
        var ids = Enumerable.Range(1, people).Select(id => (long)id).ToArray();

        var shares = new TotalSplit().CalculateShares(Expense(amount, ids));

        Assert.Equal(people, shares.Count);
        Assert.Equal(amount, shares.Values.Sum());
    }

    [Fact]
    public void Total_LessThanAnOrePerPersonGivesZeroToSome()
    {
        var shares = new TotalSplit().CalculateShares(Expense(0.01m, 1, 2, 3));

        Assert.Equal([0.01m, 0m, 0m], shares.Values);
    }

    [Fact]
    public void Total_OnePersonPaysEverything() =>
        Assert.Equal(620m, Assert.Single(new TotalSplit().CalculateShares(Expense(620m, 5))).Value);

    // PerPersonSplit

    [Fact]
    public void PerPerson_EveryoneGetsTheAmount()
    {
        var shares = new PerPersonSplit().CalculateShares(Expense(100m, 1, 2, 3));

        Assert.All(shares.Values, share => Assert.Equal(100m, share));
        Assert.Equal(300m, shares.Values.Sum());
    }

    [Fact]
    public void PerPerson_RoundsToWholeOre() =>
        Assert.Equal(100m, new PerPersonSplit().CalculateShares(Expense(99.999m, 1))[1]);
}
