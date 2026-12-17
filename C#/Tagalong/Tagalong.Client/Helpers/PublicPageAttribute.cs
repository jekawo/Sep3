namespace Tagalong.Client.Helpers;

/// <summary>Marks a page that can be opened without logging in.</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class PublicPageAttribute : Attribute
{
}