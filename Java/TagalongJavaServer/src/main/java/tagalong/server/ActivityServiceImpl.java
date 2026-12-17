package tagalong.server;

import com.google.protobuf.Empty;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;
import tagalong.dao.ActivityDAO;
import tagalong.dao.VoteDAO;
import tagalong.grpc.*;
import tagalong.validation.ActivityValidator;

import java.sql.SQLException;
import java.util.List;
import java.util.Map;

/** gRPC service for trip activities. Only members of the trip have access. */
public class ActivityServiceImpl extends ActivityServiceGrpc.ActivityServiceImplBase
{
    private final ActivityDAO activityDAO;
    private final VoteDAO voteDAO;
    private final TripAccess tripAccess;

    public ActivityServiceImpl(ActivityDAO activityDAO, VoteDAO voteDAO, TripAccess tripAccess)
    {
        this.activityDAO = activityDAO;
        this.voteDAO = voteDAO;
        this.tripAccess = tripAccess;
    }

    @Override
    public void createActivity(CreateActivityRequest request,
                               StreamObserver<Activity> responseObserver)
    {
      try
      {
        ActivityValidator.validateTitle(request.getTitle());

        ActivityValidator.validatePrice(
            request.hasPricePerPerson(),
            request.getPricePerPerson());

        ActivityValidator.validateDateAndTime(
            request.getDate(),
            request.getStartTime(),
            request.getEndTime());

        ActivityValidator.validateLink(request.getLink());

        tripAccess.checkMember(request.getTripId(),
            request.getRequestingUserId());

        Activity activity = activityDAO.create(request);

        responseObserver.onNext(activity);
        responseObserver.onCompleted();
      }
      catch (IllegalArgumentException e)
      {
        responseObserver.onError(invalid(e.getMessage()));
      }
      catch (StatusRuntimeException e)
      {
        responseObserver.onError(e);
      }
      catch (SQLException e)
      {
        responseObserver.onError(internalError(e));
      }
    }

    @Override public void updateActivity(UpdateActivityRequest request, StreamObserver<Activity>responseObserver)
    {
      try
      {
        Activity activity = activityDAO
            .findById(request.getActivityId())
            .orElse(null);

        if (activity == null)
        {
          responseObserver.onError(Status.NOT_FOUND
              .withDescription("Activity do not exist")
              .asRuntimeException());
          return;
        }

        tripAccess.checkMember(activity.getTripId(),
            request.getRequestingUserId());

        if (!EditRules.canEdit(request.getRequestingUserId(), activity.getCreatedBy(),
            activity.getCreatedByDeleted()))
        {
          responseObserver.onError(Status.PERMISSION_DENIED
              .withDescription("Only the creator of the activity can edit the activity")
              .asRuntimeException());
          return;
        }

        ActivityValidator.validateTitle(request.getTitle());

        ActivityValidator.validatePrice(
            request.hasPricePerPerson(),
            request.getPricePerPerson());

        ActivityValidator.validateDateAndTime(
            request.getDate(),
            request.getStartTime(),
            request.getEndTime());

        ActivityValidator.validateLink(request.getLink());

        Activity.Builder builder = activity.toBuilder()
            .setTitle(request.getTitle().trim())
            .setDescription(request.getDescription())
            .setLocation(request.getLocation())
            .setLink(request.getLink())
            .setCategory(request.getCategory())
            .setDate(request.getDate())
            .setStartTime(request.getStartTime())
            .setEndTime(request.getEndTime());

        if (request.hasPricePerPerson())
        {
          builder.setPricePerPerson(request.getPricePerPerson());
        }

        else
        {
          builder.clearPricePerPerson();
        }

        Activity updatedActivity = activityDAO.update(builder.build());

        responseObserver.onNext(updatedActivity);
        responseObserver.onCompleted();
      }
      catch (IllegalArgumentException e)
      {
        responseObserver.onError(invalid(e.getMessage()));
      }
      catch (StatusRuntimeException e)
      {
        responseObserver.onError(e);
      }
      catch (SQLException e)
      {
        responseObserver.onError(internalError(e));
      }
    }

