namespace Tagalong.Client.Services;

/// TEMPORARY until login is implemented – replace with the real logged-in user.
public class CurrentUser
{
    public int Id { get; } = 1;              // TODO: from the auth state / login response
    public string Name { get; } = "Katalina Haritova";
}
