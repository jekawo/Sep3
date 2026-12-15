package tagalong.dao;

// The username shown for another user. A deleted account's username is only a placeholder,
// so its name ("Deleted user") is shown instead.
final class UserNames
{
  private UserNames()
  {
  }

  // SQL for the users table under the given alias, e.g. shownUsername("u").
  static String shownUsername(String alias)
  {
    return "CASE WHEN " + alias + ".deleted_at IS NULL THEN " + alias + ".username ELSE "
        + alias + ".name END";
  }
}
