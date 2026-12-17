package tagalong.server;

// Who may change something a member added. Once the owner has deleted their account nobody
// could change it anymore, so then every member who can see it may.
final class EditRules
{
  private EditRules()
  {
  }

  /** Whether the user may edit something: it is theirs, or its owner has deleted their account. */
  static boolean canEdit(long userId, long ownerId, boolean ownerDeleted)
  {
    return userId == ownerId || ownerDeleted;
  }

  // An expense has two owners: the one who added it and the one who paid. Once the payer is
  // deleted, every member may change it if the creator is deleted too, or if the creator does not
  // share the cost: the Budget page only shows an expense to its payer and those sharing it, so
  // such a creator could not find it to change it.
  static boolean canEditExpense(long userId, long createdBy, boolean createdByDeleted,
      boolean createdByShares, long paidBy, boolean paidByDeleted)
  {
    return userId == createdBy || userId == paidBy
        || (paidByDeleted && (createdByDeleted || !createdByShares));
  }
}
