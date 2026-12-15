using Tagalong.Contracts;

namespace WebApi.Tests.Helpers;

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
    [InlineData(Me, false, Payer, false, true)]
    [InlineData(Owner, false, Me, false, true)]
    // Someone else's.
    [InlineData(Owner, false, Payer, false, false)]
    // Only one of the two deleted: the other one still owns it.
    [InlineData(Owner, true, Payer, false, false)]
    [InlineData(Owner, false, Payer, true, false)]
    // Both deleted.
    [InlineData(Owner, true, Payer, true, true)]
    public void CanEditExpense_OwnersOrAnyoneOnceBothAreDeleted(
        long createdBy, bool createdByDeleted, long paidBy, bool paidByDeleted, bool expected)
    {
        Assert.Equal(expected, EditRules.CanEditExpense(Me, createdBy, createdByDeleted, paidBy, paidByDeleted));
    }
}
