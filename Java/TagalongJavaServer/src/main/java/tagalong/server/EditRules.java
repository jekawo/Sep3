package tagalong.server;

// Who may change something a member added. Once the owner has deleted their account nobody
// could change it anymore, so then every member who can see it may.
final class EditRules
{
  private EditRules()
  {
  }

  static boolean canEdit(long userId, long ownerId, boolean ownerDeleted)
  {
    return userId == ownerId || ownerDeleted;
  }

  // An expense has two owners: the one who added it and the one who paid.
  static boolean canEditExpense(long userId, long createdBy, boolean createdByDeleted,
      long paidBy, boolean paidByDeleted)
  {
    return userId == createdBy || userId == paidBy
        || (createdByDeleted && paidByDeleted);
  }
}
