using Tagalong.Contracts;

namespace WebApi.Tests.Helpers;

/// <summary>Tests for EditRules.</summary>
public class EditRulesTests
{
    private const long Me = 1;
    private const long Owner = 2;
    private const long Payer = 3;

    [Theory]
    [InlineData(Me, false, true)]
    [InlineData(Owner, false, false)]
    [InlineData(Owner, true, true)]
    public void CanEdit_OwnerOrAnyoneOnceTheOwnerIsDeleted(long ownerId, bool ownerDeleted, bool expected)
    {
        Assert.Equal(expected, EditRules.CanEdit(Me, ownerId, ownerDeleted));
    }

    [Theory]
    // Added it or paid it.
    [InlineData(Me, false, true, Payer, false, true)]
    [InlineData(Me, false, false, Payer, false, true)]
    [InlineData(Owner, false, true, Me, false, true)]
    // Someone else's.
    [InlineData(Owner, false, true, Payer, false, false)]
    [InlineData(Owner, false, false, Payer, false, false)]
    // The creator is deleted: the payer still owns it.
    [InlineData(Owner, true, true, Payer, false, false)]
    [InlineData(Owner, true, false, Payer, false, false)]
    // The payer is deleted and the creator shares the cost: the creator still owns it.
    [InlineData(Owner, false, true, Payer, true, false)]
    // The payer is deleted and the creator doesn't share the cost, so can't see it on the Budget page.
    [InlineData(Owner, false, false, Payer, true, true)]
    // Both deleted.
    [InlineData(Owner, true, true, Payer, true, true)]
    [InlineData(Owner, true, false, Payer, true, true)]
    public void CanEditExpense_OwnersOrAnyoneOnceNoOwnerCanReachIt(
        long createdBy, bool createdByDeleted, bool createdByShares, long paidBy, bool paidByDeleted,
        bool expected)
    {
        Assert.Equal(expected, EditRules.CanEditExpense(
            Me, createdBy, createdByDeleted, createdByShares, paidBy, paidByDeleted));
    }
}