    @Override public void deleteActivity(DeleteActivityRequest request,
        StreamObserver<Empty> responseObserver)
    {
      try
      {
        Activity activity = activityDAO
            .findById(request.getActivityId())
            .orElse(null);

        if (activity == null)
        {
          responseObserver.onError(Status.NOT_FOUND
              .withDescription("The activity does not exist")
              .asRuntimeException());
          return;
        }

        tripAccess.checkMember(activity.getTripId(),
            request.getRequestingUserId());

        if (!EditRules.canEdit(request.getRequestingUserId(), activity.getCreatedBy(),
            activity.getCreatedByDeleted()))
        {
          responseObserver.onError(Status.PERMISSION_DENIED
              .withDescription("Only the creator of the activity can delete the activity")
              .asRuntimeException());
          return;
        }

        if (!activityDAO.delete(activity.getId()))
        {
          responseObserver.onError(Status.NOT_FOUND
              .withDescription("The activity does not exist")
              .asRuntimeException());
          return;
        }

        responseObserver.onNext(Empty.getDefaultInstance());
        responseObserver.onCompleted();
      }
      catch (StatusRuntimeException e)
      {
        responseObserver.onError(e);
      }
      catch (SQLException e)
      {
        responseObserver.onError(internalError(e));
      }
    }

    @Override
    public void getActivity(GetActivityRequest request,
                            StreamObserver<ActivityWithVotes> responseObserver)
    {
        try
        {
            Activity activity = activityDAO.findById(request.getActivityId()).orElse(null);
            if (activity == null)
            {
                responseObserver.onError(Status.NOT_FOUND
                        .withDescription("The activity does not exist")
                        .asRuntimeException());
                return;
            }

            tripAccess.checkMember(activity.getTripId(), request.getRequestingUserId());

            responseObserver.onNext(withVotes(activity, request.getRequestingUserId()));
            responseObserver.onCompleted();
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    @Override
    public void listActivities(ListActivitiesRequest request,
                               StreamObserver<ListActivitiesResponse> responseObserver)
    {
        try
        {
            tripAccess.checkMember(request.getTripId(), request.getRequestingUserId());

            List<Activity> activities = activityDAO.findByTrip(request.getTripId());

            // The votes of all the activities with one query, instead of one query per activity.
            Map<Long, ActivityVotes> votes = voteDAO.getVotes(
                    activities.stream().map(Activity::getId).toList(),
                    request.getRequestingUserId());

            ListActivitiesResponse.Builder response = ListActivitiesResponse.newBuilder();
            for (Activity activity : activities)
            {
                response.addActivities(ActivityWithVotes.newBuilder()
                        .setActivity(activity)
                        .setVotes(votes.get(activity.getId())));
            }

            responseObserver.onNext(response.build());
            responseObserver.onCompleted();
        }
        catch (StatusRuntimeException e)
        {
            responseObserver.onError(e);
        }
        catch (SQLException e)
        {
            responseObserver.onError(internalError(e));
        }
    }

    /** Adds the votes to an activity. */
    private ActivityWithVotes withVotes(Activity activity, long currentUserId)
            throws SQLException
    {
        return ActivityWithVotes.newBuilder()
                .setActivity(activity)
                .setVotes(voteDAO.getVotes(activity.getId(), currentUserId))
                .build();
    }

    /** An INVALID_ARGUMENT error with the message. */
    private StatusRuntimeException invalid(String message)
    {
        return Status.INVALID_ARGUMENT.withDescription(message).asRuntimeException();
    }

    /** An INTERNAL error for a database failure. */
    private StatusRuntimeException internalError(SQLException e)
    {
        e.printStackTrace();
        return Status.INTERNAL.withDescription("Database error").asRuntimeException();
    }
}