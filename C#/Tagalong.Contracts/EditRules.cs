namespace Tagalong.Contracts;

/// <summary>
/// Who may change something a member added. Once the owner has deleted their account nobody could
/// change it anymore, so then every member who can see it may. The Java server has the same rules.
/// Shared by the WebApi, which enforces them, and the client, which only hides the edit buttons.
/// </summary>
public static class EditRules
{
    /// <summary>Whether the user may edit something: it is theirs, or its owner has deleted their account.</summary>
    public static bool CanEdit(long userId, long ownerId, bool ownerDeleted) =>
        userId == ownerId || ownerDeleted;

    /// <summary>
    /// An expense has two owners: the one who added it and the one who paid. Once the payer is
    /// deleted, every member may change it if the creator is deleted too, or if the creator does not
    /// share the cost: the Budget page only shows an expense to its payer and those sharing it, so
    /// such a creator could not find it to change it.
    /// </summary>
    /// <param name="createdByShares">True if the creator is one of the people sharing the cost.</param>
    public static bool CanEditExpense(
        long userId, long createdBy, bool createdByDeleted, bool createdByShares,
        long paidBy, bool paidByDeleted) =>
        userId == createdBy || userId == paidBy
        || (paidByDeleted && (createdByDeleted || !createdByShares));
}
