package tagalong.dao;

import java.util.List;

// What a deleted user leaves for the caller to deal with.
// tripIds: the trips the user is still a member of, so their other members can be told.
// storedFileNames: the files of trips that were deleted with the user, which are no longer in the database.
public record UserDeletion(List<Long> tripIds, List<String> storedFileNames) {
}
