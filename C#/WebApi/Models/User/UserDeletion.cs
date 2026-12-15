namespace WebApi.Models.User;

/// <summary>What a deleted user leaves behind for the caller to deal with.</summary>
/// <param name="TripIds">The trips the user is still a member of, so their other members can be told.</param>
/// <param name="StoredFileNames">The files of trips that were deleted with the user. They are not in the database.</param>
public record UserDeletion(List<long> TripIds, IReadOnlyList<string> StoredFileNames);
