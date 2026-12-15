namespace Tagalong.Contracts;

/// <summary>
/// Who may change something a member added. Once the owner has deleted their account nobody could
/// change it anymore, so then every member who can see it may. The Java server has the same rules.
/// Shared by the WebApi, which enforces them, and the client, which only hides the edit buttons.
/// </summary>
public static class EditRules
{
    public static bool CanEdit(long userId, long ownerId, bool ownerDeleted) =>
        userId == ownerId || ownerDeleted;

    /// <summary>An expense has two owners: the one who added it and the one who paid.</summary>
    public static bool CanEditExpense(
        long userId, long createdBy, bool createdByDeleted, long paidBy, bool paidByDeleted) =>
        userId == createdBy || userId == paidBy || (createdByDeleted && paidByDeleted);
}
