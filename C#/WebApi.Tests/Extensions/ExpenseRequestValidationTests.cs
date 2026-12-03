using Microsoft.AspNetCore.Mvc.ModelBinding;
using Tagalong.Contracts.Request;
using WebApi.Extensions;

namespace WebApi.Tests.Extensions;

public class ExpenseRequestValidationTests
{
    private readonly ModelStateDictionary _modelState = new();

    private static CreateExpenseRequest ValidExpense() => new()
    {
        Title = "Train tickets",
        Amount = 620m,
        SplitType = SplitType.Total,
        Date = new DateOnly(2026, 12, 5),
        PaidBy = 1,
        ParticipantIds = [1, 2, 3]
    };

    private void AssertOnlyError(bool valid, string key)
    {
        Assert.False(valid);
        Assert.Equal(key, Assert.Single(_modelState.Keys));
    }

    [Fact]
    public void AcceptsValidExpense() => Assert.True(ValidExpense().Validate(_modelState));

    [Fact]
    public void ReportsEveryMissingField()
    {
        Assert.False(new CreateExpenseRequest().Validate(_modelState));
        Assert.Equal(["Amount", "Date", "PaidBy", "ParticipantIds", "SplitType", "Title"], _modelState.Keys.Order());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(10.555)]
    public void RejectsBadAmount(decimal amount)
    {
        var request = ValidExpense();
        request.Amount = amount;

        AssertOnlyError(request.Validate(_modelState), "Amount");
    }

    [Fact]
    public void RejectsUnknownSplitType()
    {
        var request = ValidExpense();
        request.SplitType = (SplitType)7;

        AssertOnlyError(request.Validate(_modelState), "SplitType");
    }

    [Fact]
    public void RejectsTheSamePersonTwice()
    {
        var request = ValidExpense();
        request.ParticipantIds = [1, 2, 2];

        AssertOnlyError(request.Validate(_modelState), "ParticipantIds");
    }
}
